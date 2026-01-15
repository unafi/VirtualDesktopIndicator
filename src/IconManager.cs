using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace VirtualDesktopIndicator
{
    /// <summary>
    /// タスクバーアイコンの管理クラス
    /// 数字付きアイコンの動的生成とタスクバーアイコンの更新を担当
    /// </summary>
    public class IconManager : IDisposable
    {
        private readonly ErrorLogger _errorLogger;
        private Icon _currentIcon;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="errorLogger">エラーログ</param>
        public IconManager(ErrorLogger errorLogger)
        {
            _errorLogger = errorLogger ?? throw new ArgumentNullException(nameof(errorLogger));
            _errorLogger.LogInfo("IconManager: 初期化完了");
        }

        /// <summary>
        /// タスクバーアイコンを更新
        /// </summary>
        /// <param name="desktopIndex">デスクトップインデックス（1-9）</param>
        /// <param name="backgroundColor">背景色</param>
        public void UpdateTaskbarIcon(int desktopIndex, Color backgroundColor)
        {
            try
            {
                // 範囲チェック
                if (desktopIndex < 1 || desktopIndex > 9)
                {
                    _errorLogger.LogWarning($"無効なデスクトップ番号: {desktopIndex}");
                    return;
                }

                // 新しいアイコンを生成
                Icon newIcon = GenerateIcon(desktopIndex, backgroundColor);
                
                if (newIcon != null)
                {
                    // 古いアイコンを解放
                    _currentIcon?.Dispose();
                    _currentIcon = newIcon;

                    // メインウィンドウのアイコンを更新
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        try
                        {
                            if (Application.Current.MainWindow != null)
                            {
                                // WPFウィンドウのアイコンを更新
                                var iconSource = Imaging.CreateBitmapSourceFromHIcon(
                                    newIcon.Handle,
                                    Int32Rect.Empty,
                                    System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                                
                                Application.Current.MainWindow.Icon = iconSource;
                                
                                _errorLogger.LogInfo($"アイコン更新完了: デスクトップ {desktopIndex}");
                            }
                        }
                        catch (Exception ex)
                        {
                            _errorLogger.LogError("WPFアイコン更新エラー", ex);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("アイコン更新エラー", ex);
            }
        }

        /// <summary>
        /// 数字付きアイコンを生成
        /// </summary>
        /// <param name="number">表示する数字（1-9）</param>
        /// <param name="backgroundColor">背景色</param>
        /// <returns>生成されたアイコン</returns>
        private Icon GenerateIcon(int number, Color backgroundColor)
        {
            try
            {
                const int iconSize = 32;
                
                using (Bitmap bitmap = new Bitmap(iconSize, iconSize))
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    // アンチエイリアシングを有効化
                    graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

                    // 背景を描画
                    using (SolidBrush backgroundBrush = new SolidBrush(backgroundColor))
                    {
                        graphics.FillEllipse(backgroundBrush, 2, 2, iconSize - 4, iconSize - 4);
                    }

                    // 境界線を描画
                    using (Pen borderPen = new Pen(Color.White, 2))
                    {
                        graphics.DrawEllipse(borderPen, 2, 2, iconSize - 4, iconSize - 4);
                    }

                    // 数字を描画
                    string numberText = number.ToString();
                    using (Font font = new Font("Arial", 18, System.Drawing.FontStyle.Bold))
                    using (SolidBrush textBrush = new SolidBrush(Color.White))
                    {
                        // テキストのサイズを測定
                        SizeF textSize = graphics.MeasureString(numberText, font);
                        
                        // 中央に配置
                        float x = (iconSize - textSize.Width) / 2;
                        float y = (iconSize - textSize.Height) / 2;
                        
                        graphics.DrawString(numberText, font, textBrush, x, y);
                    }

                    // BitmapからIconを作成
                    IntPtr hIcon = bitmap.GetHicon();
                    Icon icon = Icon.FromHandle(hIcon);
                    
                    _errorLogger.LogInfo($"アイコン生成完了: 数字 {number}, 背景色 {backgroundColor}");
                    return icon;
                }
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("アイコン生成エラー", ex);
                return null;
            }
        }

        /// <summary>
        /// リソースの解放
        /// </summary>
        public void Dispose()
        {
            try
            {
                _currentIcon?.Dispose();
                _currentIcon = null;
                _errorLogger.LogInfo("IconManager: リソース解放完了");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("IconManager: リソース解放エラー", ex);
            }
        }
    }
}