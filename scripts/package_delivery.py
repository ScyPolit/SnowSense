"""Package only redistributable project sources; reject known local secrets."""
import json
from pathlib import Path
import shutil
import zipfile

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / "handoff" / "release"
DEST.mkdir(parents=True, exist_ok=True)
blocked = {"Library", "Temp", "Logs", "obj", "Builds", ".venv", ".secrets", "__pycache__", ".pytest_cache", ".git"}
secrets = []
local_secret = ROOT / ".secrets/provider-credentials.json"
if local_secret.exists():
    values = json.loads(local_secret.read_text(encoding="utf-8-sig"))
    secrets.extend(v.encode() for k, v in values.items() if "key" in k and isinstance(v, str) and v)
gateway_config = ROOT.parent / "tools/OpenClaw/state/openclaw.json"
if gateway_config.exists():
    token = json.loads(gateway_config.read_text(encoding="utf-8-sig")).get("gateway", {}).get("auth", {}).get("token")
    if token:
        secrets.append(token.encode())

def include(path):
    parts = path.relative_to(ROOT).parts
    return not any(part in blocked for part in parts) and path.name != ".env" and not path.name.endswith((".log", ".pyc"))

def add_checked(archive, path, name):
    data = path.read_bytes()
    if any(secret in data for secret in secrets):
        raise RuntimeError(f"Secret detected; refusing export: {path.relative_to(ROOT)}")
    archive.writestr(name, data)

source = DEST / "SnowSense-0.3.0-source.zip"
with zipfile.ZipFile(source, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
    for directory in ["Assets", "Packages", "ProjectSettings", "scripts", "voice-bridge", "docs"]:
        for path in sorted((ROOT / directory).rglob("*")):
            if path.is_file() and include(path):
                add_checked(archive, path, "SnowSense/" + path.relative_to(ROOT).as_posix())
    for name in ["DELIVERY.md", "README.md", ".gitignore", ".gitattributes"]:
        path = ROOT / name
        if path.is_file():
            add_checked(archive, path, "SnowSense/" + name)
    for relative in ["docs/vr-ski-spec.json", "handoff/shared/integration-contract.json", "handoff/shared/track-layout.json"]:
        path = ROOT / relative
        if path.is_file():
            add_checked(archive,path,"SnowSense/Documentation/original-requirements/" + path.name)
print("source:", source.name, source.stat().st_size)
windows = ROOT / "Builds/Windows"
if (windows / "SnowSense.exe").exists():
    package = DEST / "SnowSense-0.3.0-Windows.zip"
    with zipfile.ZipFile(package, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for path in sorted(windows.rglob("*")):
            if (path.is_file()
                    and not any("DoNotShip" in p or p in blocked for p in path.relative_to(windows).parts)
                    and path.name != ".env"
                    and not path.name.endswith((".log", ".pyc"))):
                add_checked(archive, path, "Windows/" + path.relative_to(windows).as_posix())
        add_checked(archive, ROOT / "DELIVERY.md", "DELIVERY.md")
    print("windows:", package.name, package.stat().st_size)
apk = ROOT / "Builds/Android/SnowSense.apk"
if apk.exists():
    data = apk.read_bytes()
    if any(secret in data for secret in secrets):
        raise RuntimeError("Secret detected in APK")
    shutil.copy2(apk, DEST / "SnowSense-0.3.0-PICO4.apk")
    print("apk:", apk.stat().st_size)
evidence = ROOT / "handoff/integration/evidence"
with zipfile.ZipFile(DEST / "SnowSense-0.3.0-verification.zip", "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
    for relative in ["automated-gameplay.json", "offline/automated-gameplay.json", "network/automated-gameplay.json", "physical-acceptance.json", "performance-observation.json", "speech-loops.json", "pico-final-stereo.png", "pcvr-telemetry.json", "pico-final-telemetry.json", "integrated-sport.png", "integrated-tutorial.png", "integrated-competition.png", "integrated-competition-results.png"]:
        path=evidence/relative
        if path.is_file():
            add_checked(archive,path,relative)
    add_checked(archive,ROOT/"DELIVERY.md","DELIVERY.md")
import hashlib
manifest={"files":[{"name":p.name,"bytes":p.stat().st_size,"sha256":hashlib.sha256(p.read_bytes()).hexdigest()} for p in sorted(DEST.iterdir()) if p.is_file() and p.suffix in {".apk",".zip"}]}
(DEST/"SHA256.json").write_text(json.dumps(manifest,indent=2),encoding="utf-8")
print("verification and SHA256 manifest written")
