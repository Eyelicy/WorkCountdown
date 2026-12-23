# WorkCountdown · 下班倒计时

一个轻量的 Windows 桌面下班倒计时挂件，使用 C# WinForms 编写，无需安装运行时依赖（基于系统自带的 .NET Framework 4.x）。

实时显示距离下班的时间与今日工作进度，常驻系统托盘，支持午休扣除、自定义倒计时、主题切换、全局快捷键和开机自启。

## 功能特性

- **实时下班倒计时**：显示距上班 / 距下班时间与今日进度百分比，到点后显示「已下班」
- **午休时段**：可开启午休，午休时间不计入今日工作进度；支持 A / B 两套午休时间按月轮换（偶数月 A、奇数月 B）
- **跨天班次**：支持夜班等跨天作息（例如 `20:00 → 06:00`）
- **自定义倒计时**：可添加多个倒计时项（如会员到期、项目截止、发薪日等）
- **薪资已赚**：输入月薪后按「工作日」或「每日」方式计算今日已赚与本月已赚，显示在面板底部；按工作日会扣除法定节假日并计入调休补班（内置 2025-2027 年放假安排）
- **系统托盘**：托盘图标显示剩余小时数（向上取整），已下班显示对勾，悬停提示显示倒计时与进度，左键快速显示 / 隐藏面板
- **外观主题**：深色、浅色、跟随系统三种模式，跟随系统时随 Windows 深浅色自动切换
- **全局快捷键**：默认 `Ctrl + Shift + D` 显示 / 隐藏面板，可在设置中自定义或清除
- **置顶无边框面板**：圆角卡片样式，按住面板可自由拖动并自动记住位置，`Esc` 快速隐藏
- **开机自动启动**：可选开机自启（写入当前用户注册表 `Run` 项）
- **单实例运行**：重复启动不会产生多个托盘图标

## 运行环境

- Windows（Windows 10 / 11 推荐）
- .NET Framework 4.x（Windows 自带，无需额外安装）
- 编译需要系统自带的 `csc.exe`（位于 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\`）

## 快速开始

### 下载

前往 [Releases](https://github.com/Eyelicy/WorkCountdown/releases/latest) 下载最新版本：

- `WorkCountdown-windows.zip`：解压后运行 `WorkCountdown.exe`
- `WorkCountdown.exe`：可直接运行的独立程序

每次向 `main` 分支推送代码时，GitHub Actions 会自动编译并发布一个新的版本；推送 `v*` 标签（例如 `v1.2.0`）则会使用该标签发布指定版本。

### 编译

在项目目录中打开 PowerShell，执行：

```powershell
.\build.ps1
```

如果遇到 PowerShell 执行策略限制，可改用：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

脚本会重新生成 `app.ico`，并将全部 `src\*.cs` 编译为 `下班倒计时.exe`，输出到**项目根目录的上一级目录**。运行该 exe 即可启动程序。

本地编译默认版本号为 `1.0.0`，也可以指定版本（自动更新会用它和线上版本比较）：

```powershell
.\build.ps1 -Version 1.2.0
```

### 使用

1. 运行 `下班倒计时.exe`，主面板默认显示在屏幕右下角，同时出现系统托盘图标。
2. **左键单击托盘图标**或按全局快捷键（默认 `Ctrl + Shift + D`）显示 / 隐藏面板。
3. **右键单击托盘图标**可打开菜单：查看倒计时、显示 / 隐藏面板、打开设置、切换开机自启、打开配置目录、退出。
4. **右键单击面板**可打开设置、隐藏面板或退出；按 `Esc` 也可隐藏面板。

### 自动更新

- 程序启动约 5 秒后会自动检查 GitHub 最新版本，发现新版本时通过托盘气泡提示
- 检查更新时同时查询 GitHub API 与 Release 资源并禁用本地缓存，避免新版本刚发布时误报「已是最新版本」
- 设置界面底部提供「更新检测」：显示当前版本与检查状态，点击「检查更新」即可检查
- 右键单击托盘图标选择「检查更新」也可手动检查；有新版本时会询问是否下载并安装
- 更新包下载到临时目录并校验 SHA-256，校验通过后自动替换当前 exe 并重启
- 更新过程保留 `%APPDATA%\WorkCountdown\config.ini` 中的全部配置
- 自动更新要求当前 exe 所在目录可写；如果放到 `Program Files` 等受保护目录，更新可能失败，此时请手动下载
- Release 中的 `version.json` 由 GitHub Actions 自动生成，包含版本号、下载地址和 SHA-256

## 使用说明

### 设置

在托盘菜单或面板右键菜单中选择「设置上下班时间 / 自定义倒计时...」，可以配置：

- 上班 / 下班时间（24 小时制，支持跨天）
- 是否启用午休及午休起止时间
- 外观主题：跟随系统 / 深色 / 浅色
- 自定义倒计时条目：名称 + 目标时间（格式 `yyyy-MM-dd HH:mm`）
- 开机自动启动
- 显示 / 隐藏快捷键：点击输入框后直接按下组合键即可录入，按 `Delete` 清除，按 `Esc` 取消

### 快捷键

| 操作 | 快捷键 |
| --- | --- |
| 显示 / 隐藏面板 | `Ctrl + Shift + D`（默认，可自定义） |
| 隐藏面板 | 面板获得焦点时按 `Esc` |
| 清除快捷键设置 | 在设置界面的快捷键输入框中按 `Delete` |

### 配置文件

配置保存在：

```text
%APPDATA%\WorkCountdown\config.ini
```

也可以直接编辑该文件（保存后重启程序生效），格式示例：

```ini
[settings]
# 上下班时间，24 小时制，支持跨天
start=09:30
end=20:00

