Shader "HGW/Chess/CombatLight"
{
    Properties {
        _Tint("Tint",Color)=(1,1,1,1)
        _Phase("Phase",Float)=0
        _Shape("Shape",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent+8" "IgnoreProjector"="True" "RenderType"="Transparent"}
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy*2-1;
                return o;
            }
            float4 _Tint;
            float _Phase,_Shape;
            float glow(float x,float w) { return exp2(-x*x/(w*w)); }
            fixed4 frag(v2f i):SV_Target
            {
                float t=_Phase;
                float2 p=i.uv;
                float r=length(p);
                float a=atan2(p.y,p.x+.00001);
                float aa=max(.012,fwidth(r)*.7);
                float fade=1-smoothstep(.32,1,t);
                float core=0, haze=0;
                if(_Shape<.5) // expanding shockwave
                {
                    float d=r-lerp(.13,.9,1-pow(1-t,3));
                    core=glow(d,aa+.021*(1-t));
                    haze=glow(d,.14)*.65+glow(d+.13,aa)*.42;
                }
                else if(_Shape<1.5) // fractured star
                {
                    float rays=pow(abs(cos(5*a+.55)),18)*(.75+.22*sin(3*a));
                    float d=r-.7*t;
                    core=glow(r,.22*(1-t)+.02)+glow(min(abs(p.x),abs(p.y)),aa)*glow(r,.52)*(1-t);
                    haze=glow(r,.46)*.72+glow(d,.25)*rays*1.7;
                }
                else if(_Shape<2.5) // traveling crescent
                {
                    float sweep=abs(a-lerp(-1.62,1.55,smoothstep(0,.85,t)));
                    float k=saturate(1-sweep/1.85);
                    float d=r-(.61+.185*t);
                    core=glow(d,aa+.075*k*k)*k*1.7;
                    haze=(glow(d,.17)+glow(d+.17,aa)*.8)*k;
                }
                else if(_Shape<3.5) // tracer
                {
                    float x=p.x*.5+.5;
                    float head=saturate(t*1.28);
                    float tail=saturate((t-.15)*1.3);
                    float mask=smoothstep(tail-.06,tail+.05,x)*(1-smoothstep(head,head+.08,x));
                    float width=saturate(1-abs(head-x)*2.8);
                    core=mask*glow(p.y,.04+.11*width)+glow(length(float2((x-head)*10,p.y)),.33);
                    haze=mask*glow(p.y,.46)*.9;
                    fade=1-smoothstep(.78,1,t);
                }
                else if(_Shape<5.5) // lightning or sustained beam
                {
                    float x=p.x*.5+.5;
                    float y=p.y;
                    if(_Shape<4.5)
                    {
                        float v=floor(t*9);
                        y+=sin(x*3.14159)*(.29*sin(x*31+v)+.21*sin(x*71-v*2)+.1*sin(x*133+v));
                    }
                    core=glow(y,.09+.065*(1-t));
                    haze=glow(y,.38)*.86+glow(abs(y)-.5,aa)*.46;
                    fade*=smoothstep(-.04,.08,1-abs(p.x));
                }
                else if(_Shape<6.5) // rotating seal with orbiting ticks
                {
                    float k=a+t*1.38;
                    float hex=r*cos(fmod(a+6.80678,1.047198)-.523599);
                    core=glow(r-.82,aa)+glow(hex-.59,aa)*.9;
                    core+=glow(r-.91,.042)*pow(abs(cos(k*12)),12);
                    haze=.56*glow(r-.75,.17)+.48*glow(r,.58)+glow(r-.45,aa)*saturate(cos(3*k));
                }
                else if(_Shape<7.5) // faceted ward
                {
                    float d=r*cos(fmod(a+6.80678,1.047198)-.523599)-.78;
                    core=glow(d,.026+aa)+glow(d+.11,aa)*.65;
                    haze=glow(d,.24)*.9+.24*saturate(-d*6)+glow(abs(p.x)+abs(p.y)*.6-.24,aa);
                }
                else // gathering charge
                {
                    float spokes=pow(saturate(cos(a*7+t*3)),10);
                    core=glow(r,.08+.16*t)+spokes*glow(r-(1-t)*.72,.2);
                    haze=.75*glow(r,.43)+glow(r-(1-t)*.86,aa);
                    fade=1-smoothstep(.75,1,t);
                }
                float clipEdge=1-smoothstep(.94,1,max(abs(p.x),abs(p.y)));
                float3 rgb=lerp(_Tint.rgb,1,saturate(core*.93));
                return float4(rgb,saturate(core+haze)*fade*clipEdge*_Tint.a);
            }
            ENDCG
        }
    }
}
