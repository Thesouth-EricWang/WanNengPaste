# 万能粘贴 (WanNengPaste)
> 全程使用DeepSeek-v4 pro进行开发和debug，感谢d老师的贡献🙏
> 
> 按下快捷键，将剪贴板内容以模拟键盘输入的方式逐字输出到任意输入框。
>
> 绿色软件，不产生多余文件（但是配置不会保存）

## 功能

- **全局快捷键触发**：在任何应用中按 `Ctrl+Shift+V` 开始逐字输出，按 `Ctrl+Shift+X` 停止
- **实时剪贴板同步**：复制即显示，可手动编辑后再输出
- **速度可调**：10-100ms 逐字间隔，滑块 + 数字输入框双向同步
- **全字符支持**：中文、英文、数字、Tab、生僻字（麸炒枳殼、齉龘靐 等）
- **换行不误发**：`Shift+Enter` 模拟，微信等应用中不会触发发送
- **输入法兼容**：打字期间自动解绑输入法，结束后恢复原状，中文输出不产生乱码
- **粘贴历史**：最近 5 条，双击回填
- **快捷键可自定义**：支持修改启动/停止组合键

## 快速开始

### 运行（需要 .NET 8 Runtime）

下载 `publish/WanNengPaste.exe`，双击运行。

### 编译

```bash
dotnet build
```

### 发布

```bash
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## 使用说明

| 快捷键 | 默认值 | 作用 |
|---|---|---|
| 启动 | `Ctrl+Shift+V` | 开始输出 |
| 停止 | `Ctrl+Shift+X` | 中断输出 |

窗口关闭即退出，无托盘，不产生任何配置文件（纯内存运行）。

## 项目结构

```
WanNengPaste/
├── Program.cs                    # 入口 + 单实例检测
├── MainForm.cs                   # 主窗口 UI + 热键响应
├── Native/
│   └── Win32.cs                  # P/Invoke（RegisterHotKey / SendInput / ImmAssociateContext）
├── Services/
│   ├── ClipboardService.cs       # 剪贴板轮询监控
│   ├── ConfigService.cs          # 内存配置管理
│   ├── GlobalHotkeyService.cs    # 全局热键注册/解析
│   ├── HistoryService.cs         # 粘贴历史管理
│   └── KeyboardSimulator.cs     # 模拟键盘输入核心
└── Models/
    ├── AppConfig.cs              # 配置模型
    └── HistoryEntry.cs           # 历史条目模型
```

## 技术要点

| 模块 | 实现 |
|---|---|
| 字符输出 | `SendInput` + `KEYEVENTF_UNICODE` 双事件 |
| 换行 | `Shift+Enter` 四事件序列 |
| 输入法兼容 | `ImmAssociateContext(hwnd, NULL)` 打字前解绑，结束后恢复 |
| 全局热键 | `RegisterHotKey` / `UnregisterHotKey` P/Invoke |
| 结构体对齐 | `INPUT` 显式 `Size=40` 匹配 x64 原生布局 |
| 剪贴板 | `Windows.Forms.Timer` UI 线程轮询 |

## 系统要求

- Windows 10 x64 或更高
- [.NET 8.0 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)（或已安装 .NET 10 运行时）

## 许可

MIT License
