# NWatcher

<img src="src/NWatcher.App/Assets/nwatcher-icon.png" alt="NWatcher icon" width="96" />

NWatcherは、指定したホストへのICMP Pingを定期実行するWindows常駐型の疎通監視アプリです。連続失敗が設定した閾値に達すると、ステータス画面とWindows通知で異常を知らせます。疎通が戻った場合も復旧通知を表示します。

## 動作環境

- Windows 10 19041以降
- .NET 10 Desktop Runtime（自己完結形式で発行する場合は不要）
- ICMP Echoが許可されたネットワーク

## ビルドとテスト

```powershell
dotnet restore NWatcher.slnx
dotnet build NWatcher.slnx --configuration Release --no-restore
dotnet test NWatcher.slnx --configuration Release --no-build --no-restore
```

アプリは次のコマンドで起動できます。

```powershell
dotnet run --project src/NWatcher.App/NWatcher.App.csproj
```

## 設定

初回起動時に、同梱された`nwatcher.settings.json`を次の場所へコピーします。

```text
%LocalAppData%\NWatcher\nwatcher.settings.json
```

設定変更後はNWatcherを再起動してください。ログは同じディレクトリの`nwatcher.log`へ出力します。

```json
{
  "defaults": {
    "pingIntervalSeconds": 30,
    "timeoutMilliseconds": 1000,
    "failureThreshold": 3,
    "autoAddDefaultGateway": true,
    "notifications": {
      "toast": true,
      "alertWindow": false,
      "recoveryToast": true
    },
    "defaultGatewayNotifications": {
      "toast": true,
      "alertWindow": true,
      "recoveryToast": true
    }
  },
  "hosts": [
    {
      "id": "dns-google",
      "displayName": "Google DNS",
      "address": "8.8.8.8",
      "pingIntervalSeconds": 10,
      "timeoutMilliseconds": null,
      "failureThreshold": 2,
      "enabled": true,
      "notifications": {
        "toast": true,
        "alertWindow": false,
        "recoveryToast": true
      }
    }
  ]
}
```

各ホストの`pingIntervalSeconds`、`timeoutMilliseconds`、`failureThreshold`が`null`または省略された場合は、`defaults`の値を使用します。すべての時間・回数は1以上である必要があります。`id`は大文字小文字を区別せず一意でなければなりません。

`autoAddDefaultGateway`が`true`の場合、Windowsが選択した現在のIPv4デフォルトルートを起動時に監視対象へ追加します。検出結果は設定ファイルへ保存しないため、ネットワーク変更後は再起動することで新しい経路へ追従します。同じアドレスが`hosts`にある場合は重複追加しません。

### 通知設定

`notifications`では通常ホストの既定値を、`defaultGatewayNotifications`では自動追加Gatewayの通知を設定します。各ホストの`notifications`は指定した項目だけを上書きし、省略した項目は`defaults.notifications`を継承します。

- `toast`: 障害発生時にWindowsトースト通知を表示
- `alertWindow`: 確認するまで閉じない永続アラート画面へ追加
- `recoveryToast`: 障害状態から復旧した時にトースト通知を表示

永続アラート画面は複数ホストの障害を一覧表示します。確認前に復旧した項目も「復旧済み」として残り、「確認して閉じる」またはウィンドウの閉じるボタンで確認済みになります。

## 状態判定

- `Unknown`: 起動後、まだ一度も疎通成功しておらず、失敗回数が閾値未満
- `Healthy`: 直近まで疎通できている状態。閾値未満の一時失敗を含む
- `Unhealthy`: 連続失敗回数が`failureThreshold`以上

障害判定時と、その後最初に疎通が成功した時に通知します。

## プロジェクト構成

- `src/NWatcher.Core`: 設定解決、Ping、状態遷移、デフォルトルート検出
- `src/NWatcher.App`: WPF画面、タスクトレイ、通知、設定ファイル管理
- `tests/NWatcher.Core.Tests`: Coreの単体テスト
- `tests/NWatcher.App.Tests`: 設定ファイル管理の単体テスト
