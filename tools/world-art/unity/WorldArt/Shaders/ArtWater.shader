// Water for PC and Quest: no reflection camera and no depth texture. It mirrors the sky by angle, shows the bottom where it is shallow,
// laps at the shore with foam and breaks the sun into glints. Pools carry their own depth (red) and churn (green) in the mesh.
Shader "World Art/Water"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,1) _OwnDeep ("Own colour, deep", Color) = (0,0,0,1) _OwnLit ("Own colour, shallow", Color) = (0,0,0,1) _Own ("Use own colour", Range(0,1)) = 0 _Shine ("Glows at night", Range(0,1)) = 0 _Foam ("Foam", Color) = (1,1,1,1) _Scale ("Wave size", Float) = 1 _Height ("Wave strength", Range(0,1)) = 0.5 _Speed ("Speed", Float) = 1 [NoScaleOffset] _Waves ("Ripples and foam", 2D) = "gray" {} [NoScaleOffset] _Shore ("How near the shore is", 2D) = "black" {} _ShoreArea ("Shore map: x, z, size", Vector) = (0,0,1,0) _Sea ("Is the sea", Range(0,1)) = 0 _Clear ("Clearness", Range(0,1)) = 0.75 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Geometry+460" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" } Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Tint, _OwnDeep, _OwnLit, _Foam; float _Own, _Shine, _UdonNight, _Scale, _Height, _Speed, _Sea, _Clear; float4 _UdonWaterDeep, _UdonWaterLit, _UdonSkyLow, _UdonSkyMiddle, _UdonSkyTop, _UdonGlitter, _UdonSunDir, _UdonWeather, _ShoreArea; sampler2D _Shore, _Waves;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; UNITY_FOG_COORDS(1) fixed4 c : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v) { v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.world = mul(unity_ObjectToWorld, v.vertex).xyz; o.pos = UnityObjectToClipPos(v.vertex); o.c = v.color; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            float2 turn (float2 p, float a) { float s = sin(a), c = cos(a); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }
            float3 bump (float2 p, float a, float size, float2 drift) { float3 b = tex2D(_Waves, turn(p, a) / size + drift).rgb - 0.5; b.xy = turn(b.xy, -a); return b; }
            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y * _Speed; float2 p = i.world.xz * _Scale; float3 toEye = _WorldSpaceCameraPos - i.world; float dist = length(toEye); float3 v = toEye / dist;
                float under = 1 - step(0.5, _Sea); float depth, near = 0, out_ = 99, churn = 0;
                if (_Sea > 0.5) { float2 uv = (i.world.xz - _ShoreArea.xy) / _ShoreArea.z + 0.5; near = tex2D(_Shore, uv).r; out_ = near > 0.004 ? (1 - near) * 24 : 99; depth = saturate(out_ / 7.5); }
                else { depth = i.c.r; churn = i.c.g; out_ = depth * 3.2; }
                // four sizes of ripple, each turned and drifting its own way, so nothing lines up
                float far1 = saturate(1.25 - dist / 300), far2 = saturate(1.2 - dist / 110), far3 = saturate(1.15 - dist / 34);
                float3 a = bump(p, 0.3, 61, float2(0.012, 0.007) * t) * 0.9 * far1 + bump(p, 2.1, 23, float2(-0.022, 0.017) * t) * far1 + bump(p, 4.0, 8.3, float2(0.05, 0.034) * t) * far2 + bump(p, 5.3, 2.9, float2(-0.11, 0.09) * t) * 0.8 * far3;
                float gust = 0.55 + 0.9 * saturate(tex2D(_Waves, p / 330 + t * 0.0012).b * 2.4 - 0.7);
                float2 s = a.xy * _Height * gust * (1 + churn * 1.6) * 1.15; float3 n = normalize(float3(-s.x, 1, -s.y));
                // what is under it
                float3 deep = lerp(_UdonWaterDeep.rgb * _Tint.rgb, _OwnDeep.rgb, _Own), lit = lerp(_UdonWaterLit.rgb * _Tint.rgb, _OwnLit.rgb, _Own); float dim = lerp(1, lerp(lerp(1, 0.28, _UdonNight), 1, _Shine), _Own); deep *= dim; lit *= dim;
                float3 body = lerp(lit, deep, smoothstep(0.0, 1.0, depth) * 0.85 + 0.1); body += lit * saturate(a.z * 1.5) * 0.45 * saturate(1.2 - v.y); if (_Sea > 0.5) body = lerp(body, lit * float3(0.95, 1.25, 1.15) + _UdonSkyLow.rgb * float3(0.02, 0.08, 0.08), smoothstep(0.1, 0.9, near) * 0.75);
                // what it mirrors
                float3 r = reflect(-v, n); r.y = abs(r.y); float3 sky = lerp(_UdonSkyLow.rgb, _UdonSkyMiddle.rgb, smoothstep(0, 0.35, r.y)); sky = lerp(sky, _UdonSkyTop.rgb, smoothstep(0.25, 0.9, r.y)); if (_UdonWeather.w > 0.5) sky = body * 1.15;
                float fres = 0.03 + 0.97 * pow(1 - saturate(dot(n, v)), 5); fres = min(fres, lerp(0.72, 0.45, saturate(dist / 500))) * lerp(1, 0.75, _Own); float3 c = lerp(body, sky, fres);
                // the sun, broken up
                float3 l = normalize(_UdonSunDir.xyz + float3(0, 0.0001, 0)); float3 h = normalize(v + l); float g = saturate(dot(normalize(float3(n.x * 1.5, n.y, n.z * 1.5)), h)); float clear = 1 - _UdonWeather.y; c += _UdonGlitter.rgb * (pow(g, 700) * 2.4 * far2 + pow(g, 90) * 0.22) * clear * saturate(l.y * 6) * step(_UdonWeather.w, 0.5);
                // foam: lace along the edge, a line that rolls in, and churn under a waterfall
                float lace = tex2D(_Waves, p / 3.1 + s * 0.05 + float2(0.01, 0.006) * t).a, lace2 = tex2D(_Waves, turn(p, 1.1) / 1.7 - float2(0.013, 0.02) * t).a; float lap = 0.55 + 0.35 * sin(t * 0.7 + a.z * 5 + p.x * 0.13);
                float edge = 1 - smoothstep(0.0, lap * lerp(0.55, 1.5, _Sea), out_), roll = 0; if (_Sea > 0.5) { float w = frac(out_ / 6.5 + t * 0.07 + a.z * 0.35); roll = smoothstep(0.72, 0.96, w) * (1 - smoothstep(0.96, 1, w)) * saturate(1 - out_ / 12) * saturate(out_ / 1.5) * 0.75; }
                float foam = smoothstep(1 - edge * 0.95, 1.25 - edge * 0.6, lace + edge * 0.35) * step(0.001, edge) * 0.85 + roll * smoothstep(0.25, 0.7, lace); float boil = tex2D(_Waves, turn(p, 0.7) / 2.3 + float2(0.05, -0.07) * t).a + tex2D(_Waves, turn(p, 3.7) / 1.3 + float2(-0.08, 0.05) * t).a; foam = saturate(foam + smoothstep(1.35 - churn * 1.5, 1.8 - churn, boil + churn * 0.6) * saturate(churn * 2.5)) * saturate(1.3 - dist / 160);
                float3 white = lerp((_UdonSkyLow.rgb * 0.72 + _UdonGlitter.rgb * 0.25 + 0.04), _Foam.rgb * dim, _Own); c = lerp(c, white * lerp(0.82, 1, lace2), foam);
                float see = lerp(lerp(0.97, 1 - _Clear, 0.85), 1, smoothstep(0.02, 0.8, depth)); float alpha = saturate(max(max(see, fres), foam)); if (_Sea < 0.5) alpha *= smoothstep(0, 0.03, depth + 0.01);
                fixed4 o = fixed4(c, 1); UNITY_APPLY_FOG(i.fogCoord, o); o.a = alpha; return o;
            }
            ENDCG
        }
    }
}
