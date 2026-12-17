Shader "HGW/Chess/Porcelain" {
 Properties {
  _Light ("Lit porcelain", Color) = (.935,.925,.907,1)
  _Shade ("Matte shadow", Color) = (.50,.53,.60,1)
  _Edge ("Ink", Color) = (.09,.085,.12,1)
  _Width ("Outline in pixels",Float) = 1.05
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Name "INK"
   Cull Front
   ZWrite Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Edge;
   float _Width;
   float4 vert(appdata_base v):SV_POSITION {
    float4 p=UnityObjectToClipPos(v.vertex);
    float2 n=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal)).xy;
    p.xy+=n*rsqrt(max(dot(n,n),.05))*2*_Width*p.w/_ScreenParams.xy;
    return p;
   }
   fixed4 frag():SV_Target {return _Edge;}
   ENDCG
  }
  Pass {
   Name "BISQUE"
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   float4 _Light, _Shade;
   struct vary {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 wp:TEXCOORD1; SHADOW_COORDS(2)};
   vary vert(appdata_base v) {
    vary o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;
    TRANSFER_SHADOW(o)
    return o;
   }
   fixed4 frag(vary i):SV_Target {
    float3 n=normalize(i.n);
    float d=dot(n,normalize(_WorldSpaceLightPos0.xyz));
    float soft=.56*saturate(.54+d*.57)+.44*smoothstep(.1,.24,d);
    float3 c=lerp(_Shade.rgb,_Light.rgb,soft*(.62+.38*SHADOW_ATTENUATION(i)));
    float rim=pow(1-saturate(dot(n,normalize(_WorldSpaceCameraPos.xyz-i.wp))),4);
    return float4(c*(.87+.13*n.y)+rim*float3(.09,.105,.13),1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
