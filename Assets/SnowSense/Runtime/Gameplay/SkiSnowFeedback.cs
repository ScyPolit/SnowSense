using SnowSense.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace SnowSense.Gameplay
{
    /// <summary>Bounded presentation effects, sampled against the actual ski surface.</summary>
    public sealed class SkiSnowFeedback : MonoBehaviour
    {
        public Material dustMaterial, trailMaterial;
        private AppController app;
        private SkiMotor motor;
        private SnowSense.Input.PoleSkiController poles;
        private readonly ParticleSystem[] dust=new ParticleSystem[2];
        private readonly TrailRenderer[] trails=new TrailRenderer[2];
        private Vector3 previousRoot;
        private bool hasPreviousRoot;
        private void Start()
        {
            app=FindFirstObjectByType<AppController>(); motor=GetComponent<SkiMotor>();poles=GetComponent<SnowSense.Input.PoleSkiController>();
            for(int i=0;i<2;i++) {
                var go=new GameObject("Ski powder "+i); go.transform.SetParent(transform,false); var ps=go.AddComponent<ParticleSystem>(); ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main; main.playOnAwake=false; main.maxParticles=160; main.startLifetime=new ParticleSystem.MinMaxCurve(.25f,.65f); main.startSpeed=new ParticleSystem.MinMaxCurve(.5f,1.3f); main.startSize=new ParticleSystem.MinMaxCurve(.035f,.13f); main.startColor=new Color(1,1,1,.7f); main.simulationSpace=ParticleSystemSimulationSpace.World; main.gravityModifier=.25f;
                var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=18; shape.radius=.07f;
                var fade=ps.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.85f,.12f),new GradientAlphaKey(.45f,.55f),new GradientAlphaKey(0,1)});fade.color=gradient;
                var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.45f,1,1.3f));
                var emission=ps.emission; emission.rateOverTime=0;
                var renderer=ps.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial=dustMaterial; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false; dust[i]=ps; ps.Play();
                var mark=new GameObject("Temporary ski line "+i); mark.transform.SetParent(transform,false); var trail=mark.AddComponent<TrailRenderer>(); trail.sharedMaterial=trailMaterial; trail.time=12; trail.minVertexDistance=.25f; trail.startWidth=.045f; trail.endWidth=.065f; trail.emitting=false; trail.alignment=LineAlignment.TransformZ; trail.shadowCastingMode=ShadowCastingMode.Off; trail.receiveShadows=false; trail.startColor=new Color(.66f,.77f,.84f,.55f); trail.endColor=new Color(.8f,.87f,.9f,0); trails[i]=trail;
            }
        }
        private void LateUpdate()
        {
            bool running=app && app.State.screen==AppScreen.Skiing; float speed=motor?motor.SpeedMetresPerSecond:0;
            bool trackVisible=app && app.State.screen is AppScreen.Skiing or AppScreen.Paused or AppScreen.Results;
            bool teleported=hasPreviousRoot&&(transform.position-previousRoot).sqrMagnitude>25;previousRoot=transform.position;hasPreviousRoot=true;
            for(int i=0;i<2;i++) {
                if(!dust[i]) continue;
                dust[i].GetComponent<ParticleSystemRenderer>().enabled=trackVisible;trails[i].enabled=trackVisible;
                if(teleported||!trackVisible) {trails[i].Clear();dust[i].Clear();}
                var origin=transform.TransformPoint(new Vector3(i==0?-.16f:.16f,.35f,.16f));
                RaycastHit hit=default;
                bool ground=running && Physics.Raycast(origin,Vector3.down,out hit,1.3f,~0,QueryTriggerInteraction.Ignore);
                if(ground) {
                    var velocity=motor?motor.LocalPlanarVelocity:Vector2.zero;
                    var travel=transform.forward*velocity.y+transform.right*velocity.x;
                    var spray=travel.sqrMagnitude>.01f?-travel.normalized:-transform.forward;
                    dust[i].transform.SetPositionAndRotation(hit.point+hit.normal*.04f,Quaternion.LookRotation(spray+hit.normal*.65f,hit.normal));
                    trails[i].transform.SetPositionAndRotation(hit.point+hit.normal*.018f,Quaternion.LookRotation(hit.normal,transform.forward));
                }
                float edge=poles?Mathf.Abs(poles.RollDegrees)/18:0,braking=poles?poles.Braking:0;
                var emission=dust[i].emission; emission.rateOverTime=ground&&speed>.3f?Mathf.Clamp(speed*2+edge*28+braking*65,0,75):0;
                var main=dust[i].main;main.startSpeed=new ParticleSystem.MinMaxCurve(.3f+speed*.04f,.6f+speed*.08f+braking*1.2f);
                trails[i].emitting=ground&&speed>.4f;
            }
        }
    }
}
