# Virtual Desktop Indicator

Windows 10/11の仮想デスクトップ番号を表示するアプリケーションです。現在使用中のデスクトップ番号をウィンドウとタスクバーアイコンに表示することで、どのデスクトップで作業中かが即座にわかります。デスクトップ名をカスタマイズできます。

## 機能

- 現在の仮想デスクトップ番号をウィンドウに表示
- タスクバーアイコンに番号を表示
- デスクトップ名と背景色のカスタマイズ
- デスクトップ切り替え時の自動更新
- レジストリベースの安定した検出方式

## 技術スタック

- **言語**: C# 7.3
- **フレームワーク**: .NET Framework 4.7.1
- **UIフレームワーク**: WPF (Windows Presentation Foundation)
- **ビルドシステム**: .NET SDK 2.1+
- **依存パッケージ**:
  - Newtonsoft.Json 12.0.3 (設定ファイル管理)
  - System.Drawing.Common 4.7.0 (アイコン生成)

## 必要な環境

- Windows 10 / Windows 11
- .NET Framework 4.7.1 以上
- .NET SDK 2.1 以上（ビルド時のみ）

## ビルド方法

### 1. リポジトリのクローン

```bash
git clone <repository-url>
cd VirtualDesktopIndicator
```

### 2. ビルド

```bash
dotnet build VirtualDesktopIndicator.csproj
```

または、Releaseビルドの場合：

```bash
dotnet build VirtualDesktopIndicator.csproj -c Release
```

### 3. ビルド成果物の場所

- Debug: `bin/Debug/net471/VirtualDesktopIndicator.exe`
- Release: `bin/Release/net471/VirtualDesktopIndicator.exe`

## 実行方法

### 初回起動

1. ビルドした実行ファイルをダブルクリックで起動
   ```
   VirtualDesktopIndicator.exe
   ```

2. 初回起動時に使い方ガイドが表示されます

3. **重要**: アプリケーションを全ての仮想デスクトップに表示するには、以下の手動操作が必要です：
   - タスクバーのアプリケーションアイコンを右クリック
   - 「すべてのデスクトップでこのウィンドウを表示する」を選択

### 設定のカスタマイズ

1. アプリケーションウィンドウを右クリック
2. 「設定」メニューを選択
3. `config.json`ファイルがデフォルトエディタで開きます
4. デスクトップ名や背景色を編集
5. ファイルを保存してアプリケーションを再起動

### 設定ファイルの例

```json
{
  "Desktops": [
    {
      "Index": 1,
      "Name": "メイン",
      "BackgroundColor": "#0000FF"
    },
    {
      "Index": 2,
      "Name": "開発",
      "BackgroundColor": "#00FF00"
    }
  ]
}
```

## 使い方

### 基本操作

- **ウィンドウ表示**: 現在のデスクトップ名が大きく表示されます
- **タスクバーアイコン**: デスクトップ番号が表示されます
- **右クリックメニュー**:
  - 設定: config.jsonを開く
  - バージョン情報: アプリケーション情報を表示
  - 終了: アプリケーションを終了

### デスクトップ切り替え

- Windows標準のショートカット（`Win + Ctrl + ←/→`）でデスクトップを切り替えると、自動的に表示が更新されます

## トラブルシューティング

### デスクトップ番号が更新されない

- アプリケーションを再起動してください
- Windowsのレジストリアクセス権限を確認してください

### アプリケーションが起動しない

- .NET Framework 4.7.1以上がインストールされているか確認してください
- ログファイル（`VirtualDesktopIndicator_YYYYMMDD.log`）を確認してください

### 設定ファイルが見つからない

- 実行ファイルと同じディレクトリに`config.json`が自動生成されます
- 初回起動時に自動的に作成されます

## ログファイル

アプリケーションの動作ログは以下の場所に保存されます：

```
VirtualDesktopIndicator_YYYYMMDD.log
```

エラーが発生した場合は、このログファイルを確認してください。

## ライセンス

このプロジェクトのライセンスについては、LICENSEファイルを参照してください。

## 開発者向け情報

### プロジェクト構造

```
VirtualDesktopIndicator/
├── src/
│   ├── App.xaml                    # WPFアプリケーション定義
│   ├── App.xaml.cs                 # アプリケーションエントリポイント
│   ├── Program.cs                  # Mainメソッド
│   ├── DesktopIndicatorWindow.cs  # メインウィンドウ
│   ├── VirtualDesktopWatcher.cs   # デスクトップ変更監視
│   ├── IconManager.cs             # タスクバーアイコン管理
│   ├── IconGenerator.cs           # アイコン生成
│   ├── ConfigurationManager.cs    # 設定ファイル管理
│   ├── ErrorLogger.cs             # ログ管理
│   ├── Models/                    # データモデル
│   │   ├── AppConfiguration.cs
│   │   └── DesktopConfiguration.cs
│   └── Events/                    # イベント定義
│       └── DesktopChangedEventArgs.cs
├── VirtualDesktopIndicator.csproj # プロジェクトファイル
└── README.md                       # このファイル
```

### デスクトップ検出方式

このアプリケーションは、Windowsレジストリを使用してデスクトップ番号を検出します：

- **レジストリキー**: `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops`
- **CurrentVirtualDesktop**: 現在のデスクトップGUID
- **VirtualDesktopIDs**: 全デスクトップのGUIDリスト

この方式は、Windows 10/11のバージョン間で安定して動作します。

## 更新履歴

### Version 1.0.0
- 初回リリース
- 基本的なデスクトップ番号表示機能
- レジストリベースの検出方式
- 設定ファイルによるカスタマイズ
