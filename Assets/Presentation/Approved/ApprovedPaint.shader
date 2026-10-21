Shader "SnowSense/Approved browser paint"
{
 Properties{[PerRendererData]_MainTex("Browser paint",2D)="white"{} [HideInInspector]_ApprovedAlphaOnly("Font atlas",Float)=0}
 SubShader{
  Tags{"Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Cull Off ZWrite Off ZTest Always
  Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha
  Pass{
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Attributes{float4 position:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Varyings{float4 position:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   float4x4 _ApprovedMvp[2];
   float _ApprovedAlphaOnly;
   Varyings vert(Attributes v){Varyings o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.position=mul(_ApprovedMvp[unity_StereoEyeIndex],float4(v.position.xyz,1));o.uv=v.uv;o.color=v.color;return o;}
   half4 frag(Varyings i):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);half4 sample=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);sample.rgb=lerp(sample.rgb,sample.aaa,_ApprovedAlphaOnly);sample.rgb*=i.color.rgb*i.color.a;sample.a*=i.color.a;return sample;}
   ENDHLSL
  }
 }
}
