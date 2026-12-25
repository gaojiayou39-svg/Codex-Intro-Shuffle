# Codex Intro Shuffle

[![GitHub Releases 累计下载量](https://img.shields.io/github/downloads/gaojiayou39-svg/Codex-Intro-Shuffle/total?style=for-the-badge&color=8A2BE2)](https://github.com/gaojiayou39-svg/Codex-Intro-Shuffle/releases)

在 Windows 上打开 Codex 时，先看一段 14 秒的《鸣潮》启动动画。爱弥斯、心月狐、达妮娅和安娜每次出场一位。默认洗牌播放，也可以自定顺序或固定播放最喜欢的一部。点画面右上角的 **跳过** 或按 **Esc**，随时进入客户端。

**[下载 Windows 完整包](https://github.com/gaojiayou39-svg/Codex-Intro-Shuffle/archive/refs/heads/main.zip)** · [查看校验值](portable/SHA256SUMS.txt) · [更换动画](#更换动画) · [从源码构建](#从源码构建)

| 星瞳回眸 · 爱弥斯 | 心月狐 · 心 | 残星会/星炬学院 · 达妮娅 | 新联邦 · 安娜 |
| :---: | :---: | :---: | :---: |
| [![爱弥斯回眸，右上方是星炬学院徽记](assets/startup.jpg)](portable/media/startup.mp4) | [![心月狐与红梅，右上方是梦州徽记](assets/xinyuehu.jpg)](portable/media/xinyuehu.mp4) | [![达妮娅眨眼微笑，右上方是残星会与星炬学院的徽记](assets/dania.jpg)](portable/media/dania.mp4) | [![安娜与新联邦徽记](assets/anna.jpg)](portable/media/anna.mp4) |

四部动画均从线稿逐渐上色，接入带声音的 1080p 60 帧影片。达妮娅篇采用慢放眨眼、片尾定格两秒的版本。片中保留了创作时的 ChatGPT 题字，启动器打开的是 **Codex 桌面客户端**。

**升级到 1.2.0**　退出启动器，解压新版，将 portable 下的 CodexIntroShuffle.exe 和 media/anna.mp4 复制到旧版的对应位置。保留原有的 launcher.json 和快捷方式。如果你手动指定了 Playlist，请把 "media/anna.mp4" 加入列表。

## 播放设置

动画播放时点右上角的 **播放设置** 或按 **F2**。也可以按住 **Shift** 双击启动器快捷方式，只打开设置窗口。点击 **保存** 后，下次启动生效。

- **洗牌播放**　每轮各播一次，换轮时避开上一部。
- **自定顺序**　选中动画，点 **上移** 或 **下移**。调整后从第一部开始，每次启动前进一部，播完末部回到第一部。
- **单部循环**　选中一部，每次启动只播放它一次。

## 第一次使用

1. 确认 Windows 10 或 11（64 位）上已经安装 Codex 桌面客户端，能从开始菜单正常打开。
2. 下载并完整解压上面的 ZIP。把 `portable` 文件夹放到自己有写入权限的固定位置。
3. 双击 `portable\CodexIntroShuffle.exe`。需要桌面入口时，右键程序，选 **发送到 → 桌面快捷方式**。Windows 11 可以先点 **显示更多选项**。

只需保留一个快捷方式。程序依靠同目录的 `launcher.json` 和 `media`，请一起移动。它不会替换开始菜单入口、注册开机项或修改 Codex 安装目录。发布的 EXE 未做代码签名。可对照 [SHA-256 清单](portable/SHA256SUMS.txt) 检查文件，或自行编译。

## 更换动画

直接向 `portable\media\` 添加 MP4 即可。建议使用 16∶9 的 H.264 视频和 AAC 音轨。程序只读取这一层目录，下一次启动会重新检查片单。

- **洗牌模式下有两部及以上**　每轮打乱顺序，各播放一次。新一轮首部会避开上一轮末部，主动跳过也计入本轮。
- **只有一部**　每次播放同一部。打不开的文件会被略过，没有可播放的影片时直接交给客户端。
- **重置洗牌进度**　退出启动器后，可删除 `portable\state\shuffle.json`。播放偏好、进度和诊断日志只保存在本机的 `state` 和 `logs` 目录。

## 常用设置

用文本编辑器打开 `portable\launcher.json`，保存后下次启动生效。

| 选项 | 默认值 | 用法 |
| --- | --- | --- |
| `Volume` | `1` | 取值 0 至 1，设为 0 可静音。 |
| `Playlist` | `[]` | 自动发现影片。也可显式指定文件，例如 `["media/startup.mp4"]`。 |
| `ReferenceSeconds` | `14` | 按实际片长等比例调整停留与淡入时间。填 0 则使用固定时间。 |
| `HoldAt` | `11.3` | 客户端窗口尚未就绪时，在这一帧等候。 |
| `TransitionStart` 与 `TransitionEnd` | `13.06` 至 `13.86` | 客户端就绪后，从动画淡入真实窗口。 |
| `UsePrism` | `false` | 仅在本机已有兼容的 Prism 会话组件时开启。 |

### 可选的 Prism 联动

默认直接打开 Codex。若已自行安装适配的 Prism，会话目录为 `%LOCALAPPDATA%\Programs\CodexPrism\`，且有 `runtime\node.exe` 和支持 `launch`、`existing` 的 `session.mjs`，可以把 `UsePrism` 设为 `true`。请先确认本地组件来源可信。启动器不下载这些组件，也不包含 Prism 本体。缺少组件时会尝试直接启动 Codex。

## 从源码构建

在装有 .NET Framework 4.x 编译器和 WPF 组件的 Windows 64 位系统上，进入项目根目录，用 PowerShell 运行以下命令。

```powershell
.\Build.ps1 -Test
```

输出在 `dist\`，包含独立的 Windows ZIP 和对应的 SHA-256 文件。构建时只打包四部指定影片，忽略个人添加的影片、播放记录和日志。ZIP 内的可执行文件和 `media` 在同一层。

- `-MediaTest` 同时运行静音、离屏的 WPF 测试，覆盖四部影片解码、按键、点击和坏片回退。测试需要带 Windows 媒体组件的交互式桌面。
- `-UpdatePortable` 将新编译的程序和校验清单写回 `portable\`。默认构建不会覆盖该目录下的 EXE。
- 运行 `portable\CodexIntroShuffle.exe --self-test` 只检查配置、文件和转场几何，并在 `portable\qa\self-test.json` 写入结果。不会打开 Codex 或消耗洗牌进度。

## 遇到问题

**视频没有画面**　先用系统播放器打开 `media` 中的文件，确认本机支持 H.264 和 AAC。Windows N 版需要对应的媒体组件。

**停在片尾**　程序通过窗口是否可见、可响应来判断客户端是否就绪。按 Esc 可以直接退出动画。若客户端没有打开，先从开始菜单验证 Codex 安装，再检查 `logs\launcher.log`。分享日志前请移除个人路径。

**每次都像首次启动**　请把整个 `portable` 文件夹放到有写入权限的位置，并确认始终通过同一个快捷方式启动。

## 致谢与许可

基于 Dragon Codex Boot 修改，代码沿用 [MIT 许可证](LICENSE)。动画、音轨、角色、标志和预览图另见 [素材与第三方声明](NOTICE.md)。本项目为独立社区工具。
