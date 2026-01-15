using System.Collections.Generic;
using System.Drawing;

namespace VirtualDesktopIndicator.Models
{
    /// <summary>
    /// アプリケーション全体の設定情報を表すクラス
    /// </summary>
    public class AppConfiguration
    {
        /// <summary>
        /// 各デスクトップの設定リスト
        /// </summary>
        public List<DesktopConfiguration> Desktops { get; set; } = new List<DesktopConfiguration>();
        
        /// <summary>
        /// ツールチップ表示の有効/無効
        /// </summary>
        public bool ShowTooltip { get; set; } = true;
        
        /// <summary>
        /// ツールチップ表示までの遅延時間（ミリ秒）
        /// </summary>
        public int TooltipDelayMs { get; set; } = 500;
        
        /// <summary>
        /// 初回起動フラグ
        /// </summary>
        public bool IsFirstRun { get; set; } = true;
        
        /// <summary>
        /// デフォルトコンストラクタ
        /// </summary>
        public AppConfiguration()
        {
        }
        
        /// <summary>
        /// 指定されたインデックスのデスクトップ設定を取得
        /// 存在しない場合はデフォルト設定を返す
        /// </summary>
        /// <param name="index">デスクトップインデックス</param>
        /// <returns>デスクトップ設定</returns>
        public DesktopConfiguration GetDesktopConfiguration(int index)
        {
            var config = Desktops.Find(d => d.Index == index);
            if (config != null)
            {
                return config;
            }
            
            // デフォルト設定を作成して返す
            var defaultConfig = CreateDefaultDesktopConfiguration(index);
            Desktops.Add(defaultConfig);
            return defaultConfig;
        }
        
        /// <summary>
        /// デフォルトのデスクトップ設定を作成
        /// </summary>
        /// <param name="index">デスクトップインデックス</param>
        /// <returns>デフォルト設定</returns>
        private static DesktopConfiguration CreateDefaultDesktopConfiguration(int index)
        {
            return new DesktopConfiguration
            {
                Index = index,
                Name = $"デスクトップ {index}",
                BackgroundColor = Color.Blue,
                TextColor = Color.White
            };
        }
    }
}