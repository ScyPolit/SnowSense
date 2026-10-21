"""Local session telemetry recorder. Raw logs stay outside release evidence."""
import argparse
import json
from pathlib import Path
import time

parser=argparse.ArgumentParser()
parser.add_argument('--source',required=True,type=Path)
parser.add_argument('--out',required=True,type=Path)
parser.add_argument('--seconds',type=int,default=1800)
args=parser.parse_args()
args.out.parent.mkdir(parents=True,exist_ok=True)
seen=None
until=time.monotonic()+args.seconds
with args.out.open('a',encoding='utf8',buffering=1) as output:
    while time.monotonic()<until:
        try:
            data=json.loads(args.source.read_text(encoding='utf-8-sig'))
            if data.get('utc')!=seen:
                seen=data.get('utc')
                output.write(json.dumps(data,ensure_ascii=False,separators=(',',':'))+'\n')
        except (OSError,ValueError):
            pass
        time.sleep(.5)
