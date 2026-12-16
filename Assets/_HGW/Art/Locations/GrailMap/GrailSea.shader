Shader "HGW/Grail Sea"
{
    Properties
    {
        _MainTex ("Sea texture", 2D) = "white" {}
        _Color ("Tint", Color) = (0.39,0.66,0.84,1)
        _Ripple ("Ripple strength", Range(0, 2)) = 1
        _Speed ("Drift speed", Range(0, 2)) = 1
        _Scale ("Ripple density", Range(0.4, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        float _Ripple, _Speed, _Scale;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
        };

        float hash21(float2 p)
        {
            float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
            q += dot(q, q.yzx + 33.33);
            return frac((q.x + q.y) * q.z);
        }

        // Smooth noise and its slope along the short axis of each wave.
        float2 swell(float2 p)
        {
            float2 cell = floor(p);
            float2 f = frac(p);
            float2 u = f * f * (3 - 2 * f);
            float a = lerp(hash21(cell), hash21(cell + float2(1,0)), u.x);
            float b = lerp(hash21(cell + float2(0,1)), hash21(cell + 1), u.x);
            return float2(lerp(a,b,u.y) - .5, (b-a) * 6 * f.y * (1-f.y));
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.worldPos.xz * _Scale;
            float t = _Time.y * _Speed;
            float2 broad = swell(p * float2(1.6,2.6) + t * float2(.09,-.17));
            float2 a = swell((p + broad.x * .12) * float2(5,10) + t * float2(.18,-.54));
            float2 b = swell(float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y) * float2(7,13)
                             + t * float2(-.26,.48) + .35*a.x);
            float fade = 1 - smoothstep(.35, 1.1, max(fwidth(p.x),fwidth(p.y))*13);
            float slope = (a.y + .65*b.y) * fade + .28*broad.y;
            float2 offset = float2(broad.x, a.x * fade) * (.0008 * _Ripple);
            half3 baseColor = tex2D(_MainTex, IN.uv_MainTex + offset).rgb * _Color.rgb;
            o.Albedo = baseColor * (1 + .14 * slope * _Ripple);
            o.Emission = half3(.002,.018,.031) + half3(.033,.058,.073) * pow(saturate(slope), 3) * _Ripple;
            o.Smoothness = .02;
            o.Metallic = 0;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
