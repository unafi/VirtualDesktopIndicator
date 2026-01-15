using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using Newtonsoft.Json;
using VirtualDesktopIndicator.Models;

namespace VirtualDesktopIndicator
{
    /// <summary>
    /// 設定ファイルの管理クラス
    /// JSON形式の設定ファイルの読み書きとデフォルト設定の生成を担当
    /// </summary>
    public class ConfigurationManager
    {
        private const string ConfigFileName = "config.json";
        private readonly string _configFilePath;
        private readonly ErrorLogger _errorLogger;
        private AppConfiguration _currentConfiguration;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="errorLogger">エラーログ</param>
        public ConfigurationManager(ErrorLogger errorLogger)
        {
            _errorLogger = errorLogger ?? throw new ArgumentNullException(nameof(errorLogger));
            
            // 実行ファイルと同じディレクトリに設定ファイルを配置
            string executableDirectory = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            _configFilePath = Path.Combine(executableDirectory, ConfigFileName);
            
            _errorLogger.LogInfo($"ConfigurationManager: 初期化完了 - 設定ファイルパス: {_configFilePath}");
            
            // 設定を読み込み
            LoadConfiguration();
        }

        /// <summary>
        /// 指定されたデスクトップの設定を取得
        /// </summary>
        /// <param name="desktopIndex">デスクトップインデックス</param>
        /// <returns>デスクトップ設定</returns>
        public DesktopConfiguration GetConfiguration(int desktopIndex)
        {
            try
            {
                if (_currentConfiguration == null)
                {
                    _errorLogger.LogInfo("設定が読み込まれていません。デフォルト設定を作成します。");
                    CreateDefaultConfiguration();
                }

                return _currentConfiguration.GetDesktopConfiguration(desktopIndex);
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("設定取得エラー", ex);
                return CreateDefaultDesktopConfiguration(desktopIndex);
            }
        }

        /// <summary>
        /// デスクトップ設定を保存
        /// </summary>
        /// <param name="config">保存するデスクトップ設定</param>
        public void SaveConfiguration(DesktopConfiguration config)
        {
            try
            {
                if (_currentConfiguration == null)
                {
                    CreateDefaultConfiguration();
                }

                // 既存の設定を更新または追加
                var existingConfig = _currentConfiguration.Desktops.Find(d => d.Index == config.Index);
                if (existingConfig != null)
                {
                    existingConfig.Name = config.Name;
                    existingConfig.BackgroundColor = config.BackgroundColor;
                    existingConfig.TextColor = config.TextColor;
                }
                else
                {
                    _currentConfiguration.Desktops.Add(config);
                }

                // ファイルに保存
                SaveConfigurationToFile();
                
                _errorLogger.LogInfo($"デスクトップ {config.Index} の設定を保存しました");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("設定保存エラー", ex);
            }
        }

        /// <summary>
        /// 設定ファイルを読み込み
        /// </summary>
        public void LoadConfiguration()
        {
            try
            {
                if (File.Exists(_configFilePath))
                {
                    string jsonContent = File.ReadAllText(_configFilePath);
                    var settings = new JsonSerializerSettings
                    {
                        Converters = { new ColorJsonConverter() }
                    };
                    
                    _currentConfiguration = JsonConvert.DeserializeObject<AppConfiguration>(jsonContent, settings);
                    
                    if (_currentConfiguration != null)
                    {
                        _errorLogger.LogInfo($"設定ファイルを読み込みました - {_currentConfiguration.Desktops.Count}個のデスクトップ設定");
                    }
                    else
                    {
                        _errorLogger.LogInfo("設定ファイルの内容が無効です。デフォルト設定を作成します。");
                        CreateDefaultConfiguration();
                    }
                }
                else
                {
                    _errorLogger.LogInfo("設定ファイルが存在しません。デフォルト設定を作成します。");
                    CreateDefaultConfiguration();
                }
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("設定読み込みエラー", ex);
                _errorLogger.LogInfo("デフォルト設定を作成します。");
                CreateDefaultConfiguration();
            }
        }

