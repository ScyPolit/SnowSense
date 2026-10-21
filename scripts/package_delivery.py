"""Package only redistributable project sources; reject known local secrets."""
import json
import argparse
import re
from pathlib import Path
import shutil
import zipfile
import subprocess

ROOT = Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser()
parser.add_argument('--version',default='0.6.2')
parser.add_argument('--evidence',default='handoff/integration/v006')
parser.add_argument('--output',default='handoff/release')
parser.add_argument('--source-ref',help='Archive this exact Git commit, including design sources and verification materials')
args=parser.parse_args()
if not re.fullmatch(r'\d+\.\d+\.\d+',args.version):
    raise ValueError('Version must be numeric major.minor.patch')
VERSION=args.version
DEST = (ROOT / args.output).resolve()
if not DEST.is_relative_to(ROOT / 'handoff' / 'release'):
    raise ValueError('Release output must stay inside handoff/release')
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
    check_stream(path.open('rb'), path.relative_to(ROOT).as_posix())
    archive.write(path, name)

def check_stream(stream, name):
    overlap=max((len(secret) for secret in secrets),default=1)-1
    tail=b''
    with stream:
        while chunk:=stream.read(1024*1024):
            data=tail+chunk
            if any(secret in data for secret in secrets):
                raise RuntimeError(f'Secret detected; refusing export: {name}')
            tail=data[-overlap:] if overlap else b''

def check_zip(path):
    with zipfile.ZipFile(path) as archive:
        for item in archive.infolist():
            if item.is_dir():continue
            if Path(item.filename).name in private_files or '.secrets' in Path(item.filename).parts:
                raise RuntimeError(f'Private file in package: {item.filename}')
            check_stream(archive.open(item), item.filename)

source = DEST / f"SnowSense-{VERSION}-source.zip"
source_commit=None
if args.source_ref:
    source_commit=subprocess.check_output(['git','rev-parse',args.source_ref+'^{commit}'],cwd=ROOT,text=True).strip()
    subprocess.run(['git','archive','--format=zip','--prefix=SnowSense/','--output='+str(source),source_commit],cwd=ROOT,check=True)
else:
    with zipfile.ZipFile(source, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for directory in ["Assets", "Packages", "ProjectSettings", "scripts", "voice-bridge", "docs", "design-preview", "handoff/shared", "handoff/design"]:
            for path in sorted((ROOT / directory).rglob("*")):
                if path.is_file() and include(path) and path.suffix not in {'.zip','.apk','.unitypackage'}:
                    add_checked(archive, path, "SnowSense/" + path.relative_to(ROOT).as_posix())
        for name in ["DELIVERY.md", "README.md", ".gitignore", ".gitattributes"]:
            path = ROOT / name
            if path.is_file():add_checked(archive, path, "SnowSense/" + name)
check_zip(source)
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
    check_zip(apk)
    shutil.copy2(apk, DEST / f"SnowSense-{VERSION}-PICO4.apk")
    print("apk:", apk.stat().st_size)
evidence = ROOT / args.evidence
if not evidence.is_dir():
    raise RuntimeError('Versioned verification directory is required')
with zipfile.ZipFile(DEST / f"SnowSense-{VERSION}-verification.zip", "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
    for path in sorted(evidence.rglob('*')):
        if path.is_file() and include(path):
            add_checked(archive,path,path.relative_to(ROOT).as_posix())
    # Preserve the accepted preview's relative links used by the visual comparison viewer.
    for path in sorted((ROOT/'handoff/design/ui-audio-preview-01').rglob('*')):
        if path.is_file() and include(path):add_checked(archive,path,path.relative_to(ROOT).as_posix())
    add_checked(archive,ROOT/"DELIVERY.md","DELIVERY.md")
design=DEST/f'SnowSense-{VERSION}-Design-UI-audio.zip'
with zipfile.ZipFile(design,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as archive:
    for relative in ['handoff/design/ui-audio-preview-01','handoff/design/hud-preview-01','handoff/integration/v006/approved-ui']:
        for path in sorted((ROOT/relative).rglob('*')):
            if path.is_file() and include(path):add_checked(archive,path,path.relative_to(ROOT).as_posix())
    for path in [ROOT/'DELIVERY.md',ROOT/'docs/RELEASE-v006.md']:
        if path.is_file():add_checked(archive,path,path.name)
import hashlib
def digest(path):
    h=hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda:stream.read(1024*1024),b''):h.update(chunk)
    return h.hexdigest()
manifest={"version":VERSION,"sourceCommit":source_commit,"files":[{"name":p.name,"bytes":p.stat().st_size,"sha256":digest(p)} for p in sorted(DEST.glob(f'SnowSense-{VERSION}-*')) if p.is_file() and p.suffix in {".apk",".zip"}]}
(DEST/f"SHA256-{VERSION}.json").write_text(json.dumps(manifest,indent=2),encoding="utf-8",newline="\n")
print("verification and SHA256 manifest written")
