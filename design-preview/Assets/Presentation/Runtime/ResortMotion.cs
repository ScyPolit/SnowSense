using UnityEngine;

namespace SnowSense.Presentation
{
    /// <summary>Presentation-only cable car loop. No collision or gameplay dependencies.</summary>
    public sealed class ResortMotion : MonoBehaviour
    {
        public Transform[] chairs = System.Array.Empty<Transform>();
        public Vector3 lower, upper;
        public float metresPerSecond = 2.4f, spacing = 26;
        private void Update()
        {
            float length = Vector3.Distance(lower, upper);
            if (length < 1) return;
            var direction = (upper - lower).normalized;
            const float radius=2.8f;float arc=Mathf.PI*radius,total=length*2+arc*2;
            var side = Vector3.Cross(Vector3.up, direction).normalized * radius;
            for (int i = 0; i < chairs.Length; i++)
            {
                if (!chairs[i]) continue;
                float t = Mathf.Repeat(Time.time * metresPerSecond + i * spacing,total);
                Vector3 position,tangent;
                if(t<length) {float f=t/length;position=Vector3.Lerp(lower,upper,f)+side-Vector3.up*Mathf.Sin(Mathf.Repeat(f*6,1)*Mathf.PI)*.6f;tangent=direction;}
                else if(t<length+arc) {float angle=(t-length)/radius;position=upper+side*Mathf.Cos(angle)+direction*radius*Mathf.Sin(angle);tangent=direction*Mathf.Cos(angle)-side.normalized*Mathf.Sin(angle);}
                else if(t<length*2+arc) {float f=(t-length-arc)/length;position=Vector3.Lerp(upper,lower,f)-side-Vector3.up*Mathf.Sin(Mathf.Repeat((1-f)*6,1)*Mathf.PI)*.6f;tangent=-direction;}
                else {float angle=(t-length*2-arc)/radius;position=lower-side*Mathf.Cos(angle)-direction*radius*Mathf.Sin(angle);tangent=-direction*Mathf.Cos(angle)+side.normalized*Mathf.Sin(angle);}
                chairs[i].localPosition=position;
                var heading=Vector3.ProjectOnPlane(tangent,Vector3.up).normalized;
                chairs[i].localRotation=Quaternion.LookRotation(heading,Vector3.up)*Quaternion.Euler(0,0,Mathf.Sin(Time.time*.8f+i)*1.2f);
            }
        }
    }
}