        /// <summary>
        /// デフォルト設定を作成
        /// </summary>
        public void CreateDefaultConfiguration()
        {
            try
            {
                _currentConfiguration = new AppConfiguration
                {
                    ShowTooltip = true,
                    TooltipDelayMs = 500,
                    IsFirstRun = true,
                    Desktops = new List<DesktopConfiguration>()
                };

                // デフォルトのデスクトップ設定を作成（1-9）
                Color[] defaultColors = {
                    Color.Blue, Color.Red, Color.Green, Color.Orange, Color.Purple,
                    Color.Brown, Color.Pink, Color.Gray, Color.DarkBlue
                };

                for (int i = 1; i <= 9; i++)
                {
                    var desktopConfig = new DesktopConfiguration
                    {
                        Index = i,
                        Name = $"デスクトップ {i}",
                        BackgroundColor = defaultColors[i - 1],
                        TextColor = Color.White
                    };
                    
                    _currentConfiguration.Desktops.Add(desktopConfig);
                }

                // ファイルに保存
                SaveConfigurationToFile();
                
                _errorLogger.LogInfo("デフォルト設定を作成しました");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("デフォルト設定作成エラー", ex);
            }
        }

        /// <summary>
        /// 設定をファイルに保存
        /// </summary>
        private void SaveConfigurationToFile()
        {
            try
            {
                var settings = new JsonSerializerSettings
                {
                    Formatting = Formatting.Indented,
                    Converters = { new ColorJsonConverter() }
                };
                
                string jsonContent = JsonConvert.SerializeObject(_currentConfiguration, settings);
                File.WriteAllText(_configFilePath, jsonContent);
                
                _errorLogger.LogInfo($"設定ファイルを保存しました - {_configFilePath}");
            }
            catch (Exception ex)
            {
                _errorLogger.LogError("ファイル保存エラー", ex);
                throw;
            }
        }

        /// <summary>
        /// デフォルトのデスクトップ設定を作成
        /// </summary>
        /// <param name="index">デスクトップインデックス</param>
        /// <returns>デフォルト設定</returns>
        private static DesktopConfiguration CreateDefaultDesktopConfiguration(int index)
        {
            Color[] defaultColors = {
                Color.Blue, Color.Red, Color.Green, Color.Orange, Color.Purple,
                Color.Brown, Color.Pink, Color.Gray, Color.DarkBlue
            };

            Color backgroundColor = (index >= 1 && index <= 9) ? defaultColors[index - 1] : Color.Blue;

            return new DesktopConfiguration
            {
                Index = index,
                Name = $"デスクトップ {index}",
                BackgroundColor = backgroundColor,
                TextColor = Color.White
            };
        }

        /// <summary>
        /// 現在の設定を取得
        /// </summary>
        public AppConfiguration CurrentConfiguration => _currentConfiguration;

        /// <summary>
        /// 設定ファイルのパスを取得
        /// </summary>
        public string ConfigFilePath => _configFilePath;
    }

    /// <summary>
    /// Color型のJSONシリアライゼーション用コンバーター
    /// </summary>
    public class ColorJsonConverter : JsonConverter<Color>
    {
        public override void WriteJson(JsonWriter writer, Color value, JsonSerializer serializer)
        {
            writer.WriteValue($"#{value.A:X2}{value.R:X2}{value.G:X2}{value.B:X2}");
        }

        public override Color ReadJson(JsonReader reader, Type objectType, Color existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            try
            {
                string colorString = reader.Value?.ToString();
                if (string.IsNullOrEmpty(colorString))
                {
                    return Color.Blue; // デフォルト色
                }

                // #AARRGGBB形式の解析
                if (colorString.StartsWith("#") && colorString.Length == 9)
                {
                    int argb = Convert.ToInt32(colorString.Substring(1), 16);
                    return Color.FromArgb(argb);
                }
                
                // 名前付き色の解析を試行
                return Color.FromName(colorString);
            }
            catch (Exception)
            {
                return Color.Blue; // エラー時はデフォルト色
            }
        }
    }
}