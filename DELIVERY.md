# 雪境智感 0.5.0 · 独立在线 AI 交付

PICO 原生 APK 通过头显 Wi-Fi 直接使用在线语音识别、语言模型和语音合成。应用内完成录音、问答编排、有限界面动作、音频解码、播放与打断，不需要运行电脑桥接或 USB 端口转发。本版不是断网大模型推理方案。

## 安装与一次性配置

工程：`D:/scyDevelop/project`，PowerShell 7：

```powershell
cd D:\scyDevelop\project
.\scripts\Build-Project.ps1 -Target Android
.\scripts\Deploy-Pico.ps1 -Serial PA8210MGGA102582G
```

应用名“雪境智感”，包名 `com.snowsense.ski`，versionName `0.5.0` / versionCode `500`。部署脚本默认独立模式，不启动旧服务，关闭旧 USB 转发看门狗并移除 8787 映射。安装和一次性配置完成后，直接在 PICO 应用列表打开应用，USB 可以拔掉。AI 需要 Wi-Fi 和有效在线服务；麦克风首次使用需授权。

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

## 验证状态

- 101项桌面玩法/设置/计分/真实界面动作回归通过。
- 26项直连动作策略、配置边界、JSON与WAV检查通过。
- 9项Windows真实直连检查通过，包含ASR、模型、TTS下载/解码/播放、打断、装备页、竞技校准和取消旧操作。
- 本版PICO原生真实接口自动测试和实际拔线测试进行中，最终结果见 `handoff/integration/v005`。v0.4外设和运动人工验收保留为既有基线。
- 设计v004的66张实际截图及15Prefab/10页独立导入审计保留；本版未改动美术与表现层接口。

自动语音测试明确标为合成样本，真实麦克风与拔线体验分开记录。应用主循环帧时不等于持续显示刷新率认证。

## 分发与产品接口

当前为 Development 演示构建。发行打包：

```powershell
.\voice-bridge\.venv\Scripts\python.exe scripts/package_delivery.py --version 0.5.0 --evidence handoff/integration/v005
```

源码、Windows、PICO APK、验收包与 SHA-256 校验通过私有 GitHub Releases 分发；凭据、缓存、虚拟环境、运行日志和安装工具不上传。v0.4、v0.3及完整v004设计包保持历史版本。

装备产品接口为 EquipmentDefinition / EquipmentCatalog / EquipmentRig / IEquipmentEntitlements，可扩展SKU、内容版本和使用权；当前没有支付、账号或在线库存。资产许可、资源映射和真实几何统计见 `Assets/Presentation/Documentation`。
