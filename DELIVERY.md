# 雪境智感 0.6.2 · PICO 独立运行交付

PICO 原生 APK 通过头显 Wi-Fi 直接使用在线语音识别、语言模型和语音合成。应用内完成录音、问答编排、有限界面动作、音频解码、播放与打断，不需要运行电脑桥接或 USB 端口转发。本版不是断网大模型推理方案。

## 安装与一次性配置

工程：`D:/scyDevelop/project`，PowerShell 7：

```powershell
cd D:\scyDevelop\project
.\scripts\Build-Project.ps1 -Target Android
.\scripts\Deploy-Pico.ps1 -Serial PA8210MGGA102582G
```

应用名“雪境智感”，包名 `com.snowsense.ski`，versionName `0.6.2` / versionCode `602`。部署脚本默认独立模式，不启动旧服务，关闭旧 USB 转发看门狗并移除 8787 映射。安装和一次性配置完成后，直接在 PICO 应用列表打开应用，USB 可以拔掉。AI 需要 Wi-Fi 和有效在线服务；麦克风首次使用需授权。

当前设备沿用用户提供的凭据。个人密钥不编入共享 APK。新设备需提供 `.secrets/provider-credentials.json`，包含 `llm_base_url`、`llm_api_key`、`dashscope_api_key`；默认部署脚本自动私有导入，也可单独运行：

```powershell
.\voice-bridge\.venv\Scripts\python.exe scripts/configure_standalone_ai.py --serial PA8210MGGA102582G
```

Android 配置进入应用内部私有目录，由 Android Keystore AES-GCM 加密后删除明文导入文件。覆盖安装保留配置；卸载后需要重新导入。这个步骤是安装配置，不是运行时电脑依赖。实际密钥不进入源码、日志或发行包。

Windows PCVR 也支持直连：

```powershell
.\voice-bridge\.venv\Scripts\python.exe scripts/configure_standalone_ai.py --windows
.\scripts\Start-Demo.ps1
```

Windows 配置保存在用户配置目录；启动脚本发现配置后不启动旧桥接。历史 Python/OpenClaw 工程保留用于旧版兼容和诊断。详见 [独立 AI 配置与实现](docs/STANDALONE-AI-v005.md)。

## 操作

1. 每次启动平视前方，右手 A 记录方向；双杆竖直、真实杆尖触地，再按 A 测量左右杆长和安装方向；最后按 A 完成。无有效地面、追踪缺失或高度不合理时不能开始。
2. 触地后向后撑杖前移、向前推杖后移、向左撑杖右移、向右撑杖左移，可组合斜向移动；先抬杖再回杆。静止植杖有阻力，左右差异产生转向；扳机紧急刹车。
3. 身体来源为“摇杆 / 头显姿态 / 无”。两只摇杆均控制模拟前后与左右倾角；头显模式使用头显姿态代理倾角；“无”保留双杆运动。撑杖力度可调0.50×～2.00×，默认1.00×，立即生效、自动保存，可一键恢复。倒滑上限3m/s、侧滑上限3.5m/s。
4. B 边滑边唤醒/打断教练，不自动暂停；X 暂停。可说“帮我开一场竞技模式”“打开滑雪装备”，本地校验后实际执行；未校准的开始请求进入校准。显式打开页面会停止滑行。
5. 三套装备可切换，保留实体杆长校准；设置→外设自检可测左右振动。

漏门每个罚5秒，重复/倒序过门不重复计分；暂停或重校准使竞技记录标为练习。追踪丢失和应用进入后台仍暂停。未接入真实脚位、腿部、压力或全身重心数据。

## 在线服务与代码

LLM 为用户指定的 `http://ddns.trdyun.xyz:10003/v1` / `qwen3.8-flash`。中国站百炼为 `https://dashscope.aliyuncs.com/api/v1`，ASR `qwen3-asr-flash`，TTS `qwen3-tts-flash / Cherry`。

`CoachClient.Direct` 在应用内编排请求；`CoachActionPolicy` 校验六类应用动作，并依据本地模式、校准和资源验证后执行。明确操作请求才可执行，询问、否定和未知动作不执行。模型输出不作为任意系统指令。

