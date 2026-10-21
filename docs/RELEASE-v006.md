# 雪境智感 v0.6.2 · PICO 独立运行交付

PICO 原生 APK 的滑行、AI 教练、页面操作、声音和新 UI 已经用户真机验收通过。PICO 连接 Wi-Fi 即可使用已配置的在线 AI；日常运行无需电脑、USB 或桥接服务。

## 本版内容

- 按确认稿统一菜单、模式选择、校准、设置、装备、滑行、暂停、结算与外设自检的形状、字体、配色和透明度。
- 分类设置提供 12 类滑行 HUD 信息开关、音乐/环境/动作音效/教练声音控制、播报期间降低音乐和试听。
- 10 个页面独立保存“跟随头显”开关，默认全部关闭；左右射线有透明圆形光点和按压反馈。
- 保留四向实体杆运动、左右摇杆或头显姿态控制、可调撑杖力度、触雪、扬雪、三模式、计分和装备切换。
- 修复 HUD 点击屏蔽撑杖/姿态输入、暂停全屏暗色背景和方形光标。
- 明确语音指令由应用执行后播报实际结果。“返回主菜单”可在滑行中返回并停止运动，不再取消自己的语音任务。

## 验证

|检查|结果|
|---|---|
|UI、音频、设置保存、逐页锚定及双射线|120 / 120|
|三模式、运动、计分、装备与 AI 动作回归|105 / 105|
|语音动作、JSON、配置和 WAV 边界|33 / 33|
|最终语音导航专项|55 / 55|
|实际 Unity 截图对照|106 张|
|PICO v0.6.2 / 602 真机验收|用户确认全部正常并授权交付、上传 Git 与发布 Release|

验收原始确认见 `handoff/integration/v006/pico-user-acceptance-v062.json`；属性核对、截图、逐像素差异及自动检查均保留在同目录。不同渲染器的抗锯齿仍可能产生边缘像素差异。

## 发行附件

[GitHub Release v0.6.2](https://github.com/ScyPolit/SnowSense/releases/tag/v0.6.2) 提供：

|附件|用途|
|---|---|
|SnowSense-0.6.2-PICO4.apk|ARM64 PICO 原生应用|
|SnowSense-0.6.2-Windows.zip|Windows PCVR 完整运行目录|
|SnowSense-0.6.2-source.zip|与发布标签对应的完整 Git 提交源码，包含 Unity、设计源稿、工具、文档与验收记录|
|SnowSense-0.6.2-Design-UI-audio.zip|确认稿、UI/音频预览、实际截图与可交互对照页|
|SnowSense-0.6.2-verification.zip|测试、真机验收及可独立打开的原稿对照资料|
|SHA256-0.6.2.json|五个分发包的大小、SHA-256 与源码提交号|

源码 ZIP 解压后以 `SnowSense` 文件夹为 Unity 工程；设计源稿为 `handoff/design/ui-audio-preview-01/index.html`，实际运行对照为 `handoff/integration/v006/approved-ui/index.html`。

Windows ZIP 必须完整解压后运行 `Windows/SnowSense.exe`。APK 覆盖安装保留应用私有配置；新设备需要按 [DELIVERY.md](../DELIVERY.md) 一次性导入自己的服务凭据。共享 APK、源码和附件均不包含个人密钥；仓库保持私有。

构建使用 Unity 6000.0.30f1。已生成的 UI 资源随源码提供，Unity 构建不要求再导出设计。设计再导出脚本依赖本机 Node.js、Playwright、Edge 和 Sharp；工具安装目录和缓存不随发行包分发。

当前为经过验收的 Development 构建，资源许可与 PICO SDK 许可证随源码保留，未另行授予统一开源许可。
