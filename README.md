# StreamCatch 拾流

适用于 Windows 10 / 11 x64 的中文 yt-dlp 图形前端。下载 Releases 中的便携 ZIP，完整解压后运行拾流.exe。哔哩哔哩官网登录窗口使用 Microsoft Edge WebView2 Runtime。

粘贴单个链接进行解析，可分别保存视频、音频及人工字幕。支持系统和自定义代理，可按哔哩哔哩线路测速结果选择连接方式。设置和登录状态保存在当前 Windows 用户的本机目录。

启动后每 24 小时检查 yt-dlp 官方稳定版。有更新时使用官方更新器准备候选版本，验证版本并在空闲时替换。其他组件每周检查。

## 构建与发布

GitHub Actions 在 main 分支推送、手动触发及每日定时检查时查询上游稳定版。新版本通过校验、构建与字幕回归测试后发布。工作流需要 contents: write 权限。在 Windows 上可使用 PowerShell 7 执行 scripts/release.ps1 -Engine <官方稳定版标签> 复现构建。

项目调用独立的 [yt-dlp](https://github.com/yt-dlp/yt-dlp) 程序。便携包另含 Deno、Gyan FFmpeg 和微软 WebView2 SDK 运行库。第三方声明及每次构建的版本来源在包内 licenses 目录。
