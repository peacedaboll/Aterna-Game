Shader "Aterna/Painted Water Surface"
{
 Properties { _MainTex("Painted waves",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) _Rect("Sprite UV rect",Vector)=(0,0,1,1) }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;float4 _Rect;fixed4 _Color;
 struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
 struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;};
 v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;return o;}
 fixed4 frag(v i):SV_Target {fixed4 t=tex2D(_MainTex,_Rect.xy+i.uv*_Rect.zw)*_Color;t.a*=smoothstep(0,.3,i.uv.y)*smoothstep(0,.18,1-i.uv.y)*smoothstep(0,.06,i.uv.x)*smoothstep(0,.06,1-i.uv.x);return t;}
 ENDCG
 }
 }
}
