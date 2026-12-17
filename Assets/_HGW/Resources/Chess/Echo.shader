Shader "HGW/Chess/Echo" {
 Properties {
  [PerRendererData] _MainTex ("Portrait",2D)="white"{}
  _Crop ("Atlas UV",Vector)=(0,0,1,1)
  _Key ("Paper background",Float)=0
 }
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct ui { float4 pos:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   struct vary { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   sampler2D _MainTex;
   float4 _Crop;
   float _Key;
   vary vert(ui v) {
    vary o;
    o.pos=UnityObjectToClipPos(v.pos); o.color=v.color; o.uv=v.uv;
    return o;
   }
   fixed4 frag(vary i):SV_Target {
    float2 uv=i.uv;
    float4 p=tex2D(_MainTex,uv*_Crop.zw+_Crop.xy);
    float lum=dot(p.rgb,float3(.29,.59,.12));
    float fade=smoothstep(.0,.34,uv.y)*smoothstep(0,.07,1-uv.y)*smoothstep(0,.14,min(uv.x,1-uv.x));
    float paper=1-smoothstep(.63,.94,lum);
    float mask=lerp(1,paper,_Key*smoothstep(.12,.4,length((uv-float2(.5,.69))*float2(.9,.78))));
    float sheen=.025*sin(uv.y*362)+.12*pow(saturate(cos(uv.y*6-_Time.y*3)),24);
    float3 c=lerp(p.rgb,i.color.rgb*(.24+lum),.35)+sheen*i.color.rgb;
    return float4(c,fade*i.color.a*p.a*mask);
   }
   ENDCG
  }
 }
}