`WavAudio` 本机解码云端 WAV，包括流式 RIFF 长度修正。取消终止当前网络请求与音频。断网时明确显示错误，本地滑雪继续可用。

## 构建环境

Unity6000.0.30f1 / URP17.0.3 / InputSystem1.11.2 / XRI3.0.7 / XRManagement4.5.0 / OpenXR1.14.3。内嵌 PICO SDK 自报1.4.1（下载标签release_1.4.0）。SDK、NDK、JDK、Gradle缓存和构建临时目录均位于工作目录 `tools`。直连使用 Unity 自带网络、音频、JSON 与 Android 系统加密能力，没有 Python/Node 运行时依赖。

```powershell
.\scripts\Build-Project.ps1 -Target Windows
.\scripts\Build-Project.ps1 -Target Android
```

Android 为 ARM64/IL2CPP、GLES3 MultiPass、Linear、MSAA4、renderScale1、minSdk29、标准Activity；关闭 optimizedFramePacing。PCVR 为 SinglePassInstanced、MSAA4、renderScale1.1。视觉资源沿用v004：PC4K、Android2K/ASTC6×6，三LOD树、平滑雪场与雪具、缆车和有界扬雪效果。

## UI 与声音设置

全部页面沿用确认稿的面板形状、Noto Sans SC 字体、冰蓝颜色和透明度；设置采用分类菜单。滑行的 12 类 HUD 信息可以分别开关。背景音乐、环境风声、交互与滑行动作音效、教练语音有独立开关或音量，播报时可降低音乐。

设置 → 界面跟随分为“菜单页面”和“滑行与辅助”，10 个页面分别保存开关，默认关闭。关闭时菜单保持场景方向，滑行 HUD 随滑雪者移动；开启时固定于头显视野四周。左右射线各有透明圆形光标，点击不阻断撑杖和姿态输入。暂停页不再绘制全屏暗色背景。

明确指令如“返回主菜单”“退出到主页”先由应用执行，再播报真实结果；询问和否定不会执行。B 唤醒仍可边滑边交流。

## 验证状态

- 120 项 UI、音频、逐页锚定、保存与双射线检查通过。
- 105 项玩法、四向撑杖、身体角度、模式、结算、装备与 AI 动作回归通过。
- 33 项语音动作策略、JSON、配置和 WAV 边界检查通过。
- 55 项最终语音导航专项检查通过，覆盖滑行中返回菜单、停止运动和成功播报。
- 106 张实际 Unity 界面截图完成对照，15 组字体样式匹配；不同渲染器仍有抗锯齿边缘像素差异。
- PICO 原生 v0.6.2（602）已安装，用户确认运动、姿态、逐页跟随、声音、语音返回、暂停背景及圆形光点全部正常，授权交付与发布。

证据见 `handoff/integration/v006`；用户验收为 `pico-user-acceptance-v062.json`，对照入口为 `approved-ui/index.html`。既有 PCVR 与外设测试记录保留。

## 分发与产品接口

当前为 Development 演示构建。发行打包：

```powershell
.\voice-bridge\.venv\Scripts\python.exe scripts/package_delivery.py --version 0.6.2 --evidence handoff/integration/v006 --output handoff/release/v0.6.2 --source-ref HEAD
```

源码、Windows、PICO APK、验收包与 SHA-256 校验通过私有 GitHub Releases 分发；凭据、缓存、虚拟环境、运行日志和安装工具不上传。发行附件含 PICO APK、Windows ZIP、完整 Git 提交源码、UI/音频设计预览、验收 ZIP 和 SHA-256；历史版本保留。

[GitHub Release v0.6.2](https://github.com/ScyPolit/SnowSense/releases/tag/v0.6.2)；变更与附件说明见 [RELEASE-v006.md](docs/RELEASE-v006.md)。

装备产品接口为 EquipmentDefinition / EquipmentCatalog / EquipmentRig / IEquipmentEntitlements，可扩展SKU、内容版本和使用权；当前没有支付、账号或在线库存。资产许可、资源映射和真实几何统计见 `Assets/Presentation/Documentation`。
