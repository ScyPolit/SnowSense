from functools import lru_cache

from pydantic import Field, HttpUrl
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    """Runtime configuration loaded from environment or a local .env file."""

    model_config = SettingsConfigDict(
        env_file=".env",
        env_file_encoding="utf-8",
        env_prefix="VOICE_BRIDGE_",
        extra="ignore",
    )

    app_name: str = "Voice/OpenClaw Bridge"
    environment: str = "production"
    host: str = "127.0.0.1"
    port: int = Field(default=8787, ge=1, le=65535)
    log_level: str = "INFO"

    openclaw_base_url: HttpUrl | None = None
    openclaw_api_key: str | None = None
    openclaw_model: str = "openclaw"
    openclaw_timeout_seconds: float = Field(default=20.0, gt=0, le=120)
    openclaw_chat_path: str = "/v1/chat/completions"
    max_input_chars: int = Field(default=4000, ge=1, le=32000)
    dashscope_api_key: str | None = None
    dashscope_base_url: str = "https://dashscope.aliyuncs.com/api/v1"
    asr_model: str = "qwen3-asr-flash"
    tts_model: str = "qwen3-tts-flash"
    tts_voice: str = "Cherry"

    system_context: str = (
        "你是雪境智感 VR 滑雪教练。只用一到两句中文回答，总长不超过90字。"
        "优先解释本应用控制：两只摇杆控制模拟身体倾角，设置可选头显姿态或无；触雪向后撑杖前移，向前推杖后移，向左撑杖右移，向右撑杖左移，抬杖回杆。静止植杖有阻力，扳机紧急刹车。"
        "右手B边滑边唤醒或打断教练，不自动暂停；左手X暂停。无需按握持键也能触雪，握持键可加强模拟杆压。"
        "用户佩戴头显原地操作，不要要求实际移动双脚、跳跃或大幅挥动；不推断未采集的脚部姿态或真实重心。"
        "依据提供的模式、速度和旗门数据回答；没有数据时直接说明。"
        "语音识别、语音合成与设备配置由应用处理，你只输出给滑雪用户朗读的教练答复。"
        "用户说测试语音时，回答已收到并简短问候；不要宣称服务未配置，不输出命令、代码或服务内部信息。"
    )


@lru_cache
def get_settings() -> Settings:
    return Settings()
