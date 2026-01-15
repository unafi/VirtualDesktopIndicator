using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using VirtualDesktopIndicator.Models;
using Color = System.Drawing.Color;

namespace VirtualDesktopIndicator
{
    /// <summary>
    /// デスクトップ番号表示メインウィンドウ（コードで作成）
    /// </summary>
    public class DesktopIndicatorWindow : Window
    {
        private readonly ConfigurationManager _configManager;
        private readonly VirtualDesktopWatcher _watcher;
        private readonly IconManager _iconManager;
        private readonly ErrorLogger _errorLogger;
        private int _currentDesktopIndex = 1;
        private TextBlock _desktopNumberText;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="configManager">設定マネージャー</param>
        /// <param name="watcher">デスクトップウォッチャー</param>
        /// <param name="iconManager">アイコンマネージャー</param>
        /// <param name="errorLogger">エラーログ</param>
        public DesktopIndicatorWindow(
            ConfigurationManager configManager,
            VirtualDesktopWatcher watcher,
            IconManager iconManager,
            ErrorLogger errorLogger)
        {
            _configManager = configManager ?? throw new ArgumentNullException(nameof(configManager));
            _watcher = watcher ?? throw new ArgumentNullException(nameof(watcher));
            _iconManager = iconManager ?? throw new ArgumentNullException(nameof(iconManager));
            _errorLogger = errorLogger ?? throw new ArgumentNullException(nameof(errorLogger));

            // ウィンドウの基本設定
            Title = "Desktop 1";
            Width = 120;
            Height = 80;
            WindowStyle = WindowStyle.ToolWindow;
            ResizeMode = ResizeMode.CanMinimize;
            Topmost = false;
            ShowInTaskbar = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = 100;
            Top = 100;

            // UIを作成
            CreateUI();

            // 初期表示を設定
            UpdateDisplay();

            // デスクトップ変更イベントを監視
            _watcher.DesktopChanged += OnDesktopChanged;

            _errorLogger.LogInfo("デスクトップ表示ウィンドウ初期化完了");
        }

        /// <summary>
        /// UIを作成
        /// </summary>
        private void CreateUI()
        {
            try
            {
                // グリッドを作成
                var grid = new Grid();
                
                // コンテキストメニューを作成
                var contextMenu = new ContextMenu();
                
                var settingsMenuItem = new MenuItem { Header = "設定(_S)" };
                settingsMenuItem.Click += Settings_Click;
                contextMenu.Items.Add(settingsMenuItem);
                
                contextMenu.Items.Add(new Separator());
                
                var aboutMenuItem = new MenuItem { Header = "バージョン情報(_A)" };
                aboutMenuItem.Click += About_Click;
                contextMenu.Items.Add(aboutMenuItem);
                
                var exitMenuItem = new MenuItem { Header = "終了(_X)" };
                exitMenuItem.Click += Exit_Click;
                contextMenu.Items.Add(exitMenuItem);
                
                grid.ContextMenu = contextMenu;

                // デスクトップ名表示用テキストブロックを作成
                _desktopNumberText = new TextBlock
                {
                    Text = "デスクトップ 1",
                    FontSize = 36,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                // 影効果を追加
                var dropShadow = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 3,
                    ShadowDepth = 1,
                    Opacity = 0.8
                };
                _desktopNumberText.Effect = dropShadow;

                grid.Children.Add(_desktopNumberText);
                Content = grid;

                _errorLogger.LogInfo("UI作成完了");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("UI作成エラー", ex);
            }
        }

        /// <summary>
        /// デスクトップ変更イベントハンドラー
        /// </summary>
        /// <param name="sender">イベント送信者</param>
        /// <param name="e">デスクトップ変更イベント引数</param>
        private void OnDesktopChanged(object sender, VirtualDesktopIndicator.Events.DesktopChangedEventArgs e)
        {
            try
            {
                Dispatcher.Invoke(() =>
                {
                    _currentDesktopIndex = e.NewDesktopIndex;
                    UpdateDisplay();
                });
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("デスクトップ変更処理エラー", ex);
            }
        }

