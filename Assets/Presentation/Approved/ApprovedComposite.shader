Shader "SnowSense/Approved browser composite"
{
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline"}
  Cull Off ZWrite Off ZTest Always
  Pass{
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   TEXTURE2D_X(_ApprovedUiTexture);
   half4 Frag(Varyings i):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);float4 scene=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);float4 ui=SAMPLE_TEXTURE2D_X(_ApprovedUiTexture,sampler_LinearClamp,i.texcoord);return float4(SRGBToLinear(ui.rgb+LinearToSRGB(scene.rgb)*(1-ui.a)),scene.a);}
   ENDHLSL
  }
 }
}
