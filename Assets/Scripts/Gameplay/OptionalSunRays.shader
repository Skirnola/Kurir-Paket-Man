Shader "Boxman/OptionalSunRays" {
 Properties { _MainTex("Texture",2D)="white"{} _Strength("Strength",Float)=0 _Sun("Sun",Vector)=(.5,.5,0,0) }
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;};struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;};float4 _Sun;float _Strength;
 v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
 fixed4 frag(v2f i):SV_Target {float2 d=i.uv-_Sun.xy;d.x*=_ScreenParams.x/_ScreenParams.y;float r=length(d);float a=atan2(d.y,d.x);float rays=pow(saturate(sin(a*34+sin(a*9)*2)),7);float fade=saturate(1-r*.75)*smoothstep(.02,.09,r);return fixed4(1,.88,.58,rays*fade*_Strength*.18);}
 ENDCG }
 } }
