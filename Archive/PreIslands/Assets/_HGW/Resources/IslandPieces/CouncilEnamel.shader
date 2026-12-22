Shader "HGW/CouncilEnamel"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            struct Pixel {
                float4 pos:SV_POSITION;
                float3 n:TEXCOORD0;
                float3 world:TEXCOORD1;
                float4 c:COLOR;
                SHADOW_COORDS(2)
            };
            Pixel vert(appdata_full v)
            {
                Pixel o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.n=UnityObjectToWorldNormal(v.normal);
                o.c=v.color;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_SHADOW(o)
                return o;
            }
            float4 frag(Pixel i):SV_Target
            {
                float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.world);
                float3 l=normalize(_WorldSpaceLightPos0.xyz);
                float rim=pow(1-saturate(dot(v,n)),3);
                float ndl=dot(n,l);
                float metal=step(.4,i.c.a);
                float band=.38*smoothstep(-.21,.08,ndl)+.21*saturate(ndl);
                float spec=pow(saturate(dot(n,normalize(l+v))),lerp(18,48,metal));
                float3 base=i.c.rgb;
                float3 paint=base*(float3(.51,.55,.66)+band*_LightColor0.rgb*SHADOW_ATTENUATION(i)*1.32);
                paint+=float3(.55,.74,1)*rim*(.12+.27*metal);
                paint+=(.08+metal*.63)*spec;
                return float4(lerp(paint,base*1.3+.135,step(.89,i.c.a)),1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}