import httpx
import pytest
from fastapi.testclient import TestClient

from app.config import Settings, get_settings
from app.main import app, get_openclaw_client
from app.openclaw import OpenClawClient


@pytest.fixture
def base_settings() -> Settings:
    return Settings(openclaw_base_url=None, dashscope_api_key=None, max_input_chars=100, _env_file=None)


@pytest.fixture
def client(base_settings: Settings):
    app.dependency_overrides[get_settings] = lambda: base_settings
    with TestClient(app) as test_client:
        yield test_client
    app.dependency_overrides.clear()


def test_health_is_explicit_about_capabilities(client: TestClient):
    response = client.get("/health")
    assert response.status_code == 200
    assert response.json() == {
        "status": "ok",
        "openclaw_configured": False,
        "asr_available": False,
        "tts_available": False,
    }


def test_coach_returns_labelled_offline_response(client: TestClient):
    response = client.post("/coach", json={"text": "帮我制定计划"})
    assert response.status_code == 503
    body = response.json()
    assert body["state"] == "offline"
    assert body["reply"].startswith("离线响应：")
    assert body["error"]["code"] == "openclaw_not_configured"


def test_input_limit_is_enforced(client: TestClient):
    response = client.post("/coach", json={"text": "长" * 101})
    assert response.status_code == 413
    assert response.json()["error"]["code"] == "input_too_large"


def make_mock_client(settings: Settings, handler) -> OpenClawClient:
    transport = httpx.MockTransport(handler)
    return OpenClawClient(settings, httpx.AsyncClient(transport=transport))


def test_coach_forwards_openai_compatible_request():
    settings = Settings(openclaw_base_url="http://openclaw.local", openclaw_api_key="secret")

    def handler(request: httpx.Request) -> httpx.Response:
        assert request.url.path == "/v1/chat/completions"
        assert request.headers["authorization"] == "Bearer secret"
        payload = __import__("json").loads(request.content)
        assert payload["messages"][0]["role"] == "system"
        assert payload["messages"][1]["content"] == "下一步做什么？"
        return httpx.Response(
            200,
            json={"model": "mock-model", "choices": [{"message": {"content": "先列出一个小目标。"}}]},
        )

    mock_client = make_mock_client(settings, handler)
    app.dependency_overrides[get_settings] = lambda: settings
    app.dependency_overrides[get_openclaw_client] = lambda: mock_client
    try:
        with TestClient(app) as test_client:
            response = test_client.post("/coach", json={"text": "下一步做什么？"})
        assert response.status_code == 200
        assert response.json()["state"] == "online"
        assert response.json()["reply"] == "先列出一个小目标。"
    finally:
        app.dependency_overrides.clear()
        import asyncio
        asyncio.run(mock_client.http_client.aclose())


def test_timeout_has_explicit_state():
    settings = Settings(openclaw_base_url="http://openclaw.local")

    def handler(request: httpx.Request) -> httpx.Response:
        raise httpx.ReadTimeout("slow", request=request)

    mock_client = make_mock_client(settings, handler)
    app.dependency_overrides[get_settings] = lambda: settings
    app.dependency_overrides[get_openclaw_client] = lambda: mock_client
    try:
        with TestClient(app) as test_client:
            response = test_client.post("/coach", json={"text": "你好"})
        assert response.status_code == 504
        assert response.json()["state"] == "timeout"
        assert response.json()["error"]["retryable"] is True
    finally:
        app.dependency_overrides.clear()
        import asyncio
        asyncio.run(mock_client.http_client.aclose())
