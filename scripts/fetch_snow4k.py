"""Download only the three licensed Snow 02 maps, with resumable verified byte ranges."""
from concurrent.futures import ThreadPoolExecutor, as_completed
import hashlib
import json
from pathlib import Path
import time
import httpx

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/Presentation/Textures"
CACHE = ROOT / "Logs/snow4k-download"
CACHE.mkdir(parents=True, exist_ok=True)
metadata = httpx.get("https://api.polyhaven.com/files/snow_02", trust_env=False, timeout=30).json()
receipts = []
for key in ("Diffuse", "nor_gl", "Rough"):
    entry = metadata[key]["4k"]["jpg"]
    name = entry["url"].rsplit("/", 1)[1]
    target = OUT / name
    if not target.exists() or hashlib.md5(target.read_bytes()).hexdigest() != entry["md5"]:
        size = entry["size"]
        def chunk(index):
            start = index * 524288
            end = min(size - 1, start + 524287)
            part = CACHE / f"{name}.{index:03d}.part"
            if part.exists() and part.stat().st_size == end - start + 1:
                return index, part
            for attempt in range(4):
                try:
                    response = httpx.get(entry["url"], headers={"Range": f"bytes={start}-{end}"}, trust_env=False, timeout=45)
                    response.raise_for_status()
                    if response.status_code != 206 or len(response.content) != end-start+1:
                        raise ValueError("CDN did not honor requested byte range")
                    part.write_bytes(response.content)
                    return index, part
                except (httpx.HTTPError, ValueError):
                    if attempt == 3:
                        raise
                    time.sleep(attempt + 1)
        parts = {}
        with ThreadPoolExecutor(max_workers=8) as pool:
            futures = [pool.submit(chunk, i) for i in range((size + 524287)//524288)]
            for future in as_completed(futures):
                index, part = future.result()
                parts[index] = part
                print(json.dumps({"file": name, "completed_chunks": len(parts), "total_chunks": len(futures)}), flush=True)
        data = b"".join(parts[i].read_bytes() for i in sorted(parts))
        if len(data) != size or hashlib.md5(data).hexdigest() != entry["md5"]:
            raise ValueError("Downloaded source integrity mismatch")
        target.write_bytes(data)
    receipts.append({"file": name, "bytes": target.stat().st_size, "source": entry["url"], "md5": entry["md5"], "sha256": hashlib.sha256(target.read_bytes()).hexdigest(), "license": "CC0", "asset": "https://polyhaven.com/a/snow_02"})
(ROOT / "handoff/integration/snow-4k-sources.json").write_text(json.dumps(receipts, indent=2), encoding="utf8")
print("Verified all three Snow 02 4K source maps.")
