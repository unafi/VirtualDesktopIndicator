using System;
using System.Windows;

namespace VirtualDesktopIndicator
{
    /// <summary>
    /// アプリケーションのエントリポイント
    /// </summary>
    public class Program
    {
        /// <summary>
        /// アプリケーションのメインメソッド
        /// </summary>
        /// <param name="args">コマンドライン引数</param>
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                var app = new App();
                app.Run();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"アプリケーションの起動に失敗しました。\n\n{ex.Message}", 
                    "Virtual Desktop Indicator", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
