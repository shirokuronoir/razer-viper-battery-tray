# Razer Viper V3 Pro Battery Tray

日本語 | [English](README.md)

[![build](https://github.com/shirokuronoir/razer-viper-battery-tray/actions/workflows/build.yml/badge.svg)](https://github.com/shirokuronoir/razer-viper-battery-tray/actions/workflows/build.yml)

Razer Viper V3 Proのバッテリー残量を、大きな色付きドット数字でWindowsのシステムトレイへ表示する軽量常駐アプリです。

![トレイアイコンのプレビュー](assets/tray-icon-preview.png)

## 機能

- システムトレイに、背景を透過した大きな3×5ドット数字で残量を表示
- 緑: 50〜100%
- 黄: 20〜49%
- 赤: 0〜19%
- 青: 充電中
- グレー: バッテリー値がまだ未取得
- Synapseの充電状態とは独立したWindows PnP接続判定
- 10分ごとの自動更新（新しい読み取りが必要なときは、インストール済みSynapseを非表示で起動）
- OS言語の自動判定とメニュー切り替えによる日本語・英語UI
- Windowsログオン時の自動起動
- HIDコマンド送信やデバイスへの書き込みなし

## 必要環境

- Windows 10またはWindows 11
- Razer Synapse 4
- Razer Viper V3 Pro

Synapseがローカルに保存する`products_192_mw*.log`を読み取り専用で参照します。接続中のマウスに対する記録が古く、Synapseが停止している場合は、インストール済みのSynapseを非表示で起動して30秒後に再確認します。マウスがスリープしても最後の有効な残量を保持します。

## ダウンロードとインストール

### セットアップEXE（推奨）

1. [RazerViperBatteryTray-Setup-v1.0.1.exe](https://github.com/shirokuronoir/razer-viper-battery-tray/releases/download/v1.0.1/RazerViperBatteryTray-Setup-v1.0.1.exe)をダウンロードします。
2. セットアップを実行し、画面の案内に従います。

インストーラーは日本語・英語に対応し、管理者権限なしでユーザーごとにインストールします。Windowsログオン時の自動起動は標準で有効です。

### ZIP／PowerShell

1. [GitHub Releases](https://github.com/shirokuronoir/razer-viper-battery-tray/releases/latest)から最新ZIPをダウンロードします。
2. ZIPを展開します。
3. `Install.ps1`をPowerShellで実行するか、次のコマンドを使用します。

```powershell
powershell -ExecutionPolicy Bypass -File .\Install.ps1
```

`%LOCALAPPDATA%\Programs\RazerViperBatteryTray`へインストールし、現在のユーザーのWindowsスタートアップへ登録します。

本リリースはコード署名されていません。ダウンロードしたインストーラー、EXEまたはスクリプトに対してWindows SmartScreenの警告が表示される場合があります。

## 言語切り替え

初回起動時はWindowsのUI言語に従い、日本語Windowsでは日本語、それ以外では英語になります。トレイアイコンを右クリックし、`言語` / `Language`からいつでも変更できます。

## アンインストール

セットアップEXE版は、Windowsの「設定」から「アプリ」→「インストールされているアプリ」を開き、「Razer Viper V3 Pro Battery Tray」をアンインストールします。

ZIP版は同梱スクリプトを実行します。

```powershell
powershell -ExecutionPolicy Bypass -File .\Uninstall.ps1
```

## ビルド

```powershell
pwsh -File .\scripts\build.ps1
```

出力: `dist\RazerViperBatteryTray.exe`

セットアップEXEとZIPをまとめて作成するには、Inno Setup 6をインストールして次を実行します。

```powershell
pwsh -File .\scripts\package.ps1 -Version 1.0.1
```

## 実機テスト

```powershell
pwsh -File .\scripts\test.ps1
```

完全なテストには、ローカルPC上のViper V3 ProとSynapseログが必要です。

## プライバシーと安全性

- ローカルのRazer Synapse製品ログとWindows PnPデバイス情報のみを読み取ります。
- テレメトリを送信しません。
- HIDコマンドの送信やRazer Synapseの変更を行いません。
- 新しい残量を取得するため、必要な場合に限りインストール済みRazer Synapseを非表示で起動します。Windowsの自動起動設定は変更しません。
- 最終取得値とエラーログは`%LOCALAPPDATA%\RazerViperBatteryTray`へ保存します。

## 免責事項

本ソフトは独立したコミュニティプロジェクトであり、Razer Inc.との提携、承認、後援関係はありません。Razerおよび製品名は各権利者の商標です。

## ライセンス

[MIT License](LICENSE)
