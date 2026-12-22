Shader "HGW/Island Clouds"
{
    Properties
    {
        [NoScaleOffset] _CloudTex ("Cloud bank", 2D) = "white" {}
        _Shadow ("Shadow on clouds", Range(0,1)) = .35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "IslandMist.cginc"

            half _Shadow;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                SHADOW_COORDS(1)
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half veil;
                half3 cloud = IslandClouds(i.world, veil);
                half occlusion = _Shadow * (1 - SHADOW_ATTENUATION(i)) * (1 - .55 * veil);
                return half4(cloud * (1 - occlusion * half3(1,.81,.55)), 1);
            }
            ENDCG
        }
        // The built-in renderer needs a depth pass to resolve screen-space shadows.
        // The scene renderer receives sunlight without casting a shadow of its own.
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
