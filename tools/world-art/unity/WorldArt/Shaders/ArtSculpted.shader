// Painted and sculpted things. Each has its own painted texture and a second one for bumps (red, green), shine (blue) and glow (alpha).
// _Variant: 1 shiny, 2 golden, 3 giant, 4 tiny, 5 ancient, 6 stone (for statues).
Shader "World Art/Sculpted"
{
    Properties { _MainTex ("Colour", 2D) = "white" {} _Maps ("Bumps, shine, glow", 2D) = "gray" {} _Bump ("Bump strength", Range(0,2)) = 1 _Glow ("Glow", Range(0,4)) = 1.3 _Lamp ("Lantern light", Range(0,3)) = 1.1 _Fuzz ("Soft edge light", Range(0,1)) = 0.22 _Variant ("Variant", Float) = 0 _Detail ("Close-up grain", Range(0,1)) = 0 [NoScaleOffset] _Grain ("Materials", 2DArray) = "" {} [NoScaleOffset] _Bumps ("Material bumps", 2DArray) = "" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf BlinnPhong fullforwardshadows addshadow vertex:vert
        #pragma multi_compile_instancing
        #pragma target 3.5
        UNITY_DECLARE_TEX2DARRAY(_Grain); UNITY_DECLARE_TEX2DARRAY(_Bumps); half _Detail;
        sampler2D _MainTex, _Maps; half _Bump, _Glow, _Lamp, _Fuzz, _Variant; float _UdonNight; float4 _UdonLanterns[24];
        struct Input { float2 uv_MainTex; float3 viewDir; half up; half lamp; float4 det; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); half lamp = 0; o.det = float4(_Variant > 5.5 ? v.vertex.xyz : v.texcoord1.xyz, distance(mul(unity_ObjectToWorld, v.vertex).xyz, _WorldSpaceCameraPos)); o.up = UnityObjectToWorldNormal(v.normal).y;
            if (_UdonNight > 0.01)
            {
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz, n = UnityObjectToWorldNormal(v.normal);
                for (int i = 0; i < 24; i++) { float3 d = _UdonLanterns[i].xyz - w; float reach = max(_UdonLanterns[i].w, 0.01); float far = length(d) / reach; half fade = saturate(1 - far); lamp += fade * fade * (0.35 + 0.65 * saturate(dot(n, d) / (far * reach + 0.01))); }
            }
            o.lamp = min(lamp, 1.2) * _UdonNight * _Lamp;
        }
        float Cube (float3 q) { q = frac(q * 0.3183 + 0.1); q *= 17; return frac(q.x * q.y * q.z * (q.x + q.y + q.z)); }
        float Cloud (float3 q) { float3 k = floor(q), f = frac(q); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(Cube(k), Cube(k + float3(1, 0, 0)), f.x), lerp(Cube(k + float3(0, 1, 0)), Cube(k + float3(1, 1, 0)), f.x), f.y), lerp(lerp(Cube(k + float3(0, 0, 1)), Cube(k + float3(1, 0, 1)), f.x), lerp(Cube(k + float3(0, 1, 1)), Cube(k + 1), f.x), f.y), f.z); }
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed3 c = tex2D(_MainTex, IN.uv_MainTex).rgb; half4 m = tex2D(_Maps, IN.uv_MainTex); half shine = m.b, glow = m.a;
            half3 n; n.xy = (m.rg * 2 - 1) * _Bump; n.z = sqrt(saturate(1 - dot(n.xy, n.xy))); 
            // up close, the grain of whatever it is made of, laid over its own painting
            half near = _Detail * saturate(1.25 - IN.det.w / 7.5) * step(0.05, 1 - glow); UNITY_BRANCH if (near > 0.01) { float3 at = float3(IN.det.xy, round(IN.det.z)); half3 g = UNITY_SAMPLE_TEX2DARRAY(_Grain, at).rgb * 2, b = UNITY_SAMPLE_TEX2DARRAY(_Bumps, at).rgb; half gl = clamp(dot(g, half3(0.3, 0.5, 0.2)), 0.45, 1.6); c *= lerp(1, gl * gl, near * 0.55); n.xy = clamp(n.xy + (b.rg * 2 - 1) * near * 0.7, -0.95, 0.95); n.z = sqrt(saturate(1 - dot(n.xy, n.xy))); }
            o.Normal = n;
            half rim = 1 - saturate(dot(normalize(IN.viewDir), n)); half lum = dot(c, half3(0.3, 0.55, 0.15)); half3 extra = 0;
            if (_Variant > 0.5 && _Variant < 1.5) { half3 a = 0.55 + 0.45 * cos(6.28 * (rim * 1.1 + lum * 0.8 + _Time.y * 0.12 + half3(0, 0.33, 0.67))); c = lerp(c.brg, a, 0.38); extra = a * (0.10 + rim * rim * 0.75); shine = 0.9; }
            else if (_Variant > 1.5 && _Variant < 2.5) { c = lerp(half3(0.42, 0.20, 0.03), half3(1.0, 0.80, 0.28), saturate(lum * 1.35 + 0.1)); extra = half3(1.0, 0.62, 0.16) * (0.10 + rim * rim * 0.6); shine = 0.93; }
            else if (_Variant > 3.5 && _Variant < 4.5) c = lerp(c, half3(1, 1, 1), 0.22);
            else if (_Variant > 5.5) { half v = Cloud(IN.det.xyz * 9) * 0.6 + Cloud(IN.det.xyz * 27) * 0.4, v2 = Cloud(IN.det.xyz * 3.1 + 7); c = lerp(half3(0.13, 0.135, 0.14), half3(0.46, 0.46, 0.43), saturate(sqrt(lum) * 0.55 + 0.16 + (v - 0.5) * 0.8 + (v2 - 0.5) * 0.5)); half moss = saturate(IN.up * 1.5 - 0.95 + (v2 - 0.5) * 1.6); c = lerp(c, half3(0.24, 0.31, 0.13), moss * 0.6); n.xy *= 0.6; n.z = sqrt(1 - dot(n.xy, n.xy)); o.Normal = n; shine = 0.12; glow = 0; }
            else if (_Variant > 4.5) { half v = tex2D(_Maps, IN.uv_MainTex * 3.1).r; c = lerp(half3(0.20, 0.17, 0.13), half3(0.66, 0.60, 0.46), saturate(lum + (v - 0.5))); extra = half3(0.25, 0.75, 0.62) * smoothstep(0.62, 0.7, v) * 0.5; shine = 0.15; }
            o.Albedo = c * (1 - glow * 0.8); o.Specular = lerp(0.05, 0.9, shine); o.Gloss = shine * shine * 0.9;
            o.Emission = c * (glow * _Glow * lerp(0.7, 1, _UdonNight) + IN.lamp * half3(1.0, 0.68, 0.36)) + extra + c * pow(rim, 3) * _Fuzz * lerp(1, 0.35, _UdonNight);
        }
        ENDCG
    }
    FallBack "Mobile/VertexLit"
}
