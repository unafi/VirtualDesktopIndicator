using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32;
using VirtualDesktopIndicator.Events;

namespace VirtualDesktopIndicator
{
    /// <summary>
    /// 仮想デスクトップの変更を監視するクラス
    /// Windowsレジストリを使用してデスクトップ番号の取得と変更イベントの監視を行う
    /// </summary>
    public class VirtualDesktopWatcher : IDisposable
    {
        /// <summary>
        /// デスクトップ変更イベント
        /// </summary>
        public event EventHandler<DesktopChangedEventArgs> DesktopChanged;

        private readonly ErrorLogger _errorLogger;
        private int _currentDesktopIndex = 1;
        private bool _isWatching = false;
        private bool _disposed = false;
        private CancellationTokenSource _cancellationTokenSource;
        private Task _monitoringTask;
        private int _sessionId = -1;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="errorLogger">エラーログ</param>
        public VirtualDesktopWatcher(ErrorLogger errorLogger)
        {
            _errorLogger = errorLogger ?? throw new ArgumentNullException(nameof(errorLogger));
            Initialize();
        }

        /// <summary>
        /// Win32 API: ProcessIdToSessionId
        /// </summary>
        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentProcessId();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ProcessIdToSessionId(uint dwProcessId, out int pSessionId);

        /// <summary>
        /// 初期化
        /// </summary>
        private void Initialize()
        {
            try
            {
                // セッションIDを取得
                uint processId = GetCurrentProcessId();
                if (!ProcessIdToSessionId(processId, out _sessionId))
                {
                    _sessionId = 1; // デフォルト値
                    _errorLogger.LogWarning($"セッションID取得失敗、デフォルト値1を使用");
                }
                
                _errorLogger.LogInfo($"VirtualDesktopWatcher: 初期化完了 (SessionId: {_sessionId})");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("VirtualDesktopWatcher: 初期化エラー", ex);
                throw;
            }
        }

        /// <summary>
        /// 現在のデスクトップインデックスを取得（レジストリベース）
        /// </summary>
        /// <returns>デスクトップインデックス（1から開始）</returns>
        public int GetCurrentDesktopIndex()
        {
            try
            {
                // レジストリから現在のデスクトップGUIDと全デスクトップリストを取得
                string desktopsKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops";
                using (var desktopsKey = Registry.CurrentUser.OpenSubKey(desktopsKeyPath, false))
                {
                    if (desktopsKey == null)
                    {
                        _errorLogger.LogWarning($"デスクトップキーが見つかりません: {desktopsKeyPath}");
                        return _currentDesktopIndex;
                    }
                    
                    // 現在のデスクトップGUIDを取得
                    var currentDesktopIdBytes = desktopsKey.GetValue("CurrentVirtualDesktop") as byte[];
                    if (currentDesktopIdBytes == null)
                    {
                        _errorLogger.LogWarning("CurrentVirtualDesktop値が見つかりません");
                        return _currentDesktopIndex;
                    }
                    
                    if (currentDesktopIdBytes.Length < 16)
                    {
                        _errorLogger.LogWarning($"CurrentVirtualDesktopのサイズが不正: {currentDesktopIdBytes.Length}バイト");
                        return _currentDesktopIndex;
                    }
                    
                    Guid currentDesktopId = new Guid(currentDesktopIdBytes.Take(16).ToArray());
                    
                    // 全デスクトップのリストを取得
                    var desktopIdsBytes = desktopsKey.GetValue("VirtualDesktopIDs") as byte[];
                    if (desktopIdsBytes == null)
                    {
                        _errorLogger.LogWarning("VirtualDesktopIDs値が見つかりません");
                        return _currentDesktopIndex;
                    }
                    
                    if (desktopIdsBytes.Length == 0 || desktopIdsBytes.Length % 16 != 0)
                    {
                        _errorLogger.LogWarning($"VirtualDesktopIDsのサイズが不正: {desktopIdsBytes.Length}バイト");
                        return _currentDesktopIndex;
                    }
                    
                    // 16バイトごとにGUIDを解析
                    int desktopCount = desktopIdsBytes.Length / 16;
                    
                    for (int i = 0; i < desktopCount; i++)
                    {
                        int offset = i * 16;
                        Guid desktopId = new Guid(desktopIdsBytes.Skip(offset).Take(16).ToArray());
                        
                        if (desktopId == currentDesktopId)
                        {
                            int desktopIndex = i + 1; // 1から開始
                            return desktopIndex;
                        }
                    }
                    
                    _errorLogger.LogWarning($"現在のデスクトップGUID {currentDesktopId} がリストに見つかりません");
                }
                
                // レジストリから取得できない場合は前回の値を返す
                return _currentDesktopIndex;
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("デスクトップ番号取得エラー", ex);
                return _currentDesktopIndex; // 前回の値を返す
            }
        }

