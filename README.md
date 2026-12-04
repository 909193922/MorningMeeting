# MorningMeetingV2 — 产线早会（三端）

全新 v2：**WebAPI + WPF 管理端 + MAUI Leader（Pad）+ MAUI Display（大屏）**。

## 前置条件

- .NET 10 SDK
- SQL Server
- 手动执行 DDL：[`database/MorningMeetingV2.create.sql`](database/MorningMeetingV2.create.sql)（库名 **MorningMeetingV2**）

## 配置

1. 复制 `v2/src/MorningMeetingV2.Api/appsettings.Local.json.example` 为 `appsettings.Local.json`（可选，已 gitignore）。
2. 设置 `ConnectionStrings:Default` 指向 **MorningMeetingV2**。
3. WPF：`v2/src/MorningMeetingV2.Desktop/appsettings.json` 中 `ApiBaseUrl`（默认 `http://localhost:5024`）。

## 运行 API

```powershell
cd v2/src/MorningMeetingV2.Api
dotnet run
```

Swagger：`http://localhost:5024/swagger`

## 运行 WPF

```powershell
cd v2/src/MorningMeetingV2.Desktop
dotnet run
```

## 种子账号（Database:SeedOnStartup=true 且库表已建）

| 用途 | 登录方式 | 账号 | 密码 |
|------|----------|------|------|
| WPF 管理 | Admin | admin | admin123 |
| Pad 线长 | Person | leader01 | leader123 |
| 大屏 | LineGroup | display01 | display123 |

## 解决方案

根目录 [`MorningMeetingV2.sln`](MorningMeetingV2.sln)，代码在 [`v2/src/`](v2/src/)。

## Mobile（仅 Android）

Leader / Display / Shared 目标框架均为 **net10.0-android**（无 iOS / Windows）。

### 1. 生成 Release 签名（首次或 `-Force` 重建）

```powershell
powershell -ExecutionPolicy Bypass -File D:\2026\MorningMeeting\v2\android\generate-signing.ps1
```

会在 `v2/android/` 生成 keystore 与 `Android.Signing.*.props`（已 gitignore，勿提交）。

### 2. 发布 APK

```powershell
dotnet publish v2/src/MorningMeetingV2.Mobile.Leader/MorningMeetingV2.Mobile.Leader.csproj -c Release -f net10.0-android -r android-arm64
dotnet publish v2/src/MorningMeetingV2.Mobile.Display/MorningMeetingV2.Mobile.Display.csproj -c Release -f net10.0-android -r android-arm64
```

产物：`bin/Release/net10.0-android/android-arm64/publish/*-Signed.apk`（包名 `com.hlmando.morningmeeting.leader` / `.display`）。

需安装 MAUI Android 工作负载：`dotnet workload install maui-android`。

### Visual Studio 发布

- 仅 **Leader / Display** 可发布；**Mobile.Shared** 为类库，右键「发布」始终灰色。
- 将 **MorningMeetingV2.Mobile.Leader** 设为启动项目，安装「使用 .NET 的移动开发」与 Android SDK（VS 2026 需与 .NET 10 / MAUI 工作负载一致）。
- 工具栏：**Release** + 目标框架 **net10.0-android** + arm64 设备或模拟器。
- **配置管理器** → Leader 勾选 **部署**（解决方案已带 Deploy 项）。
- 右键 Leader → **发布**（或 **生成 → 发布 MorningMeetingV2.Mobile.Leader**），选用 [`FolderProfile.pubxml`](v2/src/MorningMeetingV2.Mobile.Leader/Properties/PublishProfiles/FolderProfile.pubxml)（Release + `android-arm64`，与 CLI 等价）。

安装 APK 前请 **卸载** 旧包；首屏应为「产线早会 · 班长端」登录页（版本 **1.0.1**）。若仍为 Hello World，说明未装到新包。

Pad 默认 API（模拟器）：`http://10.0.2.2:5024`；真机可在应用内通过 `Preferences` 键 `api_base_url` 覆盖（Leader 已实现）。

## 说明

- 表结构 **仅** 通过全量 SQL 维护，不提供 ALTER 脚本。
- 旧 `src/`、`web/` 已移除；若本地残留 `web/node_modules`，可手动删除。
