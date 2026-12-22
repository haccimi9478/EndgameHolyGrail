Shader "HGW/TideCourt/Impasto"
{
    Properties
    {
        _MainTex ("Porcelain and stone", 2D) = "white" {}
        _CloudTex ("Cloud bank", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex;
            sampler2D _CloudTex;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 n : TEXCOORD1;
                SHADOW_COORDS(2)
                float3 world : TEXCOORD3;
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_SHADOW(o)
                return o;
            }

            // Intersect each sightline with the same altitude layers on the rock
            // and the cloud deck. Fog stays continuous at every cliff silhouette.
            half3 cloudscape(float3 p, half3 rock)
            {
                float depth = -p.y;
                float2 slope = (p.xz - _WorldSpaceCameraPos.xz) / max(.1,_WorldSpaceCameraPos.y - p.y);
                float2 origin = p.xz - depth * slope;
                float t = _Time.y;
                float2 farUV = (origin + 8.5 * slope) / 24 + .5 - t * float2(.0031,.0007);
                float2 midUV = (origin + 4.4 * slope) / 18 + .18 - t * float2(.007,.003);
                float2 nearUV = (origin + 1.85 * slope) / 14 - t * float2(.012,-.001);
                half3 bank = tex2D(_CloudTex,farUV).rgb;
                half3 billow = tex2D(_CloudTex,midUV).rgb;
                half veil = tex2D(_CloudTex,nearUV).r;
                half3 mist = lerp(rock, bank, smoothstep(1.1,8.1,depth));
                half density = smoothstep(.52,.93,billow.r);
                mist = lerp(mist, billow, .74 * density * smoothstep(1.35,5.3,depth));
                half wisps = smoothstep(.64,.98,veil) * smoothstep(.48,3.1,depth);
                return lerp(mist, half3(.93,.96,1), .38 * wisps);
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 clay = tex2D(_MainTex,i.uv).rgb;
                half3 n = normalize(i.n);
                half incidence = saturate(dot(n,normalize(_WorldSpaceLightPos0.xyz)));
                half light = .51 + .18 * saturate(n.y) + .39 * incidence;
                half3 tint = lerp(half3(.65,.69,.77),half3(1,1,1),SHADOW_ATTENUATION(i));
                half3 paint = clay * light * tint;
                if (i.world.y < -.48)
                    paint = cloudscape(i.world,paint);
                return half4(paint,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback "Diffuse"
}