        /// <summary>
        /// 表示を更新
        /// </summary>
        private void UpdateDisplay()
        {
            try
            {
                // 現在のデスクトップ設定を取得
                var config = _configManager.GetConfiguration(_currentDesktopIndex);

                // ウィンドウタイトルを更新
                Title = $"Desktop {_currentDesktopIndex} - {config.Name}";

                // デスクトップ名を表示
                if (_desktopNumberText != null)
                {
                    _desktopNumberText.Text = config.Name;
                }

                // 背景色を更新
                var backgroundBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(
                    config.BackgroundColor.A, 
                    config.BackgroundColor.R, 
                    config.BackgroundColor.G, 
                    config.BackgroundColor.B));

                // グリッドの背景色を設定
                if (Content is Grid grid)
                {
                    grid.Background = backgroundBrush;
                }

                // タスクバーアイコンを更新
                _iconManager.UpdateTaskbarIcon(_currentDesktopIndex, config.BackgroundColor);

                // ウィンドウサイズを自動調整（デスクトップ名の長さに応じて）
                AdjustWindowSize(config.Name);

                _errorLogger.LogInfo($"表示更新完了: デスクトップ {_currentDesktopIndex} - {config.Name}");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("表示更新エラー", ex);
            }
        }

        /// <summary>
        /// ウィンドウサイズをデスクトップ名に応じて調整
        /// </summary>
        /// <param name="desktopName">デスクトップ名</param>
        private void AdjustWindowSize(string desktopName)
        {
            try
            {
                // 基本サイズ
                double baseWidth = 200;
                double baseHeight = 80;

                // デスクトップ名の長さに応じてウィンドウ幅を調整
                if (!string.IsNullOrEmpty(desktopName))
                {
                    // 文字数に応じて幅を計算（日本語対応）
                    int charCount = desktopName.Length;
                    double extraWidth = Math.Max(0, (charCount - 10) * 12); // 10文字を超える分は1文字あたり12px追加
                    Width = Math.Min(baseWidth + extraWidth, 400); // 最大400px
                }
                else
                {
                    Width = baseWidth;
                }

                Height = baseHeight;
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("ウィンドウサイズ調整エラー", ex);
            }
        }

        /// <summary>
        /// 設定メニュークリック
        /// </summary>
        /// <param name="sender">イベント送信者</param>
        /// <param name="e">イベント引数</param>
        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // config.jsonのフルパスを取得
                string configPath = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, 
                    "config.json");
                
                // ファイルが存在するか確認
                if (!System.IO.File.Exists(configPath))
                {
                    MessageBox.Show($"設定ファイルが見つかりません。\n\n{configPath}", 
                        "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                
                // デフォルトエディタで開く
                System.Diagnostics.Process.Start(configPath);
                
                _errorLogger.LogInfo($"設定ファイルを開きました: {configPath}");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("設定ファイルを開くエラー", ex);
                MessageBox.Show($"設定ファイルを開けませんでした。\n\n{ex.Message}", 
                    "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// バージョン情報メニュークリック
        /// </summary>
        /// <param name="sender">イベント送信者</param>
        /// <param name="e">イベント引数</param>
        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Virtual Desktop Indicator\n" +
                "バージョン: 1.0.0\n" +
                "Windows 10/11 仮想デスクトップ番号表示アプリケーション\n\n" +
                "現在のデスクトップ番号をタスクバーアイコンで表示し、\n" +
                "マウスホバー時にカスタマイズ可能なデスクトップ名を表示します。",
                "バージョン情報",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        /// <summary>
        /// 終了メニュークリック
        /// </summary>
        /// <param name="sender">イベント送信者</param>
        /// <param name="e">イベント引数</param>
        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        /// <summary>
        /// ウィンドウクローズイベント
        /// </summary>
        /// <param name="e">イベント引数</param>
        protected override void OnClosing(CancelEventArgs e)
        {
            // ウィンドウを閉じる際にアプリケーション全体を終了
            Application.Current.Shutdown();
            base.OnClosing(e);
        }

        /// <summary>
        /// リソースのクリーンアップ
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            try
            {
                if (_watcher != null)
                {
                    _watcher.DesktopChanged -= OnDesktopChanged;
                }
            }
            catch (Exception ex)
            {
                _errorLogger?.LogError("リソースクリーンアップエラー", ex);
            }

            base.OnClosed(e);
        }
    }
}