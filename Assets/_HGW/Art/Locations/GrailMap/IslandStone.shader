Shader "HGW/Island Stone"
{
    Properties
    {
        _Color ("Stone tint", Color) = (1,1,1,1)
        _MainTex ("Stone channels (linear)", 2D) = "white" {}
        [NoScaleOffset] _CloudTex ("Cloud bank", 2D) = "white" {}
        _Density ("Tiles per metre", Float) = .33
        _Relief ("Surface relief", Range(0,2)) = .5
        _Detail ("Contrast", Range(0,2)) = 1
        [Toggle(REEF)] _Reef ("Reef rock", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #pragma shader_feature_local _ REEF
        #include "IslandMist.cginc"
        sampler2D _MainTex;
        half4 _Color;
        float _Density, _Relief, _Detail;
        struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = WorldNormalVector(IN,float3(0,0,1));
            float3 w = n*n;
            w *= w;
            w /= max(.001,w.x+w.y+w.z);
            // Distance to the nearest edge of the pointy hexagonal lattice.
            float2 uv = IN.worldPos.xz + float2(1.5,0);
            float2 period = float2(1,1.7320508);
            float2 a = (frac(uv/period+.5)-.5)*period;
            float2 b = (frac(uv/period)-.5)*period;
            float2 local = dot(a,a)<dot(b,b)?a:b;
            float2 d = abs(local);
            float2 center = uv-local;
            float3 p = IN.worldPos * _Density;
            #ifndef REEF
                // Offset each cut slab while keeping adjacent faces registered.
                p += frac(float3(center.xyx)*float3(.347,.639,.734)+center.yxy*.318);
            #endif
            half4 x = tex2D(_MainTex,p.zy);
            half4 y = tex2D(_MainTex,p.xz);
            half4 z = tex2D(_MainTex,p.xy);
            half4 t = x*w.x+y*w.y+z*w.z;
            half3 grad;
            #ifdef REEF
                grad = half3(0,x.a-.5,x.b-.5)*w.x + half3(y.b-.5,0,y.a-.5)*w.y + half3(z.b-.5,z.a-.5,0)*w.z;
                half value = .93 + (t.g-.59)*_Detail;
                o.Smoothness = .075;
            #else
                half value = 1 - (1-t.r)*_Detail;
                o.Smoothness = .38*t.r;
                grad = half3(t.g-.6,0,t.b-.5);
            #endif
            half3 tangent = WorldNormalVector(IN,float3(1,0,0));
            half3 bitangent = WorldNormalVector(IN,float3(0,1,0));
            o.Normal = normalize(half3(dot(grad,tangent)*_Relief,dot(grad,bitangent)*_Relief,1));

            float edge = max(d.x, dot(d,float2(.5,.8660254)));
            half seam = smoothstep(.415,.5,edge)*saturate(n.y);
            half depth = saturate((.38-IN.worldPos.y)*.65);
            o.Albedo = _Color.rgb * max(.24,value) * (1-.115*seam) * (1-.22*depth*(1-saturate(n.y)));
            // Leave walkable tops and their shadows readable on the lowest islands.
            if (IN.worldPos.y < -.38)
            {
                half veil;
                half3 clouds = IslandClouds(IN.worldPos,veil);
                half fog = smoothstep(.75 - .37*veil, 1.23, -IN.worldPos.y);
                fog *= 1 - .88*saturate(n.y);
                o.Albedo *= 1 - fog;
                // The mist at leeward feet meets the shadow on the cloud deck.
                half shade = smoothstep(-.12,.22,dot(n,_WorldSpaceLightPos0.xyz));
                half3 tint = lerp(half3(.81,.85,.9), half3(.99,1,1), shade);
                o.Emission = clouds * fog * lerp(tint,1,.5*veil);
            }
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
