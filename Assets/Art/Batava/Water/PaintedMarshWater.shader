Shader "Aterna/Painted Marsh Water"
{
 Properties { _MainTex("Painted depth",2D)="white"{} _Flow("Flow",Float)=0 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex; float _Flow;
   struct a { float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.uv.x+=_Flow;o.color=i.color;return o;}
   fixed4 frag(v i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv);return c*i.color;}
   ENDCG
  }
 }
}
