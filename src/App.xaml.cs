using System;
using System.Windows;

namespace VirtualDesktopIndicator
{
    /// <summary>
    /// WPFアプリケーションのメインクラス
    /// </summary>
    public partial class App : Application
    {
        private VirtualDesktopWatcher _watcher;
        private IconManager _iconManager;
        private ConfigurationManager _configManager;
        private ErrorLogger _errorLogger;
        private DesktopIndicatorWindow _indicatorWindow;

        /// <summary>
        /// アプリケーション開始時の処理
        /// </summary>
        /// <param name="sender">イベント送信者</param>
        /// <param name="e">起動イベント引数</param>
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            OnStartup(e);
        }

        /// <summary>
        /// アプリケーション開始時の処理
        /// </summary>
        /// <param name="e">起動イベント引数</param>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 未処理例外のハンドラーを設定
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            DispatcherUnhandledException += OnDispatcherUnhandledException;

            try
            {
                // エラーログの初期化
                _errorLogger = new ErrorLogger();
                _errorLogger.LogInfo("Virtual Desktop Indicator 開始");

                // コンポーネントの初期化
                InitializeComponents();

                // メインウィンドウ（デスクトップ番号表示）を作成・表示
                _indicatorWindow = new DesktopIndicatorWindow(_configManager, _watcher, _iconManager, _errorLogger);
                _indicatorWindow.Show();

                // メインウィンドウを設定
                MainWindow = _indicatorWindow;

                // 初回起動ガイドを表示
                ShowStartupGuide();

                _errorLogger.LogInfo("アプリケーション初期化完了");
            }
            catch (Exception ex)
            {
                _errorLogger?.LogCritical("アプリケーション初期化エラー", ex);
                
                string errorDetails = $"エラーの詳細:\n" +
                    $"メッセージ: {ex.Message}\n" +
                    $"例外タイプ: {ex.GetType().Name}\n" +
                    $"スタックトレース:\n{ex.StackTrace}";
                
                if (ex.InnerException != null)
                {
                    errorDetails += $"\n\n内部例外:\n" +
                        $"メッセージ: {ex.InnerException.Message}\n" +
                        $"例外タイプ: {ex.InnerException.GetType().Name}";
                }
                
                MessageBox.Show($"アプリケーションの初期化に失敗しました。\n\n{errorDetails}", 
                    "Virtual Desktop Indicator - エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }

        /// <summary>
        /// コンポーネントの初期化
        /// </summary>
        private void InitializeComponents()
        {
            try
            {
                // 設定マネージャーの初期化
                _configManager = new ConfigurationManager(_errorLogger);

                // 仮想デスクトップウォッチャーの初期化
                _watcher = new VirtualDesktopWatcher(_errorLogger);

                // アイコンマネージャーの初期化
                _iconManager = new IconManager(_errorLogger);

                // 監視を開始
                _watcher.StartWatching();

                _errorLogger.LogInfo("コンポーネント初期化完了");
            }
            catch (Exception ex)
            {
                _errorLogger?.LogError("コンポーネント初期化エラー", ex);
                throw;
            }
        }

        /// <summary>
        /// 初回起動ガイドを表示
        /// </summary>
        private void ShowStartupGuide()
        {
            try
            {
                // 簡単な使い方ガイドを表示
                var guideMessage = "Virtual Desktop Indicator が起動しました！\n\n" +
                    "使い方:\n" +
                    "• 小さなウィンドウに現在のデスクトップ番号が表示されます\n" +
                    "• タスクバーアイコンにマウスを合わせるとデスクトップ名が表示されます\n" +
                    "• 設定を変更するには、ウィンドウを右クリック → 「設定」を選択\n" +
                    "• config.jsonファイルが開くので、デスクトップ名や色を編集してください\n" +
                    "• 設定変更後は、アプリを再起動すると反映されます\n\n" +
                    "重要: このアプリを全ての仮想デスクトップに表示するには、\n" +
                    "タスクバーのアイコンを右クリック → 「すべてのデスクトップでこのウィンドウを表示する」\n" +
                    "を選択してください。";

                MessageBox.Show(guideMessage, "Virtual Desktop Indicator - 使い方ガイド", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                _errorLogger?.LogError("起動ガイド表示エラー", ex);
            }
        }

        /// <summary>
        /// アプリケーション終了時の処理
        /// </summary>
        /// <param name="e">終了イベント引数</param>
        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                _watcher?.Dispose();
                _iconManager?.Dispose();
                _errorLogger?.LogInfo("Virtual Desktop Indicator 終了");
                _errorLogger?.Dispose();
            }
            catch
            {
                // 終了時のエラーは無視
            }

            base.OnExit(e);
        }

        /// <summary>
        /// 未処理例外ハンドラー
        /// </summary>
        /// <param name="sender">イベント送信者</param>
        /// <param name="e">例外イベント引数</param>
        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            try
            {
                var ex = e.ExceptionObject as Exception;
                string errorMessage = ex != null ? 
                    $"未処理例外が発生しました:\n{ex.Message}\n\nスタックトレース:\n{ex.StackTrace}" :
                    $"未処理例外が発生しました:\n{e.ExceptionObject}";
                
                MessageBox.Show(errorMessage, "Virtual Desktop Indicator - 致命的エラー", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                
                _errorLogger?.LogCritical("未処理例外", ex);
            }
            catch
            {
                // エラーハンドラー内でのエラーは無視
            }
        }

        /// <summary>
        /// ディスパッチャー未処理例外ハンドラー
        /// </summary>
        /// <param name="sender">イベント送信者</param>
        /// <param name="e">例外イベント引数</param>
        private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            try
            {
                string errorMessage = $"UI例外が発生しました:\n{e.Exception.Message}\n\nスタックトレース:\n{e.Exception.StackTrace}";
                
                MessageBox.Show(errorMessage, "Virtual Desktop Indicator - UI エラー", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                
                _errorLogger?.LogError("ディスパッチャー例外", e.Exception);
                
                // 例外を処理済みとしてマークして、アプリケーションの継続を試みる
                e.Handled = true;
            }
            catch
            {
                // エラーハンドラー内でのエラーは無視
            }
        }
    }
}