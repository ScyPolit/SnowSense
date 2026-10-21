# 雪境智感 0.3.0 交付与运行

本工程提供 Windows PCVR 与 PICO 4 APK，包含雪岭初航雪道、三种模式、中文世界空间界面、双手柄、振动及 OpenClaw 中文语音教练。APK 在头显独立渲染，AI 通过 USB 连接电脑桥接服务，需联网。

## 当前机器启动

工程位于 `D:\scyDevelop\project`。在 PowerShell 7 中执行：

```powershell
cd D:\scyDevelop\project
# Windows：先在 PICO Connect 中连接头显并进入 SteamVR
.\scripts\Start-Demo.ps1
# PICO APK：安装、启动并保持 USB 语音转发
.\scripts\Deploy-Pico.ps1
```

PICO 应用名“雪境智感”，包名 `com.snowsense.ski`。首次语音使用需允许麦克风。`Keep-UsbBridge.ps1` 会恢复构建、ADB 重启或 USB 重连后丢失的 8787 端口转发；设备断开超过十分钟后退出。

## 操作

| 操作 | 输入 |
| --- | --- |
| 点击菜单 | 手柄射线指向按钮，扣扳机；A 可提交当前指向 |
| 转向 | 左摇杆左右 |
| 刹车 | 左右扳机，按得越深减速越快 |
| 撑杖加速 | 握紧手柄，杖尖触雪后轻轻向后撑；无需移动双脚 |
| 暂停 | 左手 X，或 HUD 的暂停按钮 |
| 重新校准 | 暂停后按 Y；菜单中 Y 将界面移回面前 |
| 语音教练 | 右手 B；播报中再按 B 打断并重新监听 |
| 外设检查 | 设置 → 外设自检，分别测试左右振动 |

教学辅助模式分步骤引导撑杖、转向、刹车与旗门。竞技模式按实际通过旗门计数，漏门每个罚五秒；重复或倒序过门不重复计分。暂停、重新校准或对话暂停后的竞技成绩标为练习，不进入排行榜。排行榜按雪道和模式分别保存在本机。

舒适设置会改变转向时的周边遮罩；坐姿设置会在下一次校准时调整眼高。开始或重开滑行有短暂黑场过渡。头显追踪丢失、应用进入后台时暂停。

## 服务配置

链路：Unity 麦克风 → `127.0.0.1:8787/asr` → OpenClaw `127.0.0.1:18789` → 大语言模型 → 百炼 TTS → Unity 字幕与声音。

- LLM 地址已按用户要求改为 `http://ddns.trdyun.xyz:10003/v1`，模型 `qwen3.8-flash`。
- 语音：中国站百炼，ASR `qwen3-asr-flash`，TTS `qwen3-tts-flash`、Cherry。
- 密钥保存在本机 `.secrets/provider-credentials.json`、`voice-bridge/.env` 和工作目录内的 OpenClaw 配置，不进入客户端和交付压缩包。
- 本机服务只监听回环地址；USB 转发供 APK 使用。桥接服务关闭时滑雪和本地教学仍可用，AI 显示离线/错误，不生成替代答案。

在另一台机器先将依赖安装到工作目录的 `tools`，为 `voice-bridge` 建立 `.venv` 并安装 `requirements.txt`。本地凭据 JSON 包含 `llm_base_url`、`llm_api_key`、`dashscope_api_key` 三项，再运行：

```powershell
.\scripts\Configure-Services.ps1 -CredentialsFile <本机凭据JSON绝对路径>
.\scripts\Start-Demo.ps1 -ServicesOnly
```

配置脚本适配本工程验证过的 OpenClaw 2026.10.5 配置格式。新安装的 OpenClaw、Node、Unity 路径应与 `scripts` 中的工作目录结构一致。服务商模型列表改变时，需要选择实际可用模型并更新配置。

## 工程与构建

Unity `6000.0.30f1`，URP `17.0.3`，Input System `1.11.2`，XRI `3.0.7`，XR Management `4.5.0`，OpenXR `1.14.3`。PICO OpenXR SDK 已内嵌在 `Packages/com.unity.xr.openxr.picoxr`；下载标签为 release_1.4.0，但包自身版本为 1.4.1。

正式场景 `Assets/SnowSense/Scenes/SnowSenseIntegrated.unity`；可编辑视觉资源在 `Assets/Presentation`。`SnowSense.Editor.IntegratedBuild` 可重建集成场景与 XR/渲染配置。构建前关闭 Unity 编辑器：

```powershell
.\scripts\Build-Project.ps1 -Target Windows
.\scripts\Build-Project.ps1 -Target Android
```

Android 使用 ARM64、IL2CPP、OpenGL ES 3、MultiPass、Linear、标准 Activity、minSdk 29；URP 兼容渲染、MSAA 1、renderScale 1，关闭 optimizedFramePacing。Windows 使用 Single Pass Instanced、MSAA 4、renderScale 0.9。两端交付的是本次实测的 Development 演示构建，保留诊断能力。

NDK 23.1.7779620；Gradle 缓存和临时文件放在工作目录内的 ASCII 路径，避免中文用户目录导致原生构建失败。

## 验证与证据

- 服务单元测试：11 项通过。
- Windows 自动滑行验收：35 项通过，三种模式均通过真实 CharacterController、雪道 MeshCollider 和旗门/终点触发器到达结算，各通过 12/12 旗门。另测漏门罚时、重复/倒序、暂停恢复、刹车与撑杖输入。此测试使用模拟输入并加速时间，不代表真实用户成绩或外设体感。
- AI 服务不可达时的本地玩法回归：36 项通过；单独网络错误检查 2 项通过。服务不可用会显示明确错误，仍可完成本地滑行。
- PICO 真机：用户已确认画面、射线点击、左右振动正常；USB 语音转发修复后，用户确认语音教练恢复正常。服务记录证明真机的 ASR、OpenClaw 和 TTS 请求均成功。
- PCVR 真机：用户确认双手柄/射线、左右振动、语音教练与 B 键打断、完整滑行和结算重开均正常。确认记录在 `physical-acceptance.json`。
- 最终 APK：用户回复“最终 APK 正常”，确认菜单显示、手柄点击和教练声音。最终安装配置以构建设置为准，为 OpenGL ES 3 MultiPass。
- Android 渲染日志观察：40 秒内取得 31 个新遥测样本，未发现 GL/Vulkan、运行时异常或着色器错误行。瞬时 FPS 样本中位数 89.6；期间有 ADB 唤醒及低于 1 FPS 的样本。该短时菜单观察不代表持续 90 Hz、滑行性能或 CPU/GPU 帧时间认证。
- 合成语音端到端回归：3 次请求均成功，耗时约 8.6–12.3 秒，尚未达到 2–5 秒响应目标。此项与用户实际头显麦克风验收分别记录。
- 真实截图、自动报告与设备遥测位于 `handoff/integration/evidence`；视觉独立预览位于 `handoff/design/v002/Screenshots`。截图不替代头显体感验收。

未实现脚部/全身追踪、压力传感器、运动平台或风机；不输出未采集的真实重心诊断。当前项目是普通 PICO 4 和双手柄的单人滑雪应用。

## 许可与导出

素材来源、许可证、模型统计在 `Assets/Presentation/Documentation`，字体 OFL 在 `Assets/Presentation/Fonts`。Snow 02 使用 Poly Haven CC0 贴图；其余山体、树木、装备和 UI 由工程生成。保留对应 `.meta`、许可证及改动说明。

运行 `python scripts/package_delivery.py` 可重建项目源码、Windows、APK 和验收包，并生成目录内各包的校验清单。设计套件按 v003 README 构建预览后，通过 `python scripts/package_design.py` 单独导出。目前 `handoff/release` 包含：

| 文件 | 内容 |
| --- | --- |
| `SnowSense-0.3.0-source.zip` | 可编辑 Unity 工程、内嵌 PICO SDK、语音桥接源码和启动/部署/构建脚本 |
| `SnowSense-0.3.0-Windows.zip` | 本次实测 Windows PCVR 程序及运行数据 |
| `SnowSense-0.3.0-PICO4.apk` | 已部署到 PICO 的最终 APK |
| `SnowSense-0.3.0-verification.zip` | 验收报告、截图和设备遥测 |
| `SnowSense-0.3.0-Design-v003.zip` | 设计专用套件：Unity 导入包、独立设计源工程、预览程序、43 张截图和完整设计文档 |
| `SHA256.json` | 各交付文件的字节数与 SHA-256 校验值 |

导出器使用目录白名单，并检查当前本机已知密钥；不包含 Unity 缓存、虚拟环境、私有配置或运行日志。Unity、OpenClaw、Node、Android 工具链及 Python 环境保留在当前工作目录，不复制进压缩包。

在新机器解压源码后，将 Windows 包的 `Windows` 文件夹放入 `SnowSense/Builds/`；把 APK 复制为 `SnowSense/Builds/Android/SnowSense.apk`，即可使用上述脚本。仅运行 Windows 包时，先在已配置的源码工程执行 `Start-Demo.ps1 -ServicesOnly`，再连接 PICO Connect/SteamVR 并运行 `Windows/SnowSense.exe`。当前机器无需重新配置凭据。

## 设计专用交付

`handoff/design/v003/REVIEW.html` 提供按页面、状态及模型分类的真实截图浏览；`README.md` 说明查看、导入和重建。v003 补齐设计交接物并与当前主工程的运行资产保持一致，保留原 GUID。独立导入验证记录在 `Documentation/import-validation.json`，设计职责对照在 `DELIVERABLE-CHECKLIST.md`。现有 APK 和 Windows 产品无需因文档、预览与设计导出更新而重新安装。
