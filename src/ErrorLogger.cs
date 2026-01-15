using System;
using System.IO;
using System.Text;

namespace VirtualDesktopIndicator
{
    /// <summary>
    /// エラーログ管理クラス
    /// アプリケーションのエラーと警告をファイルに記録し、適切なフォールバック処理を提供
    /// </summary>
    public class ErrorLogger : IDisposable
    {
        private readonly string _logFilePath;
        private readonly object _lockObject = new object();
        private bool _disposed = false;
        private bool _isLoggingEnabled = true;

        /// <summary>
        /// ログレベル列挙型
        /// </summary>
        public enum LogLevel
        {
            Info,
            Warning,
            Error,
            Critical
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="logDirectory">ログファイルディレクトリ（省略時は実行ファイルと同じディレクトリ）</param>
        public ErrorLogger(string logDirectory = null)
        {
            try
            {
                // ログディレクトリの決定
                if (string.IsNullOrEmpty(logDirectory))
                {
                    logDirectory = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                }

                // ログファイルパスの生成
                string logFileName = $"VirtualDesktopIndicator_{DateTime.Now:yyyyMMdd}.log";
                _logFilePath = Path.Combine(logDirectory, logFileName);

                // ログディレクトリの作成
                Directory.CreateDirectory(logDirectory);

                // 初期化ログ
                LogInfo("ErrorLogger initialized", $"Log file: {_logFilePath}");
                
                Console.WriteLine($"ErrorLogger: 初期化完了 - ログファイル: {_logFilePath}");
            }
            catch (Exception ex)
            {
                _isLoggingEnabled = false;
                Console.WriteLine($"ErrorLogger: 初期化エラー - {ex.Message}");
                Console.WriteLine("ErrorLogger: ログ機能を無効化しました（コンソール出力のみ）");
            }
        }

        /// <summary>
        /// 情報ログを記録
        /// </summary>
        /// <param name="message">メッセージ</param>
        /// <param name="details">詳細情報（省略可能）</param>
        public void LogInfo(string message, string details = null)
        {
            WriteLog(LogLevel.Info, message, details);
        }

        /// <summary>
        /// 警告ログを記録
        /// </summary>
        /// <param name="message">メッセージ</param>
        /// <param name="details">詳細情報（省略可能）</param>
        public void LogWarning(string message, string details = null)
        {
            WriteLog(LogLevel.Warning, message, details);
        }

        /// <summary>
        /// エラーログを記録
        /// </summary>
        /// <param name="message">メッセージ</param>
        /// <param name="exception">例外オブジェクト（省略可能）</param>
        /// <param name="details">詳細情報（省略可能）</param>
        public void LogError(string message, Exception exception = null, string details = null)
        {
            string errorDetails = details;
            if (exception != null)
            {
                errorDetails = $"{details}\nException: {exception.GetType().Name}\nMessage: {exception.Message}\nStackTrace: {exception.StackTrace}";
            }
            
            WriteLog(LogLevel.Error, message, errorDetails);
        }

        /// <summary>
        /// 重大エラーログを記録
        /// </summary>
        /// <param name="message">メッセージ</param>
        /// <param name="exception">例外オブジェクト（省略可能）</param>
        /// <param name="details">詳細情報（省略可能）</param>
        public void LogCritical(string message, Exception exception = null, string details = null)
        {
            string errorDetails = details;
            if (exception != null)
            {
                errorDetails = $"{details}\nException: {exception.GetType().Name}\nMessage: {exception.Message}\nStackTrace: {exception.StackTrace}";
            }
            
            WriteLog(LogLevel.Critical, message, errorDetails);
        }

