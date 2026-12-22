Shader "HGW/Chess/RangeMotes"
{
 SubShader
 {
  Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
  Cull Off ZWrite Off ZTest LEqual
  Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float fade:TEXCOORD1; };
   vary vert(appdata_base v)
   {
    vary o;
    float id=v.vertex.y;
    float offset=dot(v.vertex.xz,float2(.417,.239));
    float seed=frac(id*.618+offset);
    float life=frac(_Time.y*(.60+.27*seed)+id*.381+offset);
    float angle=id*.69813+life*.58+offset;
    float2 orbit=float2(cos(angle),sin(angle))*(.415+.068*seed);
    float3 centre=float3(v.vertex.x+orbit.x,.094+life*(.54+.36*seed),v.vertex.z+orbit.y);
    float4 view=mul(UNITY_MATRIX_V,float4(centre,1));
    o.uv=v.texcoord.xy;
    o.fade=smoothstep(0,.2,life)*(1-smoothstep(.49,1,life));
    view.xy+=o.uv*float2(.075,.131)*(.66+seed*.57)*(.5+.5*o.fade);
    o.pos=mul(UNITY_MATRIX_P,view);
    return o;
   }
   fixed4 frag(vary i):SV_Target
   {
    float2 a=abs(i.uv);
    float d=a.x+a.y;
    float core=1-smoothstep(.25,.52,d);
    float edge=1-smoothstep(.46,.72,d);
    float glow=saturate(1-length(a));
    return fixed4(lerp(float3(.16,.19,.23),float3(1,1,.96),saturate(1-edge+core*1.25)),
                  saturate(core+.69*edge+.49*glow)*i.fade);
   }
   ENDCG
  }
 }
}