# 午休时间：启用后不计入今日进度
lunch=true
lunch_start=12:00
lunch_end=13:00
# 按月轮换：true 时偶数月使用 A 方案，奇数月使用 B 方案
lunch_rotate=true
lunch_start_b=11:40
lunch_end_b=13:00

# 开机自动启动
autostart=true

# 外观主题：system 跟随系统 / dark 深色 / light 浅色
theme=dark

# 显示 / 隐藏面板的全局快捷键，留空表示禁用
hotkey=Ctrl+Shift+D

# 薪资：是否显示已赚金额、月薪、计算方式（workdays 按工作日 / daily 按每日）
salary_enabled=true
salary_monthly=10000
salary_mode=workdays

[accounts]
# 自定义倒计时：名称=目标时间（yyyy-MM-dd HH:mm）
1号Pro=2026-12-31 20:00
```

## 项目结构

```text
WorkCountdown/
├── src/
│   ├── Program.cs         程序入口，单实例互斥
│   ├── AppVersion.cs      读取编译时注入的版本号
│   ├── UpdateService.cs   检查更新、下载校验与自替换重启
│   ├── TrayApp.cs         托盘图标、全局定时刷新与托盘菜单
│   ├── PanelForm.cs       无边框置顶倒计时面板
│   ├── SettingsForm.cs    设置界面
│   ├── Config.cs          配置模型与 INI 读写
│   ├── WorkClock.cs       上下班 / 午休 / 跨天班次时间计算
│   ├── HolidayCalendar.cs 中国法定节假日与调休补班日历（2025-2027）
│   ├── SalaryCalculator.cs 薪资已赚计算（按工作日 / 按每日）
│   ├── Hotkey.cs          全局快捷键解析与消息窗口
│   ├── Theme.cs           深浅色主题调色板
│   ├── UiKit.cs           自绘控件库（卡片、开关、按钮等）
│   ├── MenuUi.cs          托盘菜单自绘渲染
│   ├── Native.cs          Win32 API 封装（拖动窗口、快捷键等）
│   └── Startup.cs         开机自启注册表操作
├── app.ico                应用图标（由 build.ps1 生成）
├── build.ps1              PowerShell 编译脚本
├── .github/workflows/release.yml  GitHub Actions 自动构建与发布
└── README.md
```