        /// <summary>
        /// デスクトップ変更の監視を開始
        /// </summary>
        public void StartWatching()
        {
            if (_isWatching)
            {
                _errorLogger.LogInfo("既に監視中です");
                return;
            }

            try
            {
                // 現在のデスクトップ番号を取得
                int initialDesktop = GetCurrentDesktopIndex();
                _currentDesktopIndex = initialDesktop;
                
                _errorLogger.LogInfo($"監視開始 - 現在のデスクトップ: {initialDesktop}");
                
                // ポーリングタスクを開始
                _isWatching = true;
                _cancellationTokenSource = new CancellationTokenSource();
                _monitoringTask = Task.Run(() => MonitorDesktopChanges(_cancellationTokenSource.Token));
                
                _errorLogger.LogInfo("デスクトップ変更監視タスク開始（レジストリベース）");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("監視開始エラー", ex);
                throw;
            }
        }

        /// <summary>
        /// デスクトップ変更を監視するバックグラウンドタスク
        /// </summary>
        /// <param name="cancellationToken">キャンセルトークン</param>
        private async Task MonitorDesktopChanges(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    try
                    {
                        // 現在のデスクトップインデックスを取得
                        int newDesktopIndex = GetCurrentDesktopIndex();
                        
                        // デスクトップが変更された場合
                        if (newDesktopIndex != _currentDesktopIndex && newDesktopIndex >= 1 && newDesktopIndex <= 9)
                        {
                            int oldIndex = _currentDesktopIndex;
                            _currentDesktopIndex = newDesktopIndex;
                            
                            _errorLogger.LogInfo($"デスクトップ変更検出: {oldIndex} → {newDesktopIndex}");
                            
                            // イベントを発火
                            OnDesktopChanged(oldIndex, newDesktopIndex);
                        }
                        
                        // 500msごとにチェック（パフォーマンスとレスポンスのバランス）
                        await Task.Delay(500, cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        // キャンセルされた場合は正常終了
                        break;
                    }
                    catch (Exception ex)
                    {
                        _errorLogger.LogError("デスクトップ監視ループエラー", ex);
                        // エラーが発生しても監視を継続
                        await Task.Delay(1000, cancellationToken);
                    }
                }
                
                _errorLogger.LogInfo("デスクトップ変更監視タスク終了");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("デスクトップ変更監視タスク致命的エラー", ex);
            }
        }

        /// <summary>
        /// デスクトップ変更の監視を停止
        /// </summary>
        public void StopWatching()
        {
            if (!_isWatching)
            {
                _errorLogger.LogInfo("監視は開始されていません");
                return;
            }

            try
            {
                _isWatching = false;
                
                // キャンセルトークンを発行
                _cancellationTokenSource?.Cancel();
                
                // タスクの完了を待機（最大5秒）
                if (_monitoringTask != null)
                {
                    _monitoringTask.Wait(TimeSpan.FromSeconds(5));
                }
                
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
                _monitoringTask = null;
                
                _errorLogger.LogInfo("監視停止");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("監視停止エラー", ex);
            }
        }

        /// <summary>
        /// デスクトップ変更イベントを発火（内部使用）
        /// </summary>
        /// <param name="oldIndex">変更前のデスクトップインデックス</param>
        /// <param name="newIndex">変更後のデスクトップインデックス</param>
        protected virtual void OnDesktopChanged(int oldIndex, int newIndex)
        {
            try
            {
                var args = new DesktopChangedEventArgs(oldIndex, newIndex);
                DesktopChanged?.Invoke(this, args);
                
                _errorLogger.LogInfo($"デスクトップ変更イベント発火: {oldIndex} → {newIndex}");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("イベント発火エラー", ex);
            }
        }

        /// <summary>
        /// 監視状態を取得
        /// </summary>
        public bool IsWatching => _isWatching;

        /// <summary>
        /// リソースの解放
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// リソースの解放（内部実装）
        /// </summary>
        /// <param name="disposing">マネージドリソースを解放するかどうか</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // マネージドリソースの解放
                    StopWatching();
                }

                _disposed = true;
                _errorLogger.LogInfo("VirtualDesktopWatcher: リソース解放完了");
            }
        }

        /// <summary>
        /// ファイナライザ
        /// </summary>
        ~VirtualDesktopWatcher()
        {
            Dispose(false);
        }
    }
}