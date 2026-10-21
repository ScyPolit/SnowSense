from enum import Enum

from pydantic import BaseModel, Field
from .actions import AppAction


class BridgeState(str, Enum):
    online = "online"
    offline = "offline"
    error = "error"
    timeout = "timeout"


class CoachRequest(BaseModel):
    text: str = Field(min_length=1, description="User text to forward")
    session_id: str | None = Field(default=None, max_length=128)
    context: str = Field(default="", max_length=12000)
    app_actions: bool = False


class ErrorDetail(BaseModel):
    code: str
    message: str
    retryable: bool = False


class CoachResponse(BaseModel):
    state: BridgeState
    reply: str | None = None
    error: ErrorDetail | None = None
    request_id: str
    model: str | None = None
    action: AppAction | None = None


class HealthResponse(BaseModel):
    status: str
    openclaw_configured: bool
    asr_available: bool = False
    tts_available: bool = False
