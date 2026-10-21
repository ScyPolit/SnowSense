"""One-time device provisioning; provider credentials never enter the APK or Git."""
import argparse,json,os,subprocess
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser()
parser.add_argument('--credentials',type=Path,default=ROOT/'.secrets/provider-credentials.json')
parser.add_argument('--serial')
parser.add_argument('--windows',action='store_true')
args=parser.parse_args()
credentials=json.loads(args.credentials.read_text(encoding='utf-8-sig'))
for field in ('llm_base_url','llm_api_key','dashscope_api_key'):
    if not credentials.get(field):raise RuntimeError('Missing credential field: '+field)
config={'mode':'direct','llmBaseUrl':credentials['llm_base_url'].rstrip('/'),'llmApiKey':credentials['llm_api_key'],'llmModel':'qwen3.8-flash','speechBaseUrl':'https://dashscope.aliyuncs.com/api/v1','speechApiKey':credentials['dashscope_api_key'],'asrModel':'qwen3-asr-flash','ttsModel':'qwen3-tts-flash','ttsVoice':'Cherry'}
data=json.dumps(config,ensure_ascii=False).encode('utf-8')
if args.windows:
    folder=Path(os.environ['USERPROFILE'])/'AppData/LocalLow/SnowSense/雪境智感'
    folder.mkdir(parents=True,exist_ok=True)
    (folder/'mobile-ai-config.json').write_bytes(data)
    print('Direct AI configuration saved in the Windows user profile.')
if args.serial:
    adb=ROOT.parent/'tools/Unity/Editors/6000.0.30f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
    command=[str(adb),'-s',args.serial,'shell','-T','run-as','com.snowsense.ski','tee','files/mobile-ai-import.json']
    result=subprocess.run(command,input=data,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
    if result.returncode:raise RuntimeError('Private Android configuration import failed. Install the Development APK and authorize ADB first.')
    subprocess.run([str(adb),'-s',args.serial,'shell','run-as','com.snowsense.ski','chmod','600','files/mobile-ai-import.json'],stdout=subprocess.DEVNULL,stderr=subprocess.PIPE,check=True)
    print('PICO private AI configuration provisioned; the app will encrypt it with Android Keystore and remove the import file.')
if not args.windows and not args.serial:raise RuntimeError('Choose --serial or --windows.')
print('No credential values were printed.')
