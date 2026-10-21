# 雪境智感 · SnowSense

面向普通 PICO 4 与双手柄的 VR 滑雪演示项目。提供 Windows PCVR 和原生 Android APK，包含“雪岭初航”雪道、运动/教学辅助/竞技三种模式、中文世界空间界面、手柄振动，以及 OpenClaw 与百炼驱动的语音教练。

![实际 Unity 设计预览](handoff/design/v003/Screenshots/main_menu.png)

## 获取与运行

- [下载完整交付文件](https://github.com/ScyPolit/SnowSense/releases/tag/v0.3.0)：源码包、Windows 程序、PICO APK、设计套件和验收包。
- [运行、配置与构建说明](DELIVERY.md)。新机器需要安装对应工具链并在本机配置服务凭据。
- [设计套件说明](handoff/design/v003/README.md)；[设计职责与交付对照](handoff/design/v003/DELIVERABLE-CHECKLIST.md)。下载仓库后可在本地打开 `handoff/design/v003/REVIEW.html` 浏览 43 张实际 Unity 截图。

当前交付为已实测的 Development 演示构建。APK 在头显独立渲染；AI 语音需要联网、电脑端 OpenClaw/语音桥接与 USB 8787 转发。语音端到端回归约 8.6–12.3 秒。目标硬件为 PICO 4 和两只手柄，未接入脚部追踪、压力传感器、运动平台或风机。

## 工程结构

| 路径 | 内容 |
| --- | --- |
| `Assets/SnowSense` | 玩法、XR 输入、滑雪运动、旗门/成绩、语音客户端与集成构建工具 |
| `Assets/Presentation` | 正式可编辑界面、模型、材质、贴图、中文字体及许可 |
| `Packages` / `ProjectSettings` | Unity 依赖与设置，包含内嵌 PICO OpenXR SDK |
| `voice-bridge` | FastAPI 中文 ASR、OpenClaw 和 TTS 桥接及现有测试 |
| `design-preview` | 隔离设计源工程与可重复制作工具 |
| `scripts` | 启动、配置、构建、PICO 部署、USB 转发及交付打包脚本 |
| `docs` / `handoff/shared` | 原始需求、共享契约及权威雪道布局 |
| `handoff/design` / `handoff/integration` | 版本交接、实际截图、验收报告与遥测 |

Unity `6000.0.30f1`、URP `17.0.3`、Input System `1.11.2`、XRI `3.0.7`、OpenXR `1.14.3`。完整环境、Android 设置和新机器配置见 DELIVERY.md。

## 操作

射线配合扳机点击菜单；左摇杆转向，扳机刹车，握紧手柄并向后撑杖加速；X 暂停，Y 校准/将菜单移回面前，B 唤醒语音教练并可打断播报。设置页提供左右振动自检。

## 已完成验证

- 服务测试 11 项、正常玩法回归 35 项、离线玩法回归 36 项、单独网络错误检查 2 项通过。
- 用户确认 PICO APK 和 PCVR 显示、射线、双手柄、左右振动、语音与打断、完整滑行及结算重开正常。
- 设计 v003 独立导入编译通过：9 个 Prefab、8 个基础页面，覆盖三模式 HUD、全部教练/麦克风/按钮状态及模型截图，无丢失脚本、字体依赖或相关着色器错误。
- 最终 Android 为 GLES3 MultiPass。40 秒短时菜单观察无相关渲染错误；此项不代表持续帧率、滑行性能或长期舒适度认证。

证据见 `handoff/integration/evidence` 与 `handoff/design/v003/Documentation/import-validation.json`。桌面预览数据均明确标为预览，截图不替代真机验收。

## 分发内容与本地配置

仓库提交项目源码、设计源资源、文档、许可、截图与验收资料。可下载程序、导入包和完整压缩套件通过 Releases 提供，避免把生成的发行包重复写入 Git 历史。

服务密钥、`.env`、OpenClaw 私有配置、Unity 缓存、虚拟环境、运行日志和第三方工具安装目录留在本机。语音配置模板为 `voice-bridge/.env.example`；当前机器的真实凭据不进入仓库或发行附件。

资源归属和第三方许可见 [素材清单](Assets/Presentation/Documentation/ASSET-SOURCES.md)、字体 OFL 及内嵌 SDK 的许可证。项目未额外授予统一开源许可。
