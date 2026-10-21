"""Credentialed speech adapters. Provider keys never leave the PC bridge."""
import base64
import binascii
import io
import struct
import time
import uuid
import wave
from urllib.parse import urlparse

import httpx
from fastapi import APIRouter, Request
from fastapi.responses import JSONResponse, Response
from pydantic import BaseModel, Field

from .config import get_settings
from .openclaw import OpenClawClient, OpenClawError

router = APIRouter()


class AudioRequest(BaseModel):
    audio_base64: str = Field(min_length=1, max_length=2_800_000)
    context: str = Field(default="{}", max_length=6000)
    session_id: str | None = Field(default=None, max_length=128)


class TextRequest(BaseModel):
    text: str = Field(min_length=1, max_length=600)


class SpeechError(RuntimeError):
    def __init__(self, stage: str, message: str, status: int = 502):
        self.stage, self.message, self.status = stage, message, status


def normalize_wav(data: bytes) -> bytes:
    """Some TTS responses retain streaming RIFF lengths (0x7fffffff); repair the completed file."""
    if len(data) < 44 or data[:4] != b"RIFF" or data[8:12] != b"WAVE":
        raise SpeechError("tts", "语音合成返回了无效 WAV。")
    fixed = bytearray(data)
    struct.pack_into("<I", fixed, 4, len(fixed) - 8)
    cursor = 12
    while cursor + 8 <= len(fixed):
        size = struct.unpack_from("<I", fixed, cursor + 4)[0]
        if fixed[cursor:cursor+4] == b"data":
            struct.pack_into("<I", fixed, cursor + 4, len(fixed) - cursor - 8)
            return bytes(fixed)
        cursor += 8 + size + (size % 2)
    raise SpeechError("tts", "WAV 缺少音频数据块。")


def decode_audio(value: str) -> bytes:
    try:
        data = base64.b64decode(value, validate=True)
        with wave.open(io.BytesIO(data), "rb") as wav:
            duration = wav.getnframes() / wav.getframerate()
            if wav.getnchannels() not in (1, 2) or wav.getsampwidth() != 2 or not 0.15 <= duration <= 15:
                raise ValueError("unsupported audio")
        return data
    except (ValueError, binascii.Error, wave.Error, EOFError, ZeroDivisionError) as exc:
        raise SpeechError("audio", "录音格式无效，需要 0.15–15 秒的 PCM16 WAV。", 422) from exc


class SpeechClient:
    def __init__(self, client: httpx.AsyncClient):
        self.client = client
        self.settings = get_settings()

    async def call(self, model: str, inputs: dict, stage: str, parameters: dict | None = None) -> dict:
        if not self.settings.dashscope_api_key:
            raise SpeechError(stage, "语音服务尚未配置。", 503)
        payload = {"model": model, "input": inputs}
        if parameters:
            payload["parameters"] = parameters
        try:
            r = await self.client.post(
                self.settings.dashscope_base_url.rstrip("/") + "/services/aigc/multimodal-generation/generation",
                headers={"Authorization": "Bearer " + self.settings.dashscope_api_key},
                json=payload, timeout=30,
            )
            if not r.is_success:
                raise SpeechError(stage, f"语音服务返回 HTTP {r.status_code}。")
            r.encoding = "utf-8"
            return r.json()
        except httpx.TimeoutException as exc:
            raise SpeechError(stage, "语音服务超时，请重试。", 504) from exc
        except (httpx.RequestError, ValueError) as exc:
            raise SpeechError(stage, "无法获取有效语音服务响应。") from exc

    async def transcribe(self, audio: bytes) -> str:
        data = await self.call(self.settings.asr_model, {"messages": [
            {"role": "system", "content": [{"text": "滑雪场景：雪道、雪板、雪杖、旗门、转向、刹车、撑杖。"}]},
            {"role": "user", "content": [{"audio": "data:audio/wav;base64," + base64.b64encode(audio).decode()}]},
        ]}, "asr", {"asr_options": {"language": "zh", "enable_itn": True}})
        try:
            text = "".join(x.get("text", "") for x in data["output"]["choices"][0]["message"]["content"]).strip()
        except (KeyError, IndexError, TypeError) as exc:
            raise SpeechError("asr", "语音识别响应格式异常。") from exc
        if not text:
            raise SpeechError("asr", "没有识别到清晰语音，请靠近麦克风重试。", 422)
        return text

    async def synthesize(self, text: str) -> bytes:
        data = await self.call(self.settings.tts_model, {"text": text[:600], "voice": self.settings.tts_voice, "language_type": "Chinese"}, "tts")
        try:
            url = data["output"]["audio"]["url"]
            if not urlparse(url).hostname.endswith(".aliyuncs.com"):
                raise ValueError("unexpected audio host")
            if url.startswith("http://"):
                url = "https://" + url[7:]
            response = await self.client.get(url, timeout=30)
            response.raise_for_status()
            if not response.content.startswith(b"RIFF"):
                raise ValueError("expected WAV")
            return normalize_wav(response.content)
        except (KeyError, TypeError, AttributeError, ValueError, httpx.HTTPError) as exc:
            raise SpeechError("tts", "语音合成音频下载失败。") from exc


def failure(exc: SpeechError) -> JSONResponse:
    return JSONResponse(status_code=exc.status, content={"state": "error", "error": {"code": exc.stage, "message": exc.message}, "request_id": str(uuid.uuid4())})


@router.post("/asr")
async def asr(body: AudioRequest, request: Request):
    try:
        text = await SpeechClient(request.app.state.http_client).transcribe(decode_audio(body.audio_base64))
        return {"state": "online", "text": text}
    except SpeechError as exc:
        return failure(exc)


@router.post("/tts")
async def tts(body: TextRequest, request: Request):
    try:
        audio = await SpeechClient(request.app.state.http_client).synthesize(body.text)
        return Response(content=audio, media_type="audio/wav")
    except SpeechError as exc:
        return failure(exc)


@router.post("/voice")
async def voice(body: AudioRequest, request: Request):
    """Full-path smoke-test endpoint; the Unity client uses staged routes for visible states."""
    client = SpeechClient(request.app.state.http_client)
    start = time.monotonic()
    try:
        transcript = await client.transcribe(decode_audio(body.audio_base64))
        asr_done = time.monotonic()
        reply, model = await OpenClawClient(get_settings(), request.app.state.http_client).coach(transcript + "\n滑雪上下文(JSON)：" + body.context, body.session_id)
        model_done = time.monotonic()
        audio = await client.synthesize(reply)
        return {"state": "online", "transcript": transcript, "reply": reply, "audio_base64": base64.b64encode(audio).decode(), "model": model,
                "timings": {"asr_seconds": asr_done-start, "model_seconds": model_done-asr_done, "tts_seconds": time.monotonic()-model_done}}
    except SpeechError as exc:
        return failure(exc)
    except OpenClawError as exc:
        return JSONResponse(status_code=502, content={"state": "error", "error": {"code": exc.code, "message": exc.message}})
