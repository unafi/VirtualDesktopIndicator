# Virtual Desktop Indicator - C#初心者向け技術ガイド

このドキュメントは、C#とWPFの初心者向けに、Virtual Desktop Indicatorアプリケーションで使用している技術を詳しく解説します。

## 目次

1. [WPFとは](#wpfとは)
2. [WPFアプリケーションの基本構成](#wpfアプリケーションの基本構成)
3. [実行フロー（Mainから始まる流れ）](#実行フロー)
4. [このアプリケーションで使用している技術](#使用技術)
5. [レジストリ監視の仕組み](#レジストリ監視)
6. [イベント処理の仕組み](#イベント処理)
7. [アイコン生成の仕組み](#アイコン生成)

---

## WPFとは

**WPF (Windows Presentation Foundation)** は、Windowsデスクトップアプリケーションを作成するためのMicrosoft製のUIフレームワークです。

### WPFの特徴

1. **XAMLによるUI定義**
   - XMLベースの言語でUIを宣言的に記述できる
   - デザインとロジックを分離できる

2. **リッチなグラフィックス**
   - DirectXベースの描画エンジン
   - アニメーション、3D、透明度などの高度な表現が可能

3. **データバインディング**
   - UIとデータを自動的に同期できる
   - MVVMパターンとの相性が良い

4. **.NET Frameworkとの統合**
   - C#やVB.NETで開発できる
   - .NETの豊富なライブラリを活用できる

### WPFとWindows Formsの違い

| 項目 | WPF | Windows Forms |
|------|-----|---------------|
| UI定義 | XAML + C# | C#のみ |
| 描画エンジン | DirectX | GDI+ |
| レイアウト | 柔軟（Grid, StackPanelなど） | 固定的（座標指定） |
| スタイリング | 高度（テンプレート、スタイル） | 基本的 |

---


## WPFアプリケーションの基本構成

WPFアプリケーションを作成するために必要なファイルと構成を説明します。

### 必須ファイル

#### 1. プロジェクトファイル (.csproj)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>  <!-- Windowsアプリケーション -->
    <TargetFramework>net471</TargetFramework>
    <UseWPF>true</UseWPF>  <!-- WPFを使用 -->
  </PropertyGroup>
</Project>
```

- `OutputType`: `WinExe`でGUIアプリケーション、`Exe`でコンソールアプリケーション
- `UseWPF`: WPFを有効化

#### 2. App.xaml（アプリケーション定義）

```xml
<Application x:Class="VirtualDesktopIndicator.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             Startup="Application_Startup">
</Application>
```

**役割:**
- アプリケーション全体の設定
- 起動時のイベントハンドラー指定
- グローバルリソース（スタイル、テンプレート）の定義

#### 3. App.xaml.cs（アプリケーションロジック）

```csharp
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // アプリケーション起動時の処理
        base.OnStartup(e);
    }
}
```

**役割:**
- アプリケーションのライフサイクル管理
- 初期化処理
- グローバルな例外処理

#### 4. Program.cs（エントリポイント）

```csharp
public class Program
{
    [STAThread]  // WPFアプリケーションに必須
    public static void Main(string[] args)
    {
        var app = new App();
        app.Run();
    }
}
```

**役割:**
- アプリケーションの起動ポイント
- `[STAThread]`属性でシングルスレッドアパートメントモデルを指定

### フォルダ構成

```
VirtualDesktopIndicator/
├── src/                          # ソースコードフォルダ
│   ├── App.xaml                  # アプリケーション定義
│   ├── App.xaml.cs               # アプリケーションロジック
│   ├── Program.cs                # エントリポイント
│   ├── DesktopIndicatorWindow.cs # メインウィンドウ
│   ├── VirtualDesktopWatcher.cs  # デスクトップ監視
│   ├── ConfigurationManager.cs   # 設定管理
│   ├── IconManager.cs            # アイコン管理
│   ├── IconGenerator.cs          # アイコン生成
│   ├── ErrorLogger.cs            # エラーログ
│   ├── Models/                   # データモデル
│   │   ├── AppConfiguration.cs
│   │   └── DesktopConfiguration.cs
│   └── Events/                   # イベント定義
│       └── DesktopChangedEventArgs.cs
├── bin/                          # ビルド出力
└── obj/                          # 中間ファイル
```

---


## 実行フロー

アプリケーションが起動してから動作するまでの流れを詳しく説明します。

### 1. プログラム起動（Program.cs）

```csharp
[STAThread]
public static void Main(string[] args)
{
    var app = new App();  // Appクラスのインスタンス作成
    app.Run();            // アプリケーション実行
}
```

**ポイント:**
- `[STAThread]`: WPFはシングルスレッドアパートメント（STA）モデルが必須
- `Main`メソッドが.exeファイルの実行開始点
- `app.Run()`でメッセージループが開始される

### 2. アプリケーション初期化（App.xaml.cs）

```csharp
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    
    // 1. エラーログの初期化
    _errorLogger = new ErrorLogger();
    
    // 2. コンポーネントの初期化
    InitializeComponents();
    
    // 3. メインウィンドウの作成・表示
    _indicatorWindow = new DesktopIndicatorWindow(...);
    _indicatorWindow.Show();
    
    // 4. 初回起動ガイドの表示
    ShowStartupGuide();
}
```

**実行順序:**
1. エラーログシステムの準備
2. 設定ファイルの読み込み（ConfigurationManager）
3. デスクトップ監視の開始（VirtualDesktopWatcher）
4. アイコン管理の準備（IconManager）
5. メインウィンドウの表示
6. 使い方ガイドの表示

### 3. コンポーネント初期化（InitializeComponents）

```csharp
private void InitializeComponents()
{
    // 設定マネージャー: config.jsonの読み込み
    _configManager = new ConfigurationManager(_errorLogger);
    
    // デスクトップウォッチャー: レジストリ監視の準備
    _watcher = new VirtualDesktopWatcher(_errorLogger);
    
    // アイコンマネージャー: タスクバーアイコンの準備
    _iconManager = new IconManager(_errorLogger);
    
    // 監視開始
    _watcher.StartWatching();
}
```

**各コンポーネントの役割:**
- **ConfigurationManager**: デスクトップ名・色の設定を管理
- **VirtualDesktopWatcher**: レジストリを監視してデスクトップ変更を検出
- **IconManager**: タスクバーアイコンを動的に生成・更新

### 4. メインウィンドウ表示（DesktopIndicatorWindow）

```csharp
public DesktopIndicatorWindow(...)
{
    // ウィンドウの基本設定
    Title = "Desktop 1";
    Width = 120;
    Height = 80;
    WindowStyle = WindowStyle.ToolWindow;
    
    // UIの作成
    CreateUI();
    
    // 初期表示
    UpdateDisplay();
    
    // イベント登録
    _watcher.DesktopChanged += OnDesktopChanged;
}
```

**ウィンドウの特徴:**
- `WindowStyle.ToolWindow`: 小さなツールウィンドウスタイル
- `Topmost = false`: 常に最前面ではない
- `ShowInTaskbar = true`: タスクバーに表示

### 5. デスクトップ監視ループ（VirtualDesktopWatcher）

```csharp
private async Task MonitorDesktopChanges(CancellationToken cancellationToken)
{
    while (!cancellationToken.IsCancellationRequested)
    {
        // 1. レジストリから現在のデスクトップ番号を取得
        int newDesktopIndex = GetCurrentDesktopIndex();
        
        // 2. 変更があった場合
        if (newDesktopIndex != _currentDesktopIndex)
        {
            // 3. イベントを発火
            OnDesktopChanged(oldIndex, newDesktopIndex);
        }
        
        // 4. 500ms待機
        await Task.Delay(500, cancellationToken);
    }
}
```

**監視の仕組み:**
- 500msごとにレジストリをチェック（ポーリング方式）
- 変更を検出したらイベントを発火
- 非同期処理（async/await）でUIをブロックしない

### 6. デスクトップ変更時の処理

```
デスクトップ切り替え
    ↓
レジストリ値が変更
    ↓
VirtualDesktopWatcher が検出
    ↓
DesktopChanged イベント発火
    ↓
DesktopIndicatorWindow が受信
    ↓
UpdateDisplay() で表示更新
    ↓
IconManager でアイコン更新
```

### 7. アプリケーション終了

```csharp
protected override void OnExit(ExitEventArgs e)
{
    _watcher?.Dispose();      // 監視停止
    _iconManager?.Dispose();  // アイコン解放
    _errorLogger?.Dispose();  // ログ終了
    base.OnExit(e);
}
```

**クリーンアップ:**
- 監視タスクの停止
- リソースの解放
- ログファイルのクローズ

---


## 使用技術

このアプリケーションで使用している主要な技術を解説します。

### 1. WPF (Windows Presentation Foundation)

**使用箇所:** UI全般

```csharp
// コードでUIを作成（XAMLを使わない方式）
var grid = new Grid();
var textBlock = new TextBlock
{
    Text = "デスクトップ 1",
    FontSize = 36,
    HorizontalAlignment = HorizontalAlignment.Center
};
grid.Children.Add(textBlock);
Content = grid;
```

**特徴:**
- このアプリではXAMLを使わず、C#コードでUIを構築
- 動的なUI生成が容易
- WPFの豊富なコントロールを活用

### 2. System.Drawing（GDI+）

**使用箇所:** アイコン生成

```csharp
using (Bitmap bitmap = new Bitmap(32, 32))
using (Graphics graphics = Graphics.FromImage(bitmap))
{
    // 円を描画
    graphics.FillEllipse(backgroundBrush, 2, 2, 28, 28);
    
    // 数字を描画
    graphics.DrawString("1", font, textBrush, x, y);
    
    // Iconに変換
    Icon icon = Icon.FromHandle(bitmap.GetHicon());
}
```

**ポイント:**
- `Bitmap`: ピクセルベースの画像
- `Graphics`: 描画操作を提供
- `Icon`: Windowsアイコン形式

### 3. Microsoft.Win32.Registry

**使用箇所:** デスクトップ番号の取得

```csharp
using (var key = Registry.CurrentUser.OpenSubKey(
    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops"))
{
    // 現在のデスクトップGUIDを取得
    var currentDesktopIdBytes = key.GetValue("CurrentVirtualDesktop") as byte[];
    
    // 全デスクトップのリストを取得
    var desktopIdsBytes = key.GetValue("VirtualDesktopIDs") as byte[];
}
```

**レジストリキー:**
- `HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops`
- `CurrentVirtualDesktop`: 現在のデスクトップのGUID（16バイト）
- `VirtualDesktopIDs`: 全デスクトップのGUIDリスト（16バイト×デスクトップ数）

### 4. System.Threading.Tasks（非同期処理）

**使用箇所:** デスクトップ監視ループ

```csharp
private Task _monitoringTask;
private CancellationTokenSource _cancellationTokenSource;

public void StartWatching()
{
    _cancellationTokenSource = new CancellationTokenSource();
    _monitoringTask = Task.Run(() => 
        MonitorDesktopChanges(_cancellationTokenSource.Token));
}

private async Task MonitorDesktopChanges(CancellationToken token)
{
    while (!token.IsCancellationRequested)
    {
        // 処理
        await Task.Delay(500, token);
    }
}
```

**非同期処理のメリット:**
- UIスレッドをブロックしない
- キャンセル可能（CancellationToken）
- リソース効率が良い

### 5. イベント駆動アーキテクチャ

**使用箇所:** デスクトップ変更通知

```csharp
// イベント定義
public event EventHandler<DesktopChangedEventArgs> DesktopChanged;

// イベント発火
protected virtual void OnDesktopChanged(int oldIndex, int newIndex)
{
    var args = new DesktopChangedEventArgs(oldIndex, newIndex);
    DesktopChanged?.Invoke(this, args);
}

// イベント購読
_watcher.DesktopChanged += OnDesktopChanged;
```

**イベントパターンの利点:**
- 疎結合な設計
- 複数のリスナーが可能
- .NETの標準パターン

### 6. Newtonsoft.Json（JSON処理）

**使用箇所:** 設定ファイルの読み書き

```csharp
// 読み込み
var config = JsonConvert.DeserializeObject<AppConfiguration>(jsonContent);

// 書き込み
var settings = new JsonSerializerSettings
{
    Formatting = Formatting.Indented,
    Converters = { new ColorJsonConverter() }
};
string json = JsonConvert.SerializeObject(config, settings);
```

**カスタムコンバーター:**
```csharp
public class ColorJsonConverter : JsonConverter<Color>
{
    public override void WriteJson(JsonWriter writer, Color value, ...)
    {
        writer.WriteValue($"#{value.A:X2}{value.R:X2}{value.G:X2}{value.B:X2}");
    }
}
```

### 7. IDisposableパターン（リソース管理）

**使用箇所:** 全てのマネージャークラス

```csharp
public class VirtualDesktopWatcher : IDisposable
{
    private bool _disposed = false;
    
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                // マネージドリソースの解放
                _cancellationTokenSource?.Dispose();
            }
            _disposed = true;
        }
    }
}
```

**リソース管理のベストプラクティス:**
- `IDisposable`インターフェースの実装
- `using`ステートメントでの自動解放
- ファイナライザーの抑制

---


## レジストリ監視

Windowsレジストリを使用して仮想デスクトップの状態を監視する仕組みを詳しく解説します。

### レジストリとは

**レジストリ (Windows Registry)** は、Windowsの設定情報を階層的に保存するデータベースです。

**構造:**
```
HKEY_CURRENT_USER (HKCU)
└── SOFTWARE
    └── Microsoft
        └── Windows
            └── CurrentVersion
                └── Explorer
                    └── VirtualDesktops
                        ├── CurrentVirtualDesktop (REG_BINARY)
                        └── VirtualDesktopIDs (REG_BINARY)
```

### 仮想デスクトップのレジストリキー

#### 1. CurrentVirtualDesktop

**型:** REG_BINARY（バイナリデータ）  
**サイズ:** 16バイト（GUID）  
**内容:** 現在アクティブなデスクトップの一意識別子

```csharp
var currentDesktopIdBytes = key.GetValue("CurrentVirtualDesktop") as byte[];
// 例: [A1, B2, C3, D4, E5, F6, G7, H8, I9, J0, K1, L2, M3, N4, O5, P6]

Guid currentDesktopId = new Guid(currentDesktopIdBytes.Take(16).ToArray());
// 例: a1b2c3d4-e5f6-g7h8-i9j0-k1l2m3n4o5p6
```

#### 2. VirtualDesktopIDs

**型:** REG_BINARY（バイナリデータ）  
**サイズ:** 16バイト × デスクトップ数  
**内容:** 全ての仮想デスクトップのGUIDリスト

```csharp
var desktopIdsBytes = key.GetValue("VirtualDesktopIDs") as byte[];
// 例: 48バイト（3つのデスクトップ）

int desktopCount = desktopIdsBytes.Length / 16;  // 3

// 各デスクトップのGUIDを抽出
for (int i = 0; i < desktopCount; i++)
{
    int offset = i * 16;
    Guid desktopId = new Guid(desktopIdsBytes.Skip(offset).Take(16).ToArray());
}
```

### デスクトップ番号の取得アルゴリズム

```csharp
public int GetCurrentDesktopIndex()
{
    // 1. レジストリキーを開く
    using (var key = Registry.CurrentUser.OpenSubKey(
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops"))
    {
        // 2. 現在のデスクトップGUIDを取得
        var currentBytes = key.GetValue("CurrentVirtualDesktop") as byte[];
        Guid currentGuid = new Guid(currentBytes.Take(16).ToArray());
        
        // 3. 全デスクトップのGUIDリストを取得
        var allBytes = key.GetValue("VirtualDesktopIDs") as byte[];
        int count = allBytes.Length / 16;
        
        // 4. 現在のGUIDがリストの何番目かを検索
        for (int i = 0; i < count; i++)
        {
            Guid desktopGuid = new Guid(allBytes.Skip(i * 16).Take(16).ToArray());
            
            if (desktopGuid == currentGuid)
            {
                return i + 1;  // 1から開始
            }
        }
    }
}
```

**処理の流れ:**
1. レジストリから現在のデスクトップGUIDを読み取る
2. 全デスクトップのGUIDリストを読み取る
3. 現在のGUIDがリストの何番目かを検索
4. インデックス（0始まり）に1を加えて返す

### ポーリング方式の監視

レジストリの変更を検出するために、定期的にチェックする方式を採用しています。

```csharp
private async Task MonitorDesktopChanges(CancellationToken token)
{
    while (!token.IsCancellationRequested)
    {
        try
        {
            // 現在のデスクトップ番号を取得
            int newIndex = GetCurrentDesktopIndex();
            
            // 前回と異なる場合
            if (newIndex != _currentDesktopIndex)
            {
                int oldIndex = _currentDesktopIndex;
                _currentDesktopIndex = newIndex;
                
                // イベント発火
                OnDesktopChanged(oldIndex, newIndex);
            }
            
            // 500ms待機
            await Task.Delay(500, token);
        }
        catch (Exception ex)
        {
            // エラーログ記録
            _errorLogger.LogError("監視エラー", ex);
            await Task.Delay(1000, token);
        }
    }
}
```

**ポーリング間隔の選択:**
- **500ms**: レスポンスと負荷のバランス
- 短すぎる（100ms以下）: CPU負荷が高い
- 長すぎる（2000ms以上）: 反応が遅い

### レジストリアクセスの注意点

#### 1. 権限

```csharp
// 読み取り専用でオープン（権限不要）
using (var key = Registry.CurrentUser.OpenSubKey(path, false))
{
    // 読み取り操作
}
```

- `HKEY_CURRENT_USER`は現在のユーザーの設定
- 読み取りには管理者権限不要
- 書き込みには注意が必要

#### 2. エラーハンドリング

```csharp
try
{
    using (var key = Registry.CurrentUser.OpenSubKey(path))
    {
        if (key == null)
        {
            // キーが存在しない
            return defaultValue;
        }
        
        var value = key.GetValue("CurrentVirtualDesktop") as byte[];
        if (value == null || value.Length < 16)
        {
            // 値が無効
            return defaultValue;
        }
    }
}
catch (Exception ex)
{
    // アクセスエラー
    _errorLogger.LogError("レジストリアクセスエラー", ex);
    return defaultValue;
}
```

**チェック項目:**
- キーの存在確認
- 値の型確認
- データサイズの検証
- 例外処理

#### 3. パフォーマンス

```csharp
// ❌ 悪い例: 毎回キーを開く
for (int i = 0; i < 1000; i++)
{
    using (var key = Registry.CurrentUser.OpenSubKey(path))
    {
        var value = key.GetValue("CurrentVirtualDesktop");
    }
}

// ✅ 良い例: キーを再利用
using (var key = Registry.CurrentUser.OpenSubKey(path))
{
    for (int i = 0; i < 1000; i++)
    {
        var value = key.GetValue("CurrentVirtualDesktop");
    }
}
```

### なぜレジストリ方式を採用したか

#### COM API方式との比較

| 項目 | レジストリ方式 | COM API方式 |
|------|---------------|-------------|
| 実装の複雑さ | シンプル | 複雑 |
| Windows互換性 | 高い（Win10/11） | バージョン依存 |
| 権限要件 | 不要 | 場合により必要 |
| パフォーマンス | 良好 | 良好 |
| 安定性 | 高い | バージョンで変動 |

**結論:** レジストリ方式の方が安定性と互換性が高いため採用

---


## イベント処理

C#のイベント駆動プログラミングについて、このアプリケーションの実装を例に解説します。

### イベントとは

**イベント (Event)** は、何かが発生したことを通知する仕組みです。

**例:**
- ボタンがクリックされた
- デスクトップが切り替わった
- ファイルが変更された

### イベントの基本構造

#### 1. イベント引数クラスの定義

```csharp
public class DesktopChangedEventArgs : EventArgs
{
    // イベントに関する情報を保持
    public int OldDesktopIndex { get; }
    public int NewDesktopIndex { get; }
    public DateTime Timestamp { get; }
    
    public DesktopChangedEventArgs(int oldIndex, int newIndex)
    {
        OldDesktopIndex = oldIndex;
        NewDesktopIndex = newIndex;
        Timestamp = DateTime.Now;
    }
}
```

**ポイント:**
- `EventArgs`を継承
- イベントに関連するデータを保持
- 読み取り専用プロパティ（get only）

#### 2. イベントの宣言

```csharp
public class VirtualDesktopWatcher
{
    // イベントの宣言
    public event EventHandler<DesktopChangedEventArgs> DesktopChanged;
}
```

**構文:**
```csharp
public event EventHandler<TEventArgs> EventName;
```

- `EventHandler<T>`: .NETの標準イベントデリゲート
- `T`: イベント引数の型

#### 3. イベントの発火

```csharp
protected virtual void OnDesktopChanged(int oldIndex, int newIndex)
{
    // イベント引数を作成
    var args = new DesktopChangedEventArgs(oldIndex, newIndex);
    
    // イベントを発火（null チェック付き）
    DesktopChanged?.Invoke(this, args);
}
```

**null条件演算子 (`?.`):**
- イベントにリスナーがいない場合は何もしない
- `NullReferenceException`を防ぐ

#### 4. イベントの購読

```csharp
public class DesktopIndicatorWindow
{
    public DesktopIndicatorWindow(VirtualDesktopWatcher watcher)
    {
        // イベントハンドラーを登録
        watcher.DesktopChanged += OnDesktopChanged;
    }
    
    // イベントハンドラーメソッド
    private void OnDesktopChanged(object sender, DesktopChangedEventArgs e)
    {
        // UIスレッドで実行
        Dispatcher.Invoke(() =>
        {
            _currentDesktopIndex = e.NewDesktopIndex;
            UpdateDisplay();
        });
    }
}
```

**イベントハンドラーの署名:**
```csharp
void MethodName(object sender, TEventArgs e)
```

- `sender`: イベントを発火したオブジェクト
- `e`: イベント引数

### イベントの購読解除

```csharp
protected override void OnClosed(EventArgs e)
{
    // イベントハンドラーを解除
    if (_watcher != null)
    {
        _watcher.DesktopChanged -= OnDesktopChanged;
    }
    
    base.OnClosed(e);
}
```

**重要:** メモリリークを防ぐため、不要になったら必ず解除

### スレッドセーフなイベント処理

#### 問題: 別スレッドからのUI更新

```csharp
// ❌ 悪い例: バックグラウンドスレッドから直接UI更新
private void OnDesktopChanged(object sender, DesktopChangedEventArgs e)
{
    // InvalidOperationException が発生
    _desktopNumberText.Text = e.NewDesktopIndex.ToString();
}
```

**エラー:** "別のスレッドが所有しているため、呼び出し元のスレッドはこのオブジェクトにアクセスできません。"

#### 解決策: Dispatcher.Invoke

```csharp
// ✅ 良い例: UIスレッドで実行
private void OnDesktopChanged(object sender, DesktopChangedEventArgs e)
{
    Dispatcher.Invoke(() =>
    {
        _currentDesktopIndex = e.NewDesktopIndex;
        UpdateDisplay();
    });
}
```

**Dispatcher:**
- WPFのUIスレッドへのアクセスを提供
- `Invoke`: 同期実行（完了まで待機）
- `BeginInvoke`: 非同期実行（すぐに戻る）

### イベント駆動アーキテクチャの利点

#### 1. 疎結合

```csharp
// VirtualDesktopWatcher は DesktopIndicatorWindow を知らない
public class VirtualDesktopWatcher
{
    public event EventHandler<DesktopChangedEventArgs> DesktopChanged;
    
    // 誰がリスナーかは関係ない
    protected virtual void OnDesktopChanged(int oldIndex, int newIndex)
    {
        DesktopChanged?.Invoke(this, new DesktopChangedEventArgs(oldIndex, newIndex));
    }
}
```

**メリット:**
- コンポーネント間の依存関係が少ない
- テストが容易
- 拡張性が高い

#### 2. 複数のリスナー

```csharp
// 複数のオブジェクトが同じイベントを購読可能
watcher.DesktopChanged += window.OnDesktopChanged;
watcher.DesktopChanged += logger.OnDesktopChanged;
watcher.DesktopChanged += notifier.OnDesktopChanged;
```

#### 3. 非同期処理との相性

```csharp
private async Task MonitorDesktopChanges(CancellationToken token)
{
    while (!token.IsCancellationRequested)
    {
        int newIndex = GetCurrentDesktopIndex();
        
        if (newIndex != _currentDesktopIndex)
        {
            // 非同期タスクからイベント発火
            OnDesktopChanged(_currentDesktopIndex, newIndex);
            _currentDesktopIndex = newIndex;
        }
        
        await Task.Delay(500, token);
    }
}
```

### イベントのベストプラクティス

#### 1. イベント名の命名規則

```csharp
// ✅ 良い例: 過去形または現在進行形
public event EventHandler<DesktopChangedEventArgs> DesktopChanged;
public event EventHandler<DesktopChangingEventArgs> DesktopChanging;

// ❌ 悪い例: 動詞の原形
public event EventHandler<DesktopChangedEventArgs> ChangeDesktop;
```

#### 2. イベント発火メソッドの命名

```csharp
// ✅ 良い例: On + イベント名
protected virtual void OnDesktopChanged(int oldIndex, int newIndex)
{
    DesktopChanged?.Invoke(this, new DesktopChangedEventArgs(oldIndex, newIndex));
}
```

#### 3. イベント引数の設計

```csharp
// ✅ 良い例: 必要な情報を全て含む
public class DesktopChangedEventArgs : EventArgs
{
    public int OldDesktopIndex { get; }
    public int NewDesktopIndex { get; }
    public DateTime Timestamp { get; }
}

// ❌ 悪い例: 情報が不足
public class DesktopChangedEventArgs : EventArgs
{
    public int NewDesktopIndex { get; }
    // OldDesktopIndex がない
}
```

#### 4. スレッドセーフティ

```csharp
// ✅ 良い例: null条件演算子を使用
DesktopChanged?.Invoke(this, args);

// ❌ 悪い例: 競合状態の可能性
if (DesktopChanged != null)
{
    // この間に別スレッドで解除される可能性
    DesktopChanged(this, args);
}
```

### WPFの標準イベント

WPFには多くの組み込みイベントがあります。

```csharp
// ウィンドウイベント
protected override void OnClosing(CancelEventArgs e)
{
    // ウィンドウが閉じる前
    base.OnClosing(e);
}

protected override void OnClosed(EventArgs e)
{
    // ウィンドウが閉じた後
    base.OnClosed(e);
}

// マウスイベント
private void Button_Click(object sender, RoutedEventArgs e)
{
    // ボタンクリック
}

// コンテキストメニューイベント
private void Settings_Click(object sender, RoutedEventArgs e)
{
    // メニュー項目クリック
}
```

---


## アイコン生成

タスクバーアイコンを動的に生成する仕組みを詳しく解説します。

### アイコン生成の流れ

```
デスクトップ変更
    ↓
IconManager.UpdateTaskbarIcon() 呼び出し
    ↓
GenerateIcon() でビットマップ作成
    ↓
数字と背景色を描画
    ↓
Bitmap → Icon 変換
    ↓
WPFウィンドウのアイコンに設定
```

### System.Drawing による描画

#### 1. Bitmapの作成

```csharp
const int iconSize = 32;  // 32x32ピクセル

using (Bitmap bitmap = new Bitmap(iconSize, iconSize))
{
    // ビットマップに描画
}
```

**Bitmap:**
- ピクセルベースの画像
- メモリ上に画像データを保持
- GDI+で描画可能

#### 2. Graphicsオブジェクトの取得

```csharp
using (Graphics graphics = Graphics.FromImage(bitmap))
{
    // アンチエイリアシングを有効化（滑らかな描画）
    graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
    
    // 描画処理
}
```

**Graphics:**
- 描画操作を提供するクラス
- 線、図形、テキストなどを描画

**アンチエイリアシング:**
- ギザギザを滑らかにする技術
- 見た目が美しくなる

#### 3. 背景の描画（円）

```csharp
using (SolidBrush backgroundBrush = new SolidBrush(backgroundColor))
{
    // 円を塗りつぶし
    graphics.FillEllipse(backgroundBrush, 2, 2, iconSize - 4, iconSize - 4);
}
```

**FillEllipse:**
```csharp
FillEllipse(Brush brush, int x, int y, int width, int height)
```

- `x, y`: 左上の座標
- `width, height`: 幅と高さ
- 正方形の領域に円を描画

**座標系:**
```
(0,0) ────────────> X
  │
  │    (2,2)
  │      ┌──────┐
  │      │ 円  │
  │      └──────┘
  │         (30,30)
  ↓
  Y
```

#### 4. 境界線の描画

```csharp
using (Pen borderPen = new Pen(Color.White, 2))
{
    // 円の輪郭を描画
    graphics.DrawEllipse(borderPen, 2, 2, iconSize - 4, iconSize - 4);
}
```

**Pen:**
- 線を描画するためのオブジェクト
- 色と太さを指定

#### 5. 数字の描画

```csharp
string numberText = number.ToString();  // "1", "2", ...

using (Font font = new Font("Arial", 18, System.Drawing.FontStyle.Bold))
using (SolidBrush textBrush = new SolidBrush(Color.White))
{
    // テキストのサイズを測定
    SizeF textSize = graphics.MeasureString(numberText, font);
    
    // 中央に配置するための座標計算
    float x = (iconSize - textSize.Width) / 2;
    float y = (iconSize - textSize.Height) / 2;
    
    // テキストを描画
    graphics.DrawString(numberText, font, textBrush, x, y);
}
```

**中央配置の計算:**
```
アイコンサイズ: 32px
テキスト幅: 12px

X座標 = (32 - 12) / 2 = 10px
Y座標 = (32 - 16) / 2 = 8px

     10px
    ┌────┐
  8px│ 1 │
    └────┘
```

### Bitmap から Icon への変換

```csharp
// BitmapからIconハンドルを取得
IntPtr hIcon = bitmap.GetHicon();

// IconハンドルからIconオブジェクトを作成
Icon icon = Icon.FromHandle(hIcon);
```

**Win32 API の利用:**
- `GetHicon()`: BitmapをWindowsアイコンハンドルに変換
- `Icon.FromHandle()`: ハンドルからIconオブジェクトを作成

### WPFウィンドウへの適用

```csharp
Application.Current.Dispatcher.Invoke(() =>
{
    if (Application.Current.MainWindow != null)
    {
        // IconをBitmapSourceに変換
        var iconSource = Imaging.CreateBitmapSourceFromHIcon(
            icon.Handle,
            Int32Rect.Empty,
            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
        
        // ウィンドウのアイコンに設定
        Application.Current.MainWindow.Icon = iconSource;
    }
});
```

**System.Drawing と WPF の違い:**
- `System.Drawing.Icon`: GDI+のアイコン
- `System.Windows.Media.ImageSource`: WPFの画像
- 変換が必要

### リソース管理

#### 1. usingステートメント

```csharp
using (Bitmap bitmap = new Bitmap(32, 32))
using (Graphics graphics = Graphics.FromImage(bitmap))
using (SolidBrush brush = new SolidBrush(Color.Blue))
{
    // 使用
}  // 自動的にDispose()が呼ばれる
```

**メリット:**
- メモリリークを防ぐ
- GDI+リソースの適切な解放
- コードが簡潔

#### 2. 古いアイコンの解放

```csharp
public void UpdateTaskbarIcon(int desktopIndex, Color backgroundColor)
{
    Icon newIcon = GenerateIcon(desktopIndex, backgroundColor);
    
    if (newIcon != null)
    {
        // 古いアイコンを解放
        _currentIcon?.Dispose();
        
        // 新しいアイコンを保持
        _currentIcon = newIcon;
        
        // ウィンドウに適用
        ApplyIconToWindow(newIcon);
    }
}
```

### 色の扱い

#### System.Drawing.Color

```csharp
// 名前付き色
Color blue = Color.Blue;
Color red = Color.Red;

// RGB指定
Color custom = Color.FromArgb(255, 100, 150, 200);
//                            A    R    G    B

// ARGB値から
int argb = 0xFF6496C8;
Color fromArgb = Color.FromArgb(argb);
```

**ARGB形式:**
- A: Alpha（透明度） 0-255
- R: Red（赤） 0-255
- G: Green（緑） 0-255
- B: Blue（青） 0-255

#### System.Windows.Media.Color への変換

```csharp
// System.Drawing.Color
System.Drawing.Color drawingColor = System.Drawing.Color.Blue;

// System.Windows.Media.Color に変換
System.Windows.Media.Color mediaColor = System.Windows.Media.Color.FromArgb(
    drawingColor.A,
    drawingColor.R,
    drawingColor.G,
    drawingColor.B);

// SolidColorBrush に変換（WPFで使用）
var brush = new SolidColorBrush(mediaColor);
```

### アイコンサイズの考慮

```csharp
// Windows標準のアイコンサイズ
const int ICON_SIZE_16 = 16;   // 小アイコン
const int ICON_SIZE_32 = 32;   // 標準アイコン
const int ICON_SIZE_48 = 48;   // 大アイコン
const int ICON_SIZE_256 = 256; // 特大アイコン

// このアプリでは32x32を使用
const int iconSize = 32;
```

**タスクバーでの表示:**
- Windows 10/11: 通常32x32
- 高DPI環境: 自動スケーリング

### パフォーマンスの最適化

#### 1. アイコンのキャッシュ

```csharp
// ❌ 悪い例: 毎回生成
public void UpdateDisplay()
{
    Icon icon = GenerateIcon(1, Color.Blue);  // 重い処理
    ApplyIcon(icon);
}

// ✅ 良い例: 変更時のみ生成
private int _lastDesktopIndex = -1;
private Color _lastColor = Color.Empty;

public void UpdateDisplay(int index, Color color)
{
    if (index != _lastDesktopIndex || color != _lastColor)
    {
        Icon icon = GenerateIcon(index, color);
        ApplyIcon(icon);
        
        _lastDesktopIndex = index;
        _lastColor = color;
    }
}
```

#### 2. 非同期生成

```csharp
public async Task UpdateTaskbarIconAsync(int index, Color color)
{
    // バックグラウンドスレッドで生成
    Icon icon = await Task.Run(() => GenerateIcon(index, color));
    
    // UIスレッドで適用
    await Application.Current.Dispatcher.InvokeAsync(() =>
    {
        ApplyIconToWindow(icon);
    });
}
```

### トラブルシューティング

#### 問題1: アイコンが表示されない

**原因:**
- Iconオブジェクトが早期に解放された
- WPFへの変換に失敗

**解決策:**
```csharp
// Iconオブジェクトを保持
private Icon _currentIcon;

public void UpdateIcon(Icon newIcon)
{
    _currentIcon?.Dispose();
    _currentIcon = newIcon;  // 参照を保持
}
```

#### 問題2: メモリリーク

**原因:**
- GDI+リソースが解放されていない

**解決策:**
```csharp
// usingステートメントを使用
using (Bitmap bitmap = new Bitmap(32, 32))
{
    // 処理
}  // 自動的にDispose()
```

#### 問題3: 画質が悪い

**原因:**
- アンチエイリアシングが無効

**解決策:**
```csharp
graphics.SmoothingMode = SmoothingMode.AntiAlias;
graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
```

---

## まとめ

このアプリケーションは以下の技術を組み合わせて実装されています：

1. **WPF**: モダンなWindowsデスクトップUI
2. **レジストリ監視**: 仮想デスクトップの状態取得
3. **イベント駆動**: 疎結合なコンポーネント設計
4. **非同期処理**: UIをブロックしない監視ループ
5. **GDI+描画**: 動的なアイコン生成
6. **リソース管理**: メモリリークを防ぐ適切な解放

これらの技術を理解することで、C#とWPFを使った実用的なWindowsアプリケーション開発の基礎が身につきます。

---

## 参考リソース

### 公式ドキュメント

- [WPF ドキュメント](https://docs.microsoft.com/ja-jp/dotnet/desktop/wpf/)
- [System.Drawing 名前空間](https://docs.microsoft.com/ja-jp/dotnet/api/system.drawing)
- [Windows レジストリ](https://docs.microsoft.com/ja-jp/windows/win32/sysinfo/registry)

### 学習リソース

- [C# プログラミング ガイド](https://docs.microsoft.com/ja-jp/dotnet/csharp/programming-guide/)
- [非同期プログラミング (async/await)](https://docs.microsoft.com/ja-jp/dotnet/csharp/programming-guide/concepts/async/)
- [イベント (C# プログラミング ガイド)](https://docs.microsoft.com/ja-jp/dotnet/csharp/programming-guide/events/)

---

**作成日:** 2025年1月  
**対象:** C#初心者  
**アプリケーション:** Virtual Desktop Indicator v1.0.0
