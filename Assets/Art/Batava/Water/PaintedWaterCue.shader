Shader "Aterna/Painted Water Cue"
{
 Properties { [PerRendererData]_MainTex("Painted ripple",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) [HideInInspector]_RendererColor("RendererColor",Color)=(1,1,1,1) [HideInInspector]_Flip("Flip",Vector)=(1,1,1,1) }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex SpriteVert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnitySprites.cginc"
   fixed4 frag(v2f i):SV_Target {fixed4 t=SampleSpriteTexture(i.texcoord);return fixed4(i.color.rgb*(.8+.2*t.g),t.a*i.color.a);}
   ENDCG
  }
 }
}
