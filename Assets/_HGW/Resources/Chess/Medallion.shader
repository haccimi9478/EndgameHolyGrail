Shader "HGW/Chess/Medallion"
{
    Properties { [PerRendererData] _MainTex ("Piece icons",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct ui { float4 pos:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct vary { float4 pos:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            sampler2D _MainTex;
            vary vert(ui v)
            {
                vary o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            fixed4 frag(vary i):SV_Target
            {
                float2 p=i.color.xy*2-1;
                float r=length(p);
                float aa=max(.002,fwidth(r)*.52);
                float flags=round(i.color.b*3);
                float ally=step(2,flags);
                float focus=flags-2*ally;
                float3 ink=float3(.102,.11,.13);
                float3 ivory=float3(.985,.977,.95);
                float3 graphite=float3(.38,.39,.41);
                float3 rim=lerp(graphite,ivory,ally);
                float4 source=tex2D(_MainTex,i.uv);
                float3 stone=lerp(float3(.86,.855,.835),float3(.29,.30,.32),ally);
                stone+=.08*p.y-.065*r*r;
                float2 shadow=float2(p.x*2.7,(p.y+.57)*12);
                stone*=1-.52*exp2(-dot(shadow,shadow));
                float3 col=lerp(stone,source.rgb,source.a);
                col=lerp(col,ink,smoothstep(.765-aa,.765+aa,r));
                col=lerp(col,rim,smoothstep(.798-aa,.798+aa,r));
                col=lerp(col,ink,smoothstep(.875-aa,.875+aa,r));
                float edge=1-smoothstep(.021-aa,.021+aa,abs(r-.919));
                col=lerp(col,ivory,edge*max(.48*(1-ally),focus));
                float diamond=abs(p.x)+abs(abs(p.y)-.894);
                col=lerp(col,ivory,focus*(1-smoothstep(.081-aa,.081+aa,diamond)));
                return float4(col,i.color.a*(1-smoothstep(.969-aa,.969+aa,r)));
            }
            ENDCG
        }
    }
}
