Shader "HGW/CouncilSparks"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out {float4 pos:SV_POSITION; float4 color:COLOR;};
            Out vert(appdata_full v)
            {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.color=v.color;
                return o;
            }
            float4 frag(Out i):SV_Target {return i.color;}
            ENDCG
        }
    }
}