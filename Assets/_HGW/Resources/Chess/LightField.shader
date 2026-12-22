Shader "HGW/Chess/LightField"
{
 Properties { _Mode("Range, target, move, warning, focus, contact",Float)=0 }
 SubShader
 {
  // Each projected contact shadow needs its own object-to-world matrix.
  Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
  Cull Off ZWrite Off
  Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Mode;
   struct vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float contact:TEXCOORD1;};
   vary vert(appdata_base v) {
    vary o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=(v.texcoord.xy-.5)*1.18;
    o.contact=1;
    if (_Mode>4.5)
    {
     // Project onto the board even when the piece leans or jumps.
     float3 centre=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
     o.contact=saturate(1.0-centre.y*.83);
     o.pos=UnityWorldToClipPos(float3(centre.x+o.uv.x,.014,centre.z+o.uv.y));
    }
    return o;
   }
   float fall(float d,float w) {return exp2(-d*d/(w*w));}
   fixed4 frag(vary i):SV_Target {
    float2 a=abs(i.uv);
    float m=max(a.x,a.y),s=min(a.x,a.y);
    float radial=length(a);
    float pulse=.5+.5*sin(_Time.y*3.1);
    float aa=max(.008,fwidth(m)*.67);
    float3 col=1;
    float alpha=0;
    if (_Mode<.5)
    {
     // A dark keyline backs the white light on pale stone.
     float d=m-.409;
     float corners=smoothstep(.19,.30,s);
     float rim=(1-smoothstep(.009,.012+aa,abs(d)))*(.24+.76*corners);
     float ink=(1-smoothstep(.029,.035+aa,abs(d)))*(.23+.65*corners);
     float glow=fall(d,.094)*(.38+.26*pulse)*(.32+.68*corners);
     col=lerp(float3(.048,.066,.10),float3(1,1,.975),max(rim,glow*(1-ink)));
     alpha=max(ink,glow)+rim;
    }
    else if (_Mode<1.5)
    {
     float d=radial-.369-.013*pulse;
     float diamond=abs(m-.465+.018*pulse)+s*.74;
     float dist=min(abs(d)-.016,diamond-.054);
     float rim=1-smoothstep(0,aa,dist);
     float ink=1-smoothstep(.024,.029+aa,dist);
     float halo=fall(d,.118)*(.51+.25*pulse);
     float sweep=pow(saturate(cos(atan2(i.uv.y,i.uv.x)*2-_Time.y*2.4)),6);
     float arc=fall(radial-.476,aa+.012)*sweep;
     col=lerp(float3(1,1,.98),float3(.028,.044,.074),ink*(1-rim));
     alpha=max(ink*.93,halo)+arc+rim;
    }
    else if (_Mode<2.5)
    {
     float d=(m+s)*.7071;
     float edge=1-smoothstep(.104,.107+aa,d);
     float pearl=1-smoothstep(.061,.064+aa,d);
     col=lerp(float3(1,1,.97),float3(.058,.074,.098),edge*(1-pearl));
     alpha=edge+.48*fall(radial,.176);
    }
    else if (_Mode<3.5)
    {
     // Dark corner notches with a fine light edge remain visible on both stones.
     float cut=fall(m-.452,.015+aa);
     float lip=fall(m-.481,.006+aa);
     col=lerp(float3(.085,.09,.11),float3(.91,.91,.89),lip/max(.001,cut+lip));
     alpha=(cut+lip)*smoothstep(.21,.35,s);
    }
    else if (_Mode<4.5)
    {
     float edge=fall(radial-.388,.012+aa);
     float white=fall(radial-.352,.018+aa);
     col=lerp(float3(.99,.99,.97),float3(.127,.13,.15),edge/max(.001,edge+white));
     alpha=edge+white+.27*fall(radial-.36,.065);
    }
    else
    {
     float2 cast=i.uv-float2(-.11,.16);
     col=float3(.066,.079,.127);
     alpha=i.contact*(.62*fall(radial,.266)+.33*fall(length(cast),.27));
    }
    return float4(col,saturate(alpha)*(1-smoothstep(.51,.585,m)));
   }
   ENDCG
  }
 }
}
