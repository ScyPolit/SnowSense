using System;
using System.Collections.Generic;
using SnowSense.Coach;
using SnowSense.Gameplay;
using SnowSense.Input;
using UnityEngine;

namespace SnowSense.Core
{
    public sealed class SnowAudioDirector:MonoBehaviour
    {
        public AudioClip[] clips=Array.Empty<AudioClip>();
        private readonly Dictionary<string,AudioClip> library=new();
        private readonly AudioSource[] effects=new AudioSource[8];
        private readonly string[] channels=new string[8];
        private AudioSource music,wind,glide;private AppController app;private CoachClient coach;private PoleSkiController poles;private SkiMotor motor;private SkiInputReader input;
        private float duck=1,nextFocus,nextCarve,nextLeft,nextRight;private bool leftTouch,rightTouch,suspended;
        private AppScreen previousScreen;private int previousGates;private bool calibrated;
        public float MusicGain=>music?music.volume:0;
        public bool IsDucked=>duck<.99f;
        public int ActiveEffects {get{int n=0;foreach(var s in effects)if(s&&s.isPlaying)n++;return n;}}
        private void Awake()
        {
            foreach(var c in clips)if(c)library[c.name]=c;
            music=Source();wind=Source();glide=Source();for(int i=0;i<effects.Length;i++)effects[i]=Source();
            PrepareLoop(music,"bgm-alpine");PrepareLoop(wind,"ambience-wind");PrepareLoop(glide,"ski-glide");
        }
        private AudioSource Source(){var s=gameObject.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;s.volume=0;return s;}
        private void PrepareLoop(AudioSource source,string id){if(library.TryGetValue(id,out var clip)){source.clip=clip;source.loop=true;}}
        private void Start(){app=GetComponent<AppController>();coach=GetComponent<CoachClient>();poles=FindFirstObjectByType<PoleSkiController>();motor=FindFirstObjectByType<SkiMotor>();input=FindFirstObjectByType<SkiInputReader>();}
        public void PlayCue(string id)
        {
            if(id=="ui-focus"){if(Time.unscaledTime<nextFocus)return;nextFocus=Time.unscaledTime+.09f;}
            Play(id,id=="coach-alert"||id=="coach-volume-sample"?"coach":"sfx",0);
        }
        public void Preview(string id){if(id=="bgm-alpine")Play(id,"music",0);else if(id=="ambience-wind")Play(id,"ambience",0);else PlayCue(id);}
        private float Gain(string category)
        {
            if(!app||suspended)return 0;var s=app.State.settings;
            return category switch {"music"=>s.musicEnabled?s.musicVolume:0,"ambience"=>s.ambienceEnabled?s.ambienceVolume:0,"coach"=>s.coachVolume,_=>s.sfxEnabled?s.sfxVolume:0};
        }
        private void Play(string id,string category,float pan)
        {
            if(suspended||!library.TryGetValue(id,out var clip)||Gain(category)<=0)return;
            int slot=Array.FindIndex(effects,s=>!s.isPlaying);if(slot<0)slot=0;
            var source=effects[slot];source.Stop();source.clip=clip;source.volume=Gain(category);source.panStereo=pan;channels[slot]=category;source.Play();
        }
        private void Loop(AudioSource source,float volume)
        {
            source.volume=volume;if(volume>.0001f&&!source.isPlaying&&source.clip)source.Play();
            if(volume<=.0001f&&source.isPlaying)source.Pause();
        }
        private void Update()
        {
            if(!app)return;
            if(app.State.screen!=previousScreen){if(app.State.screen==AppScreen.Paused||previousScreen==AppScreen.Paused&&app.State.screen==AppScreen.Skiing)PlayCue("pause");if(app.State.screen==AppScreen.Results)PlayCue("finish");previousScreen=app.State.screen;}
            if(app.State.gatesPassed>previousGates)PlayCue("gate-pass");previousGates=app.State.gatesPassed;
            if(app.State.heightReady&&!calibrated)PlayCue("calibrated");calibrated=app.State.heightReady;
            bool voice=coach&&(coach.State==CoachState.Speaking||coach.State==CoachState.Listening);
            for(int i=0;i<effects.Length;i++)if(effects[i].isPlaying){effects[i].volume=Gain(channels[i]);voice|=channels[i]=="coach"&&effects[i].clip&&effects[i].clip.name=="coach-volume-sample";}
            float target=app.State.settings.duckMusic&&voice ? .22f : 1;
            duck=Mathf.MoveTowards(duck,target,Time.unscaledDeltaTime/(target<duck ? .12f : .45f));
            bool running=app.State.screen==AppScreen.Skiing;
            Loop(music,Gain("music")*duck*(running ? .7f : 1));Loop(wind,Gain("ambience")*(running?1:.65f));
            if(coach)coach.SetPlaybackVolume(suspended?0:app.State.settings.coachVolume);
            float speed=motor?motor.SpeedMetresPerSecond:0;
            bool ground=running&&motor&&Physics.Raycast(motor.transform.position+Vector3.up*.3f,Vector3.down,1.3f,~0,QueryTriggerInteraction.Ignore);
            Loop(glide,ground?Gain("sfx")*Mathf.Clamp01(speed/10)*.65f:0);glide.pitch=Mathf.Lerp(.8f,1.22f,Mathf.Clamp01(speed/13));
            if(running&&poles) {
                if(poles.Left.touching&&!leftTouch&&Time.unscaledTime>=nextLeft){Play("pole-plant","sfx",-.55f);nextLeft=Time.unscaledTime+.15f;}
                if(poles.Right.touching&&!rightTouch&&Time.unscaledTime>=nextRight){Play("pole-plant","sfx",.55f);nextRight=Time.unscaledTime+.15f;}
                if(ground&&speed>1&&Time.unscaledTime>=nextCarve&&(Mathf.Abs(poles.RollDegrees)>6||input&&input.Brake>.25f)){Play("ski-carve","sfx",Mathf.Clamp(poles.RollDegrees/22,-.7f,.7f));nextCarve=Time.unscaledTime+1.35f;}
                leftTouch=poles.Left.touching;rightTouch=poles.Right.touching;
            }else leftTouch=rightTouch=false;
        }
        private void OnApplicationPause(bool paused)=>Suspend(paused);
        private void OnApplicationFocus(bool focused)=>Suspend(!focused);
        private void Suspend(bool value){suspended=value;if(value){foreach(var s in effects)if(s)s.Stop();if(music)music.Pause();if(wind)wind.Pause();if(glide)glide.Pause();}}
        private void OnDisable()=>Suspend(true);
        private void OnEnable()=>suspended=false;
    }
}
