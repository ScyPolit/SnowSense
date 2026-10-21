import logging
import uuid
from contextlib import asynccontextmanager

import httpx
from fastapi import Depends, FastAPI, Request
from fastapi.responses import JSONResponse

from .config import Settings, get_settings
from .models import BridgeState, CoachRequest, CoachResponse, ErrorDetail, HealthResponse
from .openclaw import OpenClawClient, OpenClawError, OpenClawTimeout
from .actions import decode_reply

logger = logging.getLogger("voice_bridge")


@asynccontextmanager
async def lifespan(app: FastAPI):
    settings = get_settings()
    logging.basicConfig(level=getattr(logging, settings.log_level.upper(), logging.INFO))
    logging.getLogger("httpx").setLevel(logging.WARNING)
    app.state.http_client = httpx.AsyncClient(trust_env=False)
    yield
    await app.state.http_client.aclose()


app = FastAPI(
    title="Voice/OpenClaw Bridge",
    version="1.0.0",
    lifespan=lifespan,
)


def get_openclaw_client(request: Request, settings: Settings = Depends(get_settings)) -> OpenClawClient:
    return OpenClawClient(settings, request.app.state.http_client)


@app.get("/health", response_model=HealthResponse)
async def health(settings: Settings = Depends(get_settings)) -> HealthResponse:
    return HealthResponse(
        status="ok",
        openclaw_configured=settings.openclaw_base_url is not None,
        asr_available=bool(settings.dashscope_api_key),
        tts_available=bool(settings.dashscope_api_key),
    )


@app.post("/coach", response_model=CoachResponse)
async def coach(
    body: CoachRequest,
    settings: Settings = Depends(get_settings),
    client: OpenClawClient = Depends(get_openclaw_client),
) -> CoachResponse | JSONResponse:
    request_id = str(uuid.uuid4())
    text = body.text.strip()
    if not text:
        return JSONResponse(
            status_code=422,
            content=CoachResponse(
                state=BridgeState.error,
                error=ErrorDetail(code="empty_text", message="text 不能为空。"),
                request_id=request_id,
            ).model_dump(mode="json"),
        )
    if len(text) > settings.max_input_chars:
        return JSONResponse(
            status_code=413,
            content=CoachResponse(
                state=BridgeState.error,
                error=ErrorDetail(
                    code="input_too_large",
                    message=f"text 超过 {settings.max_input_chars} 字符限制。",
                ),
                request_id=request_id,
            ).model_dump(mode="json"),
        )

    try:
        reply, model = await client.coach(text, body.session_id, context=body.context, app_actions=body.app_actions)
    except OpenClawTimeout as exc:
        logger.warning("OpenClaw timeout request_id=%s", request_id)
        return JSONResponse(
            status_code=504,
            content=CoachResponse(
                state=BridgeState.timeout,
                error=ErrorDetail(code=exc.code, message=exc.message, retryable=exc.retryable),
                request_id=request_id,
            ).model_dump(mode="json"),
        )
    except OpenClawError as exc:
        logger.warning("OpenClaw error request_id=%s code=%s", request_id, exc.code)
        status_code = 503 if exc.code == "openclaw_not_configured" else 502
        state = BridgeState.offline if exc.code == "openclaw_not_configured" else BridgeState.error
        return JSONResponse(
            status_code=status_code,
            content=CoachResponse(
                state=state,
                reply=exc.message if state == BridgeState.offline else None,
                error=ErrorDetail(code=exc.code, message=exc.message, retryable=exc.retryable),
                request_id=request_id,
            ).model_dump(mode="json"),
        )

    reply, action = decode_reply(reply, text, body.app_actions)
    return CoachResponse(
        state=BridgeState.online,
        reply=reply,
        request_id=request_id,
        model=model or settings.openclaw_model,
        action=action,
    )


from .speech_api import router as speech_router
app.include_router(speech_router)
