Shader "HGW/TitleSky"
{
    Properties { _MainTex("Clouds",2D)="white"{} }
    SubShader {
        Tags { "Queue"="Background" }
        Pass {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v) {
                v2f o;
                o.pos=float4(v.vertex.xy*2,0,1);
                o.uv=v.vertex.xy;
                return o;
            }
            float strokeMask(float r,float w) { return 1-smoothstep(w,w+1.3,abs(r)*_ScreenParams.y); }
            float4 frag(v2f i):SV_Target {
                float aspect=_ScreenParams.x/_ScreenParams.y;
                float2 p=i.uv*float2(aspect,1);
                float2 center=float2(.38*min(1,aspect*.5625),.049);
                float2 q=p-center;
                float r=length(q);
                float3 cloud=tex2D(_MainTex,p*.79+float2(_Time.y*.009,.15)).rgb;
                float3 foreground=tex2D(_MainTex,p*1.44+float2(-_Time.y*.014,.62)).rgb;
                float3 sky=lerp(float3(.99,.958,.87),float3(.32,.46,.61),smoothstep(-.13,.56,p.y));
                sky=lerp(sky,cloud,.27);
                sky+=float3(.29,.25,.18)*saturate(1-r*2.5);
                sky=lerp(sky,foreground,smoothstep(.08,.45,-p.y)*.78);
                sky=lerp(sky,float3(.97,.965,.932),smoothstep(.1,-.72,p.x)*.91);
                float theta=atan2(q.y,q.x);
                float lines=strokeMask(r-.332,.55)+strokeMask(r-.317,.05)+strokeMask(r-.25,.12);
                lines+=strokeMask(r-.324,.25)*step(.65,cos(12*theta));
                lines+=strokeMask(r-.331,3)*step(.9993,cos(8*theta));
                sky=lerp(sky,float3(.70,.52,.31),saturate(lines)*.59);
                float2 s=float2(theta*36,r*57);
                float spark=frac(sin(dot(floor(s),float2(29.2,13.71)))*43758.54);
                sky+=step(.95,spark)*strokeMask(length(frac(s)-.5)*.016,.45)*(.45+.38*sin(_Time.y+spark*147));
                return float4(sky,1);
            }
            ENDCG
        }
    }
}
