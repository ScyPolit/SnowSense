# PICO Wi-Fi 独立 AI · v0.5

本版按用户确认的目标实现：无需个人电脑，PICO 连接 Wi-Fi 即可使用在线 AI。语言模型与百炼 ASR/TTS 仍在服务商运行；APK 内置录音、请求编排、响应解析、受限界面操作、WAV 解码、播放与打断，不运行 Python、Node 或 OpenClaw 后台，也不使用 USB 8787 转发。

```mermaid
flowchart LR
    Mic[PICO 麦克风] --> ASR[百炼 ASR]
    ASR --> App[APK 内置教练编排]
    App --> LLM[用户指定在线语言模型]
    LLM --> Guard[APK 有限动作校验]
    Guard --> UI[本地模式与界面]
    Guard --> TTS[百炼 TTS]
    TTS --> Audio[PICO 解码与播放]
```

LLM：用户指定的 `http://ddns.trdyun.xyz:10003/v1`，`qwen3.8-flash`。语音：中国站 `https://dashscope.aliyuncs.com/api/v1`，ASR `qwen3-asr-flash`，TTS `qwen3-tts-flash / Cherry`。LLM 地址由现有用户配置沿用；更换服务时可配置 HTTPS 地址。

## 安装与一次性配置

当前头显由开发部署脚本导入现有凭据；安装后即可拔掉 USB。配置不是运行时电脑依赖。共享 APK 不包含个人密钥，另一台设备安装时需要为该设备导入有效凭据。

```powershell
cd D:\scyDevelop\project
.\scripts\Build-Project.ps1 -Target Android
.\scripts\Deploy-Pico.ps1 -Serial PA8210MGGA102582G
```

`Deploy-Pico.ps1` 默认使用独立模式：安装 APK、导入 `.secrets/provider-credentials.json`，关闭旧 USB 语音转发看门狗并移除 8787 映射，再启动应用。不会启动电脑桥接服务。

凭据文件保留 `llm_base_url`、`llm_api_key`、`dashscope_api_key` 三个字段。`configure_standalone_ai.py` 通过 ADB 标准输入直接写入应用私有目录；应用校验后用 Android Keystore 的 AES-GCM 密钥加密，并删除明文导入文件。密钥不写入源码、StreamingAssets、APK 或日志。覆盖安装保留配置；卸载应用会清除配置，重装后需重新导入。

Windows PCVR 也可使用同一套直连流程：

```powershell
.\voice-bridge\.venv\Scripts\python.exe scripts/configure_standalone_ai.py --windows
.\scripts\Start-Demo.ps1
```

Windows 的配置位于用户配置目录；`Start-Demo.ps1` 发现直连配置时不启动旧桥接。历史 Python/OpenClaw 源码仍用于旧版本兼容与诊断，不是本版 APK 的运行依赖。

## 日常使用

PICO 连接 Wi-Fi，直接在头显应用列表打开“雪境智感”，每次按既有流程校准方向与实体杆高度。B 唤醒/打断教练，滑行不中断。可问操作问题，也可说“帮我开一场竞技模式”“打开滑雪装备”；未校准时开始请求进入校准，校准完成后再开始。

断网时本地滑雪、设置、校准、装备、振动和结算仍可使用；AI 明确显示网络不可用。没有实现断网语言模型推理。权限仅需网络和麦克风。

## 实现与验收

- `MobileAiSettings` / `AiCredentialStore.java`：设备私有配置、加密保存、无凭据时明确报错；Android 不自动回退到电脑桥接。
- `CoachClient.Direct`：ASR→LLM→本地动作→TTS→音频下载/解码/播放；取消会终止当前请求与播报。
- `CoachActionPolicy`：只接受六类既有应用操作，校验模式/页面/装备；询问、否定和未知操作不执行。明确常用请求有有限意图兜底。
- `WavAudio`：有界 PCM16/Float32 WAV 解码，处理流式 RIFF 长度，不调用电脑音频转码。
- 遥测提供 `coachTransport=direct_cloud`、配置是否就绪及各阶段 HTTP 状态，均不含密钥。完整证据集中在 `handoff/integration/v005`。
- 自动语音样本测试不等于真实麦克风测试；原生接口测试、用户拔线体感和桌面玩法回归分别记录。

接口依据：[百炼 ASR](https://help.aliyun.com/en/model-studio/qwen-asr-api-reference)、[百炼 TTS](https://help.aliyun.com/en/model-studio/qwen-tts-api)、[Android Keystore](https://developer.android.com/privacy-and-security/keystore)。
