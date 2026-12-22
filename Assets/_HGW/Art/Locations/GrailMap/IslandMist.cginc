#ifndef HGW_ISLAND_MIST
#define HGW_ISLAND_MIST
sampler2D _CloudTex;

// Intersect the orthographic camera ray with three altitudes. The background
// and the lower columns sample the same moving banks, even while orbiting.
half3 IslandClouds(float3 p, out half veil)
{
    float3 eye = UNITY_MATRIX_V[2].xyz;
    if (unity_OrthoParams.w < .5) eye = normalize(_WorldSpaceCameraPos - p);
    float2 slope = eye.xz / max(.28, eye.y);
    float2 anchor = p.xz - p.y * slope;
    float2 wind = float2(.094, -.031) * _Time.y;

    // Mirror Z so baked bright edges face the sun in the northwest.
    float2 low = (anchor - 4.1 * slope - .60 * wind) / float2(14,-14);
    float2 mid = (anchor - 2.2 * slope - wind) / float2(8.5,-8.5) + float2(.32,.12);
    float2 high = (anchor - .87 * slope - 1.32 * wind) / float2(5.1,-5.1) + .67;
    half valley = tex2D(_CloudTex,low).r;
    half crest = tex2D(_CloudTex,mid).r;
    half silk = tex2D(_CloudTex,high).r;
    half bank = smoothstep(.53,.93,crest);
    veil = smoothstep(.60,.96,silk);
    half relief = lerp(valley, crest, .66 * bank);
    half3 shade = half3(.285,.375,.49);
    half3 sunlit = half3(.944,.941,.94);
    half3 sky = lerp(shade, sunlit, smoothstep(.46,1.11,relief));
    return lerp(sky, half3(.90,.933,.968), .20 * veil);
}
#endif
