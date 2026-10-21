"""Publish the verified design kit without caches, private configuration or logs."""
from datetime import datetime, timezone
import hashlib
import html
import json
from pathlib import Path
import shutil
import tarfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
PREVIEW = ROOT / "design-preview"
DEST = ROOT / "handoff/design/v004"
RELEASE = ROOT / "handoff/release"
BLOCKED = {"Library", "Temp", "Logs", "obj", ".venv", ".secrets", "__pycache__", ".pytest_cache", ".git"}
SECRETS = []
credentials = ROOT / ".secrets/provider-credentials.json"
if credentials.exists():
    SECRETS.extend(v.encode() for k, v in json.loads(credentials.read_text(encoding="utf-8-sig")).items()
                   if "key" in k and isinstance(v, str) and v)
gateway_config = ROOT.parent / "tools/OpenClaw/state/openclaw.json"
if gateway_config.exists():
    token = json.loads(gateway_config.read_text(encoding="utf-8-sig")).get("gateway", {}).get("auth", {}).get("token")
    if token:
        SECRETS.append(token.encode())

def eligible(path, base):
    return (path.is_file() and not any(p in BLOCKED or "DoNotShip" in p for p in path.relative_to(base).parts)
            and path.name != ".env" and not path.name.endswith((".log", ".pyc")))

def add(archive, path, name):
    data = path.read_bytes()
    if any(secret in data for secret in SECRETS):
        raise RuntimeError("Known private credential present in design export")
    archive.writestr(name, data)

