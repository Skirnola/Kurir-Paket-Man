Shader "KotaKurir/City Backdrop Fog"
{
 Properties
 {
  _BaseMap("Facade Texture",2D)="white"{}
  _BaseColor("Facade Color",Color)=(1,1,1,1)
  _BorderFogColor("Border Fog Color",Color)=(0.725,0.812,0.816,1)
  _BorderFogStart("Border Fog Start",Float)=380
  _BorderFogEnd("Border Fog End",Float)=1100
  _MinimumFog("Minimum Border Haze",Range(0,1))=0
  _LightingColor("Time of Day Lighting",Color)=(1,1,1,1)
 }
 SubShader
 {
  Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
  Pass
  {
   Name "CityBackdrop"
   Tags { "LightMode"="UniversalForward" }
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _BorderFogColor;
    float _BorderFogStart;
    float _BorderFogEnd;
    half _MinimumFog;
    half4 _LightingColor;
   CBUFFER_END
   struct Attributes { float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0; };
   struct Varyings { float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2; };
   Varyings Vert(Attributes v)
   {
    Varyings o;o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);
    o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.uv=TRANSFORM_TEX(v.uv,_BaseMap);return o;
   }
   half4 Frag(Varyings i):SV_Target
   {
    half3 color=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
    half diffuse=0.58h+0.42h*saturate(dot(normalize(i.normalWS),normalize(half3(.35,.85,-.3))));
    color*=diffuse*_LightingColor.rgb;
    float fogFactor=ComputeFogFactor(TransformWorldToHClip(i.positionWS).z);
    color=MixFog(color,fogFactor);
    float borderDistance=max(abs(i.positionWS.x),abs(i.positionWS.z));
    float borderFog=smoothstep(_BorderFogStart,_BorderFogEnd,borderDistance);
    borderFog=lerp(_MinimumFog,1.0,borderFog);
    return half4(lerp(color,_BorderFogColor.rgb,borderFog),1);
   }
   ENDHLSL
  }
 }
}
