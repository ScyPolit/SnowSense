"""Package only redistributable project sources; reject known local secrets."""
import json
import argparse
import re
from pathlib import Path
import shutil
import zipfile

ROOT = Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser()
parser.add_argument('--version',default='0.5.0')
parser.add_argument('--evidence',default='handoff/integration/v005')
args=parser.parse_args()
if not re.fullmatch(r'\d+\.\d+\.\d+',args.version):
    raise ValueError('Version must be numeric major.minor.patch')
VERSION=args.version
DEST = ROOT / "handoff" / "release"
DEST.mkdir(parents=True, exist_ok=True)
blocked = {"Library", "Temp", "Logs", "obj", "Builds", ".venv", ".secrets", "__pycache__", ".pytest_cache", ".git"}
private_files = {".env", "mobile-ai-config.json", "mobile-ai-import.json", "ai-credentials.bin", "ai-credentials.pending"}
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
    return not any(part in blocked for part in parts) and path.name not in private_files and not path.name.endswith((".log", ".pyc"))

def add_checked(archive, path, name):
    data = path.read_bytes()
    if any(secret in data for secret in secrets):
        raise RuntimeError(f"Secret detected; refusing export: {path.relative_to(ROOT)}")
    archive.writestr(name, data)

source = DEST / f"SnowSense-{VERSION}-source.zip"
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
    package = DEST / f"SnowSense-{VERSION}-Windows.zip"
    with zipfile.ZipFile(package, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for path in sorted(windows.rglob("*")):
            if (path.is_file()
                    and not any("DoNotShip" in p or p in blocked for p in path.relative_to(windows).parts)
                    and path.name not in private_files
                    and not path.name.endswith((".log", ".pyc"))):
                add_checked(archive, path, "Windows/" + path.relative_to(windows).as_posix())
        add_checked(archive, ROOT / "DELIVERY.md", "DELIVERY.md")
    print("windows:", package.name, package.stat().st_size)
apk = ROOT / "Builds/Android/SnowSense.apk"
if apk.exists():
    data = apk.read_bytes()
    if any(secret in data for secret in secrets):
        raise RuntimeError("Secret detected in APK")
    shutil.copy2(apk, DEST / f"SnowSense-{VERSION}-PICO4.apk")
    print("apk:", apk.stat().st_size)
evidence = ROOT / args.evidence
if not evidence.is_dir():
    raise RuntimeError('Versioned verification directory is required')
with zipfile.ZipFile(DEST / f"SnowSense-{VERSION}-verification.zip", "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
    for path in sorted(evidence.rglob('*')):
        if path.is_file() and include(path):
            add_checked(archive,path,path.relative_to(evidence).as_posix())
    add_checked(archive,ROOT/"DELIVERY.md","DELIVERY.md")
import hashlib
manifest={"version":VERSION,"files":[{"name":p.name,"bytes":p.stat().st_size,"sha256":hashlib.sha256(p.read_bytes()).hexdigest()} for p in sorted(DEST.glob(f'SnowSense-{VERSION}-*')) if p.is_file() and p.suffix in {".apk",".zip"}]}
(DEST/f"SHA256-{VERSION}.json").write_text(json.dumps(manifest,indent=2),encoding="utf-8",newline="\n")
print("verification and SHA256 manifest written")
