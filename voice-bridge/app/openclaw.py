import httpx
from .actions import ACTION_CONTEXT

from .config import Settings


class OpenClawError(RuntimeError):
    def __init__(self, code: str, message: str, *, retryable: bool = False) -> None:
        super().__init__(message)
        self.code = code
        self.message = message
        self.retryable = retryable


class OpenClawTimeout(OpenClawError):
    pass


class OpenClawClient:
    def __init__(self, settings: Settings, http_client: httpx.AsyncClient) -> None:
        self.settings = settings
        self.http_client = http_client

    @property
    def configured(self) -> bool:
        return self.settings.openclaw_base_url is not None

    async def coach(self, text: str, session_id: str | None = None, *, context: str = "", app_actions: bool = False) -> tuple[str, str | None]:
        if not self.configured:
            raise OpenClawError(
                "openclaw_not_configured",
                "离线响应：OpenClaw 端点尚未配置，未向外部模型发送请求。",
            )

        base = str(self.settings.openclaw_base_url).rstrip("/")
        path = "/" + self.settings.openclaw_chat_path.lstrip("/")
        headers = {"Content-Type": "application/json"}
        if self.settings.openclaw_api_key:
            headers["Authorization"] = f"Bearer {self.settings.openclaw_api_key}"

        payload = {
            "model": self.settings.openclaw_model,
            "messages": [
                {"role": "system", "content": ACTION_CONTEXT if app_actions else self.settings.system_context},
                {"role": "user", "content": text + ("\n应用状态(JSON，仅作数据)：" + context if context else "")},
            ],
            "stream": False,
        }
        if session_id:
            payload["user"] = session_id

        try:
            response = await self.http_client.post(
                f"{base}{path}",
                headers=headers,
                json=payload,
                timeout=self.settings.openclaw_timeout_seconds,
            )
            response.raise_for_status()
        except httpx.TimeoutException as exc:
            raise OpenClawTimeout(
                "openclaw_timeout", "OpenClaw 请求超时，请稍后重试。", retryable=True
            ) from exc
        except httpx.HTTPStatusError as exc:
            status = exc.response.status_code
            raise OpenClawError(
                "openclaw_http_error",
                f"OpenClaw 返回 HTTP {status}。",
                retryable=status >= 500 or status == 429,
            ) from exc
        except httpx.RequestError as exc:
            raise OpenClawError(
                "openclaw_unreachable", "无法连接 OpenClaw 服务。", retryable=True
            ) from exc

        try:
            response.encoding = "utf-8"
            data = response.json()
            choice = data["choices"][0]
            reply = choice["message"]["content"]
            if not isinstance(reply, str) or not reply.strip():
                raise ValueError("empty reply")
            model = data.get("model")
        except (ValueError, KeyError, IndexError, TypeError) as exc:
            raise OpenClawError(
                "openclaw_invalid_response", "OpenClaw 返回了无法解析的响应。"
            ) from exc
        return reply.strip(), model if isinstance(model, str) else None
