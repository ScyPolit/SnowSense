import base64
import io
import struct
import wave

import pytest

from app.speech_api import SpeechError, decode_audio, normalize_wav


def wav(seconds=1):
    stream = io.BytesIO()
    with wave.open(stream, "wb") as output:
        output.setnchannels(1)
        output.setsampwidth(2)
        output.setframerate(16000)
        output.writeframes(b"\0\0" * int(16000 * seconds))
    return stream.getvalue()


def test_valid_unity_pcm_audio_is_preserved():
    data = wav()
    assert decode_audio(base64.b64encode(data).decode()) == data


@pytest.mark.parametrize("payload", ["not base64", base64.b64encode(b"not wav").decode(), base64.b64encode(wav(16)).decode()], ids=["bad-base64", "bad-wav", "too-long"])
def test_invalid_or_excessive_audio_is_rejected(payload):
    with pytest.raises(SpeechError):
        decode_audio(payload)


def test_tts_streaming_placeholder_lengths_are_repaired():
    complete = wav()
    streamed = bytearray(complete)
    struct.pack_into("<I", streamed, 4, 0x7FFFFFFF)
    struct.pack_into("<I", streamed, 40, 0x7FFFFFFF)
    fixed = normalize_wav(bytes(streamed))
    assert fixed == complete
    with wave.open(io.BytesIO(fixed)) as audio:
        assert audio.getnframes() == 16000


def test_non_wav_tts_is_rejected():
    with pytest.raises(SpeechError):
        normalize_wav(b"{json error}")
