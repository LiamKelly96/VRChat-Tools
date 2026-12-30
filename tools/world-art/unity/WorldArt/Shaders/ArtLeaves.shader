// Leaves, needles, grass and blossom: cut-out cards with soft round shading, moving in the breeze. Colour comes from the mesh.
Shader "World Art/Leaves"
{
    Properties { [NoScaleOffset] _MainTex ("Leaves (alpha cuts)", 2D) = "white" {} [NoScaleOffset] _Bumps ("Bumps", 2D) = "gray" {} _Cutoff ("Cut", Range(0,1)) = 0.45 _Lamp ("Lantern light", Range(0,3)) = 1.1 _Through ("Light through leaves", Range(0,1)) = 0.35 }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off AlphaToMask On
        CGPROGRAM
        #pragma surface surf Leaf fullforwardshadows addshadow vertex:vert
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex, _Bumps; half _Cutoff, _Lamp, _Through; float _UdonNight; float4 _UdonLanterns[24];
        struct Input { float2 uv_MainTex; fixed4 color : COLOR; half lamp; };
        half4 LightingLeaf (SurfaceOutput s, half3 l, half atten) { half d = dot(s.Normal, l); half3 lit = s.Albedo * _LightColor0.rgb * atten; return half4(lit * (saturate(d * 0.8 + 0.2) + saturate(-d) * _Through * half3(1.1, 1.1, 0.5)), s.Alpha); }
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); float3 q = mul(unity_ObjectToWorld, v.vertex).xyz;
            float3 off = float3(sin(_Time.y * 1.3 + q.x * 0.5 + q.y * 0.8), 0.3 * sin(_Time.y * 2.1 + q.x + q.z), cos(_Time.y * 1.1 + q.z * 0.6 + q.y * 0.7)) * 0.05; off += float3(sin(_Time.y * 3.7 + q.x * 3 + q.y * 2), 0, cos(_Time.y * 3.3 + q.z * 3)) * 0.012;
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, off * saturate(v.texcoord.y * 2 % 1.0001 + 0.15));
            half lamp = 0;
            if (_UdonNight > 0.01)
            {
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz, n = UnityObjectToWorldNormal(v.normal);
                for (int i = 0; i < 24; i++) { float3 d = _UdonLanterns[i].xyz - w; float reach = max(_UdonLanterns[i].w, 0.01); float far = length(d) / reach; half fade = saturate(1 - far); lamp += fade * fade * (0.35 + 0.65 * saturate(dot(n, d) / (far * reach + 0.01))); }
            }
            o.lamp = min(lamp, 1.2) * _UdonNight * _Lamp;
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex); half2 b = tex2D(_Bumps, IN.uv_MainTex).rg * 2 - 1; half a = saturate((t.a - _Cutoff) / max(fwidth(t.a), 0.0001) + 0.5); clip(a - 0.05);
            half k = t.r * 2; fixed3 c = IN.color.rgb * k * k; o.Normal = normalize(half3(b * 0.5, 1)); o.Albedo = c; o.Alpha = a; o.Emission = c * (IN.lamp * half3(1.0, 0.68, 0.36));
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/VertexLit"
}
