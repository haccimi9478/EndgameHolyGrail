Shader "HGW/Chess/LightField"
{
 Properties { _Mode("Range, target, move, warning, focus",Float)=0 }
 SubShader
 {
  Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Cull Off ZWrite Off
  Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Mode;
   struct vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   vary vert(appdata_base v) {
    vary o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=(v.texcoord.xy-.5)*1.18;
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
     // Airy pool with four bright angled tips. There is no solid tile fill.
     float d=m-.411;
     float corners=smoothstep(.12,.37,s);
     float plume=fall(d,.106)*(.3+.18*pulse)*(.44+.56*corners);
     float rim=fall(d,aa+.009)*(.23+.72*corners);
     float glint=fall(s-.31+.08*sin(_Time.y*2.3),.06)*fall(d,.04);
     float shade=fall(d+.045,.029)*.21*corners;
     alpha=plume*.80+rim*.86+glint*.24+shade;
     col=lerp(float3(1,1,1),float3(.12,.17,.23),shade/max(.001,alpha));
    }
    else if (_Mode<1.5)
    {
     float d=radial-.388-.016*pulse;
     float halo=fall(d,.098)*(.63+.24*pulse);
     float ring=fall(d,aa+.015);
     float ang=atan2(i.uv.y,i.uv.x);
     float sweep=pow(saturate(cos(ang*2-_Time.y*3.3)),5);
     float arc=fall(radial-.47,aa+.008)*sweep;
     float spark=fall(abs(m-.458)+s*.64,.043);
     float shade=fall(d-.048,.023)*.46;
     alpha=halo+ring+arc+spark+shade;
     col=lerp(float3(1,1,1),float3(.1,.15,.21),shade/max(.001,alpha));
    }
    else if (_Mode<2.5)
    {
     col=float3(.0,.85,.87);
     alpha=fall(radial-.086,aa+.012)+.45*fall(radial,.10);
     if (radial<.067) {col=float3(.018,.27,.33);alpha=.93;}
    }
    else if (_Mode<3.5)
    {
     col=float3(.93,.24,.28);
     alpha=(fall(m-.46,.008+aa)+fall(m-.455,.042)*.36)*smoothstep(.20,.35,s);
    }
    else
    {
     col=float3(.98,.64,.15);
     alpha=fall(radial-.362,.024+aa)+.3*fall(radial-.36,.068);
    }
    return float4(col,saturate(alpha)*(1-smoothstep(.51,.585,m)));
   }
   ENDCG
  }
 }
}
