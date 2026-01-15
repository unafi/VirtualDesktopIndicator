using System;

namespace VirtualDesktopIndicator.Events
{
    /// <summary>
    /// デスクトップ変更イベントの引数クラス
    /// </summary>
    public class DesktopChangedEventArgs : EventArgs
    {
        /// <summary>
        /// 変更前のデスクトップインデックス
        /// </summary>
        public int OldDesktopIndex { get; }
        
        /// <summary>
        /// 変更後のデスクトップインデックス
        /// </summary>
        public int NewDesktopIndex { get; }
        
        /// <summary>
        /// 変更時刻
        /// </summary>
        public DateTime Timestamp { get; }
        
        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="oldDesktopIndex">変更前のデスクトップインデックス</param>
        /// <param name="newDesktopIndex">変更後のデスクトップインデックス</param>
        public DesktopChangedEventArgs(int oldDesktopIndex, int newDesktopIndex)
        {
            OldDesktopIndex = oldDesktopIndex;
            NewDesktopIndex = newDesktopIndex;
            Timestamp = DateTime.Now;
        }
        
        /// <summary>
        /// オブジェクトの文字列表現を取得
        /// </summary>
        /// <returns>イベント情報の文字列</returns>
        public override string ToString()
        {
            return $"Desktop changed from {OldDesktopIndex} to {NewDesktopIndex} at {Timestamp:HH:mm:ss.fff}";
        }
    }
}