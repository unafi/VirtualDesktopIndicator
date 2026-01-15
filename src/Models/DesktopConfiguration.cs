using System.Drawing;

namespace VirtualDesktopIndicator.Models
{
    /// <summary>
    /// 個別デスクトップの設定情報を表すクラス
    /// </summary>
    public class DesktopConfiguration
    {
        /// <summary>
        /// デスクトップのインデックス（1から開始）
        /// </summary>
        public int Index { get; set; }
        
        /// <summary>
        /// デスクトップの表示名
        /// </summary>
        public string Name { get; set; } = string.Empty;
        
        /// <summary>
        /// アイコンの背景色
        /// </summary>
        public Color BackgroundColor { get; set; } = Color.Blue;
        
        /// <summary>
        /// テキストの色
        /// </summary>
        public Color TextColor { get; set; } = Color.White;
        
        /// <summary>
        /// デフォルトコンストラクタ
        /// </summary>
        public DesktopConfiguration()
        {
        }
        
        /// <summary>
        /// パラメータ付きコンストラクタ
        /// </summary>
        /// <param name="index">デスクトップインデックス</param>
        /// <param name="name">デスクトップ名</param>
        /// <param name="backgroundColor">背景色</param>
        /// <param name="textColor">テキスト色</param>
        public DesktopConfiguration(int index, string name, Color backgroundColor, Color textColor)
        {
            Index = index;
            Name = name;
            BackgroundColor = backgroundColor;
            TextColor = textColor;
        }
        
        /// <summary>
        /// オブジェクトの文字列表現を取得
        /// </summary>
        /// <returns>設定情報の文字列</returns>
        public override string ToString()
        {
            return $"Desktop {Index}: {Name} (BG: {BackgroundColor}, Text: {TextColor})";
        }
    }
}