"""Render the same fixed review sequence as a portable WAV; does not change the game."""
from pathlib import Path
import json,hashlib,wave
import numpy as np
from scipy.signal import resample_poly
ROOT=Path(__file__).resolve().parent
SR=44100
LENGTH=int(20.5*SR)
def load(name):
    with wave.open(str(ROOT/'audio'/(name+'.wav')),'rb') as sound:
        data=np.frombuffer(sound.readframes(sound.getnframes()),dtype='<i2').astype(float)/32768
        data=data.reshape(-1,sound.getnchannels())
        if data.shape[1]==1:data=np.repeat(data,2,axis=1)
        if sound.getframerate()!=SR:data=resample_poly(data,SR,sound.getframerate(),axis=0)
        return data
music=load('bgm-alpine')[:LENGTH]*.8*.35
music[:18*SR]*=.7
wind=load('ambience-wind')
mix=np.tile(wind,(int(np.ceil(LENGTH/len(wind))),1))[:LENGTH]*.8*.45
voice=load('coach-voice')
start=int(11.3*SR);end=min(LENGTH,start+len(voice))
duck=np.ones(LENGTH);duck[start:end]=.22
attack=int(.1*SR);release=int(.4*SR)
duck[start-attack:start]=np.linspace(1,.22,attack)
duck[end:min(LENGTH,end+release)]=np.linspace(.22,1,min(release,LENGTH-end))
mix+=music*duck[:,None]
for at,name in [(.4,'countdown'),(3.4,'pole-plant'),(4.1,'ski-glide'),(6.9,'ski-carve'),(8.8,'gate-pass'),(10.5,'coach-alert'),(11.3,'coach-voice'),(18,'finish')]:
    samples=load(name)*.8*(.85 if name.startswith('coach') else .65)
    at=int(at*SR);count=min(len(samples),LENGTH-at)
    mix[at:at+count]+=samples[:count]
peak=float(np.max(np.abs(mix)))
if peak>.75:mix*=.75/peak
fade=int(.1*SR);mix[:fade]*=np.linspace(0,1,fade)[:,None];mix[-fade:]*=np.linspace(1,0,fade)[:,None]
path=ROOT/'audio/scene-preview.wav'
with wave.open(str(path),'wb') as sound:
    sound.setnchannels(2);sound.setsampwidth(2);sound.setframerate(SR);sound.writeframes((mix*32767).astype('<i2').tobytes())
(ROOT/'scene-audio-review.json').write_text(json.dumps({'kind':'Fixed review mix, not a captured gameplay recording','seconds':20.5,'format':'PCM16 stereo 44100Hz','events':['countdown','pole plant','ski glide','carve','gate pass','coach with music ducking','finish'],'peak':round(float(np.max(np.abs(mix))),4),'sha256':hashlib.sha256(path.read_bytes()).hexdigest()},ensure_ascii=False,indent=2),encoding='utf-8',newline='\n')
print('Portable scene mix saved:',round(len(mix)/SR,1),'seconds; peak',round(float(np.max(np.abs(mix))),4))