def zip_tree(destination, base, folders):
    with zipfile.ZipFile(destination, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for folder in folders:
            for path in sorted((base / folder).rglob("*")):
                if eligible(path, base):
                    add(archive, path, path.relative_to(base).as_posix())

report_path = DEST / "Screenshots/runtime-report.txt"
report = report_path.read_text(encoding="utf-8")
if (DEST / "Screenshots/FAILURE.txt").exists() or any(t in report for t in ["OVERFLOW", "MISSING GLYPH"]):
    raise RuntimeError("Design runtime QA did not pass")

required = ["main_menu", "mode_select", "track_select", "settings", "calibration", "skiing", "paused", "results", "device_test", "equipment",
            "sport_hud", "competition_hud", "no_history", "no_microphone", "environment_menu", "environment_alpine"]
required += ["body_"+s for s in ["joystick","headset","none"]]
required += ["pole_"+s for s in ["forward","backward","left","right"]]
required += ["pole_strength_"+s for s in ["min","default","max"]]
required += ["calibration_"+s for s in ["pending","direction","ready"]]
required += ["equipment_"+s for s in ["all_mountain","carving","racing"]]
required += ["asset_"+s for s in ["Ski-all_mountain","Ski-carving","Ski-racing","Pole-carving","Pole-racing"]]
required += ["coach_" + s for s in ["idle", "connecting", "listening", "transcribing", "thinking", "speaking", "cancelled", "offline", "error", "unknown_new_state"]]
required += ["microphone_" + s for s in ["unknown", "unavailable", "permission_required", "ready", "recording", "error"]]
required += ["button_" + s for s in ["normal", "hover", "pressed", "selected", "disabled"]]
required += ["asset_" + s for s in ["SkiVisual", "PoleVisual", "GateVisual", "SafetyFenceVisual", "PineTreeVisual", "RockVisual", "PineTreeVisual_LOD1", "PineTreeVisual_LOD2"]]
assert all((DEST / "Screenshots" / (s + ".png")).is_file() for s in required), "Required capture missing"

# The final runtime API and original production prefab/mesh GUIDs stay aligned.
for folder in ["Runtime", "Prefabs", "Models", "Materials", "Textures", "Fonts", "Shaders"]:
    for path in (ROOT / "Assets/Presentation" / folder).rglob("*"):
        if path.is_file():
            counterpart = PREVIEW / path.relative_to(ROOT)
            assert counterpart.exists() and path.read_bytes() == counterpart.read_bytes(), "Production asset drift: " + str(path.relative_to(ROOT))

docs = DEST / "Documentation"
docs.mkdir(exist_ok=True)
for path in (PREVIEW / "Assets/Presentation/Documentation").iterdir():
    if path.is_file() and path.suffix != ".meta":
        shutil.copy2(path, docs / path.name)
for name in ["integration-contract.json", "track-layout.json"]:
    shutil.copy2(ROOT / "handoff/shared" / name, docs / name)
shutil.copy2(ROOT / "handoff/integration/v004/physical-acceptance.json", docs / "physical-acceptance.json")
assert (docs / "import-validation.json").exists(), "Independent import validation missing"
import_report = json.loads((docs / "import-validation.json").read_text(encoding="utf-8"))
assert import_report["passed"]
assert import_report["packageSha256"] == hashlib.sha256((DEST / "SnowSense-Presentation-v004.unitypackage").read_bytes()).hexdigest(), "Import report is for another package"

rows = []
for name in required:
    category = "assets" if name.startswith(("asset_", "environment_")) else "states" if name.startswith(("coach_", "microphone_", "button_")) else "pages"
    rows.append(f'<a class="tile" data-kind="{category}" href="Screenshots/{name}.png" target="_blank"><img loading="lazy" src="Screenshots/{name}.png" alt="{html.escape(name)}"><span>{html.escape(name)}</span></a>')
gallery = """<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>雪境智感 · 最终设计交付 v004</title>
<style>:root{color-scheme:dark;font-family:'Microsoft YaHei',sans-serif;color:#f1f5f7;background:#102436}body{max-width:1500px;margin:auto;padding:40px 28px}h1{font-weight:500;letter-spacing:.08em}p{line-height:1.8;color:#acbfcd}.eyebrow{color:#8ac8e0;letter-spacing:.12em}.toolbar{display:flex;gap:12px;flex-wrap:wrap;position:sticky;top:0;background:#102436;padding:18px 0}button,a{color:#8ac8e0}button{border:1px solid #446275;background:#244456;padding:12px 22px;font:inherit;cursor:pointer}button[aria-pressed=true]{color:#102436;background:#8ac8e0}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(330px,1fr));gap:22px}.tile{display:block;background:#193446;text-decoration:none;overflow:hidden}.tile img{width:100%;aspect-ratio:16/9;object-fit:contain;background:#081722}.tile span{display:block;padding:14px}.palette{display:flex;gap:14px;flex-wrap:wrap}.swatch{padding:18px;min-width:110px;border:1px solid #446275}section{margin:40px 0}a:hover{text-decoration:underline}footer{margin-top:48px;border-top:1px solid #446275;padding-top:24px;color:#acbfcd}[hidden]{display:none!important}</style>
<header><div class="eyebrow">SNOWSENSE / PRESENTATION / v004</div><h1>雪境智感 · 设计与三维视觉</h1><p>Unity 可编辑资源、实际运行截图与交接说明。新增实体双杆校准、身体倾角与装备界面，雪场、雪具和清晰度同步改进。所有桌面预览数据均标有“设计预览”；模型图来自真实网格渲染。</p></header>
<section class="palette"><div class="swatch">Ink<br>#102436</div><div class="swatch" style="background:#f1f5f7;color:#102436">Snow<br>#F1F5F7</div><div class="swatch" style="background:#8ac8e0;color:#102436">Ice<br>#8AC8E0</div><div class="swatch" style="background:#c9a66b;color:#102436">Gold<br>#C9A66B</div></section>
<p>字体：Noto Sans CJK SC Regular / OFL。界面：1600 × 900 世界空间、缩放 0.0024、预览距离 3.1 m。按钮颜色过渡约 90 ms；HUD 保留中央视野。</p>
<section><a href="Documentation/INTEGRATION.md">接入说明</a> · <a href="Documentation/RESOURCE-MAP.md">资源映射</a> · <a href="Documentation/ASSET-SOURCES.md">来源与许可</a> · <a href="Documentation/PERFORMANCE.md">资产与性能统计</a> · <a href="Documentation/CHANGELOG.md">版本记录</a> · <a href="Screenshots/runtime-report.txt">实际运行检查</a></section>
<nav class="toolbar" aria-label="截图分类"><button data-filter="all" aria-pressed="true">全部</button><button data-filter="pages" aria-pressed="false">页面与三模式</button><button data-filter="states" aria-pressed="false">AI / 麦克风 / 按钮</button><button data-filter="assets" aria-pressed="false">环境与模型</button></nav><main class="grid">""" + "\n".join(rows) + """</main><footer>截图可点击查看原图。PICO 与 PCVR 人工确认见 Documentation/physical-acceptance.json；桌面截图不替代头显体感或性能认证。</footer><script>document.querySelectorAll('[data-filter]').forEach(b=>b.onclick=()=>{document.querySelectorAll('[data-filter]').forEach(x=>x.setAttribute('aria-pressed',String(x===b)));document.querySelectorAll('[data-kind]').forEach(x=>x.hidden=b.dataset.filter!=='all'&&x.dataset.kind!==b.dataset.filter)});</script></html>"""
(DEST / "REVIEW.html").write_text(gallery, encoding="utf-8")

source = DEST / "SnowSense-DesignPreview-v004-source.zip"
with zipfile.ZipFile(source, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
    for folder in ["Assets", "Packages", "ProjectSettings"]:
        for path in sorted((PREVIEW / folder).rglob("*")):
            if eligible(path, PREVIEW):
                add(archive, path, "design-preview/" + path.relative_to(PREVIEW).as_posix())
    for name in ["integration-contract.json", "track-layout.json"]:
        add(archive, ROOT / "handoff/shared" / name, "handoff/shared/" + name)
zip_tree(DEST / "SnowSense-DesignPreview-v004-Windows.zip", DEST, ["PreviewBuild"])

package = DEST / "SnowSense-Presentation-v004.unitypackage"
with tarfile.open(package, "r:gz") as archive:
    paths = [archive.extractfile(m).read().decode("utf-8-sig") for m in archive.getmembers() if m.name.endswith("/pathname")]
    assert paths and all(p.startswith("Assets/Presentation") for p in paths), "Package writes outside presentation namespace"
    assert "Assets/Presentation/Prefabs/PresentationRoot.prefab" in paths

acceptance = {
    "created_utc": datetime.now(timezone.utc).isoformat(), "version": "v004", "runtime_qa": "passed",
    "required_screenshots": len(required), "unitypackage_assets": len(paths), "production_asset_identity": "verified",
    "independent_import_validation": "passed; Unity AssetDatabase.ImportPackage in a separate project",
    "scope": "ten integrated pages, three HUD modes, all coach/microphone/button states, geometry and LOD gallery",
    "physical_acceptance": "separate user confirmation from integrated APK/PCVR; new runtime and hardware checks are recorded separately",
    "limits": "No CPU/GPU frame-time or sustained-refresh certification; real poles require per-launch calibration; no measured lower-body tracking"
}
(DEST / "ACCEPTANCE.json").write_text(json.dumps(acceptance, ensure_ascii=False, indent=2), encoding="utf-8")
bundle = RELEASE / "SnowSense-0.4.0-Design-v004.zip"
RELEASE.mkdir(exist_ok=True)
with zipfile.ZipFile(bundle, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
    for path in sorted(DEST.rglob("*")):
        if "PreviewBuild" not in path.relative_to(DEST).parts and path.name != "SHA256.json" and eligible(path, DEST):
            add(archive, path, "SnowSense-Design-v004/" + path.relative_to(DEST).as_posix())
with zipfile.ZipFile(bundle) as archive:
    assert archive.testzip() is None
manifest = {"file": bundle.name, "bytes": bundle.stat().st_size, "sha256": hashlib.sha256(bundle.read_bytes()).hexdigest()}
(DEST / "SHA256.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
print(json.dumps({"status": "passed", **acceptance, "bundle": manifest}, ensure_ascii=False, indent=2))
