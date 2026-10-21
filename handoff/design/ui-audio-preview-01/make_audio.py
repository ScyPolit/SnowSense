"""Original procedural review sounds; no downloaded music or audio libraries required at runtime."""
import hashlib,json,wave
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt

ROOT=Path(__file__).resolve().parent
OUT=ROOT/'audio'
SR=44100
rng=np.random.default_rng(2110)
manifest=[]
def save(name,samples,category,description,loop=False):
    samples=np.nan_to_num(samples)
    if samples.ndim==1:samples=np.column_stack([samples,samples])
    peak=float(np.max(np.abs(samples)))
    if peak>.62:samples*=.62/peak
    data=(np.clip(samples,-1,1)*32767).astype('<i2')
    path=OUT/(name+'.wav')
    with wave.open(str(path),'wb') as f:
        f.setnchannels(2);f.setsampwidth(2);f.setframerate(SR);f.writeframes(data.tobytes())
    manifest.append({'id':name,'file':'audio/'+name+'.wav','category':category,'description':description,'seconds':round(len(samples)/SR,3),'loop':loop,'peak':round(float(np.max(np.abs(samples))),4),'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'origin':'Original procedural synthesis for design review; not a field recording'})
def tone(seconds,hz,amp=.15,decay=5):
    t=np.arange(int(seconds*SR))/SR
    envelope=(1-np.exp(-t*160))*np.exp(-t*decay)*np.minimum(1,(seconds-t)*80)
    return amp*envelope*(np.sin(2*np.pi*hz*t)+.18*np.sin(2*np.pi*hz*2.002*t)+.05*np.sin(2*np.pi*hz*3*t))
def chord(seconds,notes):
    return sum((tone(seconds,n,.09,2.4) for n in notes))
def noise(seconds,cutoff=1500):
    return sosfilt(butter(3,cutoff,fs=SR,output='sos'),rng.standard_normal(int(seconds*SR)))
def fade(x,seconds=.035):
    n=min(int(seconds*SR),len(x)//2);x=x.copy();x[:n]*=np.linspace(0,1,n);x[-n:]*=np.linspace(1,0,n);return x
def place(dst,src,at,pan=0,circular=False):
    start=int(at*SR);gains=np.array([np.sqrt((1-pan)/2),np.sqrt((1+pan)/2)])
    indices=np.arange(len(src))+start
    if circular:np.add.at(dst,indices%len(dst),src[:,None]*gains)
    else:
        count=min(len(src),len(dst)-start)
        if count>0:dst[start:start+count]+=src[:count,None]*gains

# Eight bars at 80 BPM. Chord tones wrap into the beginning for a seamless loop.
music=np.zeros((24*SR,2));chords=[[146.832,220,277.183,329.628],[123.471,185,246.942,293.665],[97.999,146.832,195.998,246.942],[110,164.814,220,293.665]]
for bar in range(8):
    for j,hz in enumerate(chords[(bar//2)%4]):
        place(music,tone(6,hz,.040,1.3),bar*3+j*.08,(j-1.5)/4,True)
melody=[(0,440),(1.5,554.365),(3.75,659.255),(6,493.883),(8.25,440),(10.5,369.994),(12,391.995),(14.25,493.883),(16.5,587.33),(18.75,440),(21,329.628),(22.5,293.665)]
for at,hz in melody:
    note=tone(2.8,hz,.075,1.8);place(music,note,at,.17*np.sin(at),True);place(music,note*.19,at+.375,-.25,True)
music+=np.column_stack([np.roll(music[:,1],int(.071*SR)),np.roll(music[:,0],int(.089*SR))])*.1
save('bgm-alpine',music,'music','雪岭微光 · 轻柔键盘与和声，24秒循环',True)

wind=noise(12,650);t=np.arange(len(wind))/SR
wind*=.10*(.7+.3*np.sin(2*np.pi*t/12))
wind=fade(wind,.7)
save('ambience-wind',np.column_stack([wind,np.roll(wind,930)]),'ambience','雪场风声 · 低频、轻柔，无突发呼啸',True)
save('ui-focus',tone(.085,880,.06,30),'sfx','选项聚焦 · 短促柔和提示')
confirm=np.zeros((int(.3*SR),2));place(confirm,tone(.2,659.255,.12,15),0);place(confirm,tone(.16,987.767,.08,18),.055)
save('ui-confirm',confirm,'sfx','菜单确认 · 两音上行')
back=np.zeros((int(.26*SR),2));place(back,tone(.17,659.255,.1,18),0);place(back,tone(.17,493.883,.08,20),.055)
save('ui-back',back,'sfx','返回菜单 · 两音回落')
save('ui-toggle',tone(.115,740,.075,25),'sfx','设置切换 · 轻触确认')
glide=fade(noise(3.2,3300),.22);t=np.arange(len(glide))/SR
glide*=.17*(.7+.3*np.sin(2*np.pi*2.1*t))
save('ski-glide',np.column_stack([glide,np.roll(glide,480)]),'sfx','雪板滑行 · 连续细碎雪声',True)
carve=fade(noise(1.5,4800),.15);t=np.arange(len(carve))/SR
carve*=.42*np.sin(np.pi*t/1.5)**1.5
save('ski-carve',np.column_stack([carve,np.roll(carve,170)]),'sfx','压刃转弯 · 随力度渐强的擦雪声')
plant=noise(.38,1900);t=np.arange(len(plant))/SR
plant=fade(plant*np.exp(-t*22)*.47+tone(.38,135,.19,18),.008)
save('pole-plant',plant,'sfx','雪杖触地 · 短促低音与雪面颗粒')
save('gate-pass',chord(.52,[659.255,987.767])*.6,'sfx','通过旗门 · 清晰但轻量的成功提示')
countdown=np.zeros((int(3.4*SR),2))
for i in range(3):place(countdown,tone(.23,523.251 if i<2 else 1046.502,.15,14),i)
save('countdown',countdown,'sfx','出发倒计时 · 三声提示')
finish=np.zeros((int(2.3*SR),2))
for at,hz in [(0,587.33),(.18,739.989),(.36,880),(.7,1174.659)]:place(finish,tone(1.5,hz,.12,3.2),at)
save('finish',finish,'sfx','抵达终点 · 简短完成乐句')
save('coach-alert',chord(.42,[523.251,783.991])*.48,'coach','教练唤醒 · 柔和提示，不覆盖语音')
save('calibrated',chord(.7,[440,554.365,659.255])*.6,'sfx','校准完成 · 和弦确认')
save('pause',fade(noise(.32,1500),.05)*.16,'sfx','暂停与恢复 · 轻柔过渡')
save('error',tone(.32,261.626,.09,10),'sfx','操作未就绪 · 低音提示')
(ROOT/'audio-manifest.json').write_text(json.dumps({'sample_rate':SR,'format':'PCM16 stereo WAV','music_composition':'Original 80 BPM ambient keyboard study, created for this review','samples':manifest},ensure_ascii=False,indent=2),encoding='utf-8',newline='\n')
print('Generated',len(manifest),'original audio previews; maximum peak',max(x['peak'] for x in manifest))