        /// <summary>
        /// Windows API エラーのログ記録とフォールバック処理
        /// </summary>
        /// <param name="apiName">API名</param>
        /// <param name="exception">例外</param>
        /// <param name="fallbackAction">フォールバック処理</param>
        /// <returns>フォールバック処理が成功したかどうか</returns>
        public bool LogApiErrorWithFallback(string apiName, Exception exception, Func<bool> fallbackAction = null)
        {
            try
            {
                LogError($"Windows API エラー: {apiName}", exception, 
                    $"API呼び出しが失敗しました。フォールバック処理を試行します。");

                if (fallbackAction != null)
                {
                    bool fallbackSuccess = fallbackAction();
                    
                    if (fallbackSuccess)
                    {
                        LogInfo($"フォールバック処理成功: {apiName}", "代替処理により機能を継続します。");
                        return true;
                    }
                    else
                    {
                        LogWarning($"フォールバック処理失敗: {apiName}", "代替処理も失敗しました。機能が制限される可能性があります。");
                        return false;
                    }
                }
                else
                {
                    LogWarning($"フォールバック処理なし: {apiName}", "代替処理が定義されていません。");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ErrorLogger: フォールバック処理中にエラー - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 設定ファイルエラーのログ記録とデフォルト動作
        /// </summary>
        /// <param name="configFilePath">設定ファイルパス</param>
        /// <param name="exception">例外</param>
        /// <param name="defaultAction">デフォルト動作</param>
        /// <returns>デフォルト動作が成功したかどうか</returns>
        public bool LogConfigErrorWithDefault(string configFilePath, Exception exception, Func<bool> defaultAction = null)
        {
            try
            {
                LogError($"設定ファイルエラー: {configFilePath}", exception,
                    "設定ファイルの読み込みまたは書き込みに失敗しました。デフォルト設定を使用します。");

                if (defaultAction != null)
                {
                    bool defaultSuccess = defaultAction();
                    
                    if (defaultSuccess)
                    {
                        LogInfo("デフォルト設定適用成功", "デフォルト設定でアプリケーションを継続します。");
                        return true;
                    }
                    else
                    {
                        LogCritical("デフォルト設定適用失敗", null, "デフォルト設定の適用に失敗しました。アプリケーションの動作に影響する可能性があります。");
                        return false;
                    }
                }
                else
                {
                    LogWarning("デフォルト動作未定義", "デフォルト動作が定義されていません。");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ErrorLogger: デフォルト処理中にエラー - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 予期しない例外のキャッチと継続処理
        /// </summary>
        /// <param name="operation">操作名</param>
        /// <param name="exception">例外</param>
        /// <param name="continueAction">継続処理</param>
        /// <returns>継続処理が成功したかどうか</returns>
        public bool LogUnexpectedExceptionWithContinuation(string operation, Exception exception, Func<bool> continueAction = null)
        {
            try
            {
                LogCritical($"予期しない例外: {operation}", exception,
                    "予期しない例外が発生しました。アプリケーションの継続を試行します。");

                if (continueAction != null)
                {
                    bool continueSuccess = continueAction();
                    
                    if (continueSuccess)
                    {
                        LogInfo($"継続処理成功: {operation}", "例外から回復し、アプリケーションを継続します。");
                        return true;
                    }
                    else
                    {
                        LogCritical($"継続処理失敗: {operation}", null, "例外からの回復に失敗しました。アプリケーションの終了が必要な可能性があります。");
                        return false;
                    }
                }
                else
                {
                    LogCritical($"継続処理未定義: {operation}", null, "継続処理が定義されていません。");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ErrorLogger: 継続処理中にエラー - {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// ログファイルのクリーンアップ（古いログファイルを削除）
        /// </summary>
        /// <param name="retentionDays">保持日数（デフォルト: 30日）</param>
        public void CleanupOldLogs(int retentionDays = 30)
        {
            try
            {
                string logDirectory = Path.GetDirectoryName(_logFilePath);
                string[] logFiles = Directory.GetFiles(logDirectory, "VirtualDesktopIndicator_*.log");
                
                DateTime cutoffDate = DateTime.Now.AddDays(-retentionDays);
                int deletedCount = 0;
                
                foreach (string logFile in logFiles)
                {
                    FileInfo fileInfo = new FileInfo(logFile);
                    if (fileInfo.CreationTime < cutoffDate)
                    {
                        try
                        {
                            File.Delete(logFile);
                            deletedCount++;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"ErrorLogger: ログファイル削除エラー - {logFile}: {ex.Message}");
                        }
                    }
                }
                
                if (deletedCount > 0)
                {
                    LogInfo($"ログファイルクリーンアップ完了", $"{deletedCount}個の古いログファイルを削除しました。");
                }
                
                Console.WriteLine($"ErrorLogger: ログクリーンアップ完了 - {deletedCount}個のファイルを削除");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ErrorLogger: ログクリーンアップエラー - {ex.Message}");
            }
        }

        /// <summary>
        /// ログエントリをファイルに書き込み
        /// </summary>
        /// <param name="level">ログレベル</param>
        /// <param name="message">メッセージ</param>
        /// <param name="details">詳細情報</param>
        private void WriteLog(LogLevel level, string message, string details = null)
        {
            try
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                string levelStr = level.ToString().ToUpper().PadRight(8);
                
                StringBuilder logEntry = new StringBuilder();
                logEntry.AppendLine($"[{timestamp}] [{levelStr}] {message}");
                
                if (!string.IsNullOrEmpty(details))
                {
                    logEntry.AppendLine($"Details: {details}");
                }
                
                logEntry.AppendLine(); // 空行を追加
                
                // コンソール出力
                ConsoleColor originalColor = Console.ForegroundColor;
                Console.ForegroundColor = GetConsoleColor(level);
                Console.Write($"[{levelStr.Trim()}] {message}");
                Console.ForegroundColor = originalColor;
                
                if (!string.IsNullOrEmpty(details))
                {
                    Console.WriteLine($" - {details}");
                }
                else
                {
                    Console.WriteLine();
                }
                
                // ファイル出力
                if (_isLoggingEnabled)
                {
                    lock (_lockObject)
                    {
                        File.AppendAllText(_logFilePath, logEntry.ToString(), Encoding.UTF8);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ErrorLogger: ログ書き込みエラー - {ex.Message}");
            }
        }

        /// <summary>
        /// ログレベルに応じたコンソール色を取得
        /// </summary>
        /// <param name="level">ログレベル</param>
        /// <returns>コンソール色</returns>
        private ConsoleColor GetConsoleColor(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Info:
                    return ConsoleColor.White;
                case LogLevel.Warning:
                    return ConsoleColor.Yellow;
                case LogLevel.Error:
                    return ConsoleColor.Red;
                case LogLevel.Critical:
                    return ConsoleColor.Magenta;
                default:
                    return ConsoleColor.Gray;
            }
        }

        /// <summary>
        /// ログファイルパスを取得
        /// </summary>
        public string LogFilePath => _logFilePath;

        /// <summary>
        /// ログ機能が有効かどうか
        /// </summary>
        public bool IsLoggingEnabled => _isLoggingEnabled;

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
                    // 終了ログ
                    LogInfo("ErrorLogger disposing", "ログシステムを終了します。");
                }

                _disposed = true;
                Console.WriteLine("ErrorLogger: リソース解放完了");
            }
        }

        /// <summary>
        /// ファイナライザ
        /// </summary>
        ~ErrorLogger()
        {
            Dispose(false);
        }
    }
}