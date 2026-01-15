using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace VirtualDesktopIndicator
{
    /// <summary>
    /// アイコンファイル生成ユーティリティ
    /// </summary>
    public static class IconGenerator
    {
        /// <summary>
        /// アプリケーションアイコンファイルを生成
        /// </summary>
        /// <param name="filePath">出力ファイルパス</param>
        public static void GenerateAppIcon(string filePath)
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

                    // 背景を描画（青色）
                    using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(0, 120, 215)))
                    {
                        graphics.FillEllipse(backgroundBrush, 2, 2, iconSize - 4, iconSize - 4);
                    }

                    // 境界線を描画
                    using (Pen borderPen = new Pen(Color.White, 2))
                    {
                        graphics.DrawEllipse(borderPen, 2, 2, iconSize - 4, iconSize - 4);
                    }

                    // "VD"テキストを描画
                    using (Font font = new Font("Arial", 10, FontStyle.Bold))
                    using (SolidBrush textBrush = new SolidBrush(Color.White))
                    {
                        // テキストのサイズを測定
                        SizeF textSize = graphics.MeasureString("VD", font);
                        
                        // 中央に配置
                        float x = (iconSize - textSize.Width) / 2;
                        float y = (iconSize - textSize.Height) / 2;
                        
                        graphics.DrawString("VD", font, textBrush, x, y);
                    }

                    // BitmapからIconを作成してファイルに保存
                    IntPtr hIcon = bitmap.GetHicon();
                    using (Icon icon = Icon.FromHandle(hIcon))
                    {
                        using (FileStream fs = new FileStream(filePath, FileMode.Create))
                        {
                            icon.Save(fs);
                        }
                    }
                }
                
                Console.WriteLine($"IconGenerator: アプリケーションアイコン生成完了 - {filePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"IconGenerator: アイコン生成エラー - {ex.Message}");
            }
        }
    }
}