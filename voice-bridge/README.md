# Voice/OpenClaw Bridge

无内置凭据的 FastAPI 语音与文本桥接服务。文本请求转发到 OpenClaw 的兼容 `/chat/completions` 接口，语音识别与合成接入中国站百炼。明确返回在线、离线、错误或超时状态。

Unity 录制 PCM16 WAV，分阶段调用 `/asr` → `/coach` → `/tts`，展示监听、识别、思考、播报与错误。服务端实现位于 `app/speech_api.py`；已完成真实服务及 PICO 麦克风联调。服务凭据保留在电脑端。

## API

- `GET /health`：进程状态、OpenClaw 配置状态、ASR/TTS 可用性。
- `POST /coach`：请求体 `{"text":"...", "session_id":"可选"}`。
- `POST /asr`：`{"audio_base64":"WAV的base64", "context":"{}", "session_id":"可选"}`，返回识别文本。录音限 0.15–15 秒 PCM16、单声道或双声道。
- `POST /tts`：`{"text":"最多600字符"}`，返回 `audio/wav`。会修正已完成流式 WAV 仍保留的占位长度。
- `POST /voice`：接收与 `/asr` 相同格式，串联识别、OpenClaw、合成；返回文本、音频 base64 与分阶段耗时，供完整链路验收。

响应的 `state`：

- `online`：OpenClaw 成功响应。
- `offline`：未配置 OpenClaw；HTTP 503，`reply` 以“离线响应：”明确标注。
- `timeout`：上游超时；HTTP 504。
- `error`：上游、协议或输入错误。

服务不会在未配置时伪造模型回答。

## 快速启动（Windows）

1. 可选：复制 `.env.example` 为 `.env`，填写 OpenClaw 地址。不要提交真实密钥。
2. 双击 `launch.cmd`，或执行：

```cmd
launch.cmd
```

默认监听 `127.0.0.1:8787`。生产环境建议由反向代理提供 TLS，并限制网络访问。`launch.cmd` 使用安全的本机监听默认值，并读取 `.env` 中的 host/port 配置。

手工启动：

```cmd
py -3 -m venv .venv
.venv\Scripts\python -m pip install -r requirements.txt
.venv\Scripts\python -m uvicorn app.main:app --host 127.0.0.1 --port 8787
```

## 配置

所有变量以 `VOICE_BRIDGE_` 开头，参考 `.env.example`：

- `OPENCLAW_BASE_URL`：OpenClaw 根地址；为空时进入明确离线模式。
- `OPENCLAW_API_KEY`：可选 Bearer token，不记录到日志。
- `OPENCLAW_MODEL`、`OPENCLAW_CHAT_PATH`：模型名及兼容接口路径。
- `OPENCLAW_TIMEOUT_SECONDS`：上游请求超时。
- `MAX_INPUT_CHARS`：输入字符限制。
- `DASHSCOPE_API_KEY`、`DASHSCOPE_BASE_URL`：百炼中国站凭据及 API 根地址。
- `ASR_MODEL`、`TTS_MODEL`、`TTS_VOICE`：默认 `qwen3-asr-flash`、`qwen3-tts-flash`、`Cherry`。

系统上下文在 `app/config.py` 中，保持简洁中文教练语境，可通过 `VOICE_BRIDGE_SYSTEM_CONTEXT` 覆盖。

## 调用示例

```powershell
Invoke-RestMethod http://127.0.0.1:8787/health
Invoke-RestMethod -Method Post http://127.0.0.1:8787/coach `
  -ContentType 'application/json' -Body '{"text":"我应该怎样安全控制滑行速度？"}'
```

未配置 OpenClaw 时示例：

```json
{
  "state": "offline",
  "reply": "离线响应：OpenClaw 端点尚未配置，未向外部模型发送请求。",
  "error": {"code": "openclaw_not_configured", "message": "...", "retryable": false},
  "request_id": "...",
  "model": null
}
```

## 测试

单元测试不请求真实服务，也不需要凭据；覆盖在线/离线/超时、输入限制、录音格式及 WAV 头修复。目前 11 项通过。真实服务与真机结果单独记录在工程 `handoff/integration/evidence`。

```cmd
.venv\Scripts\python -m pytest -q
```

## 生产注意事项

- 密钥只通过环境变量或未提交的 `.env` 注入。
- 请求有输入大小限制、上游超时及稳定的错误结构。
- 应用日志不记录用户正文或密钥；关闭 httpx INFO URL 日志，避免打印 TTS 下载签名。
- 多实例部署时可在反向代理层增加认证、限流、TLS 和审计。
- `session_id` 作为 OpenAI-compatible `user` 字段传递；请勿放入敏感个人信息。
