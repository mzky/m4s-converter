# M4S Converter Windows GUI

本项目基于原作者 [mzky/m4s-converter](https://github.com/mzky/m4s-converter) 开发，只是为了方便使用增加了图形界面（UI），由 Codex 完成。

## 功能

- 选择 Bilibili 缓存目录，选择一次后自动记住路径。
- 点击“开始转换”后，自动扫描 `.m4s`、分离音视频并调用 MP4Box 合并。
- 实时日志显示转换进度、跳过原因与输出结果。
- 支持电脑端缓存（`.playurl` + `videoInfo.json`）和安卓端缓存（`entry.json` + `80/video.m4s`）。
- MP4Box 直接嵌入 exe，首次运行自动释放到本机工具目录，无需单独下载。

## 构建

要求：

- Windows 10/11
- .NET Framework 4.8
- .NET SDK 8.0 或更高版本（仅构建需要）

```powershell
cd gui
.\build.ps1
```

构建产物在 `gui\dist\M4SConverter.exe`。也可以直接执行：

```powershell
dotnet build .\M4SConverter.csproj -c Release
```

## 使用

1. 双击 `M4SConverter.exe`。
2. 点击“选择文件夹”，选择 Bilibili 缓存目录（可选缓存根目录）。
3. 点击“开始转换”。

输出位置：

```text
<缓存目录>\output\<合集名>-<UP主>\<分P名>.mp4
```

同名 MP4 已存在时会跳过。未下载完成的缓存会跳过，并在日志中提示。

## 存储位置

- 路径记忆：`%APPDATA%\M4SConverter\settings.ini`
- MP4Box：`%LOCALAPPDATA%\M4SConverter\tools\MP4Box.exe`

## 说明

- 本 GUI 只做音视频合并，不下载弹幕、不生成 ASS 字幕。
- 已经合并过的同名视频不会覆盖。
- 原命令行版本的全部参数与功能保持不变，仍可正常使用。
- MP4Box 来自 GPAC，遵循 LGPL-2.1；它由原项目提供并随本项目一起分发，程序通过独立进程调用，不进行静态链接。

第三方声明详见 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)。
