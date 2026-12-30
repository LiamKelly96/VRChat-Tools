// Falling water: threads that speed up as they drop, thin out into holes, and go white at the lip and at the foot.
// Mesh: uv in metres (across, along the flow). Red is how white it is, green how close to the side.
Shader "World Art/Falls"
{
    Properties { _Color ("Water", Color) = (0.6,0.87,0.95,1) _White ("Foam", Color) = (1,1,1,1) _Speed ("Speed", Float) = 5 _Shine ("Glows at night", Range(0,1)) = 0 _Thick ("Thickness", Range(0,1)) = 0.5 [NoScaleOffset] _Threads ("Threads", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Geometry+470" "IgnoreProjector"="True" } Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Color, _White; float _Speed, _Shine, _Thick, _UdonNight; float4 _UdonSkyLow, _UdonSkyMiddle, _UdonGlitter, _UdonSunDir, _UdonWeather; sampler2D _Threads;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; UNITY_FOG_COORDS(1) float2 uv : TEXCOORD2; float3 n : TEXCOORD3; fixed4 c : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v) { v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.n = UnityObjectToWorldNormal(v.normal); o.c = v.color; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y * _Speed; float2 q = i.uv; float bend = tex2D(_Threads, float2(q.x / 9, q.y / 23 - t / 40)).b - 0.5; q.x += bend * 0.5;
                float a = tex2D(_Threads, float2(q.x / 3.7, q.y / 11 - t / 11)).r, b = tex2D(_Threads, float2(q.x / 2.3 + 0.37, q.y / 7 - t / 5.6)).r, c = tex2D(_Threads, float2(q.x / 1.5 + 0.11, q.y / 3.1 - t / 2.7)).g, d = tex2D(_Threads, float2(q.x / 6.1, q.y / 15 - t / 13)).b;
                float body = a * 0.5 + b * 0.35 + c * 0.25 + (d - 0.5) * 0.5; float foam = saturate(smoothstep(0.48, 0.82, body) + i.c.r * smoothstep(0.2, 0.65, c * 0.6 + a * 0.55));
                float light = lerp(1, lerp(0.3, 1, _Shine), _UdonNight); float3 day = lerp(_UdonSkyLow.rgb * 0.7 + _UdonGlitter.rgb * 0.3 + 0.05, 1, _Shine); float3 water = _Color.rgb * light * lerp(0.62, 1.05, smoothstep(0.3, 0.7, b)); float3 white = _White.rgb * lerp(day, 1, 0.25) * light;
                float3 l = normalize(_UdonSunDir.xyz + float3(0, 0.0001, 0)); float lit = 0.8 + 0.25 * saturate(dot(normalize(i.n), l)); float3 col = lerp(water, white, foam * 0.92) * lit;
                float side = i.c.g, rag = 1 - smoothstep(0.62, 1.02, side + (0.5 - a) * 0.7 + (0.5 - c) * 0.35); float hole = smoothstep(0.24 - _Thick * 0.2, 0.52 - _Thick * 0.2, body + i.c.r * 0.35);
                fixed4 o = fixed4(col, 1); UNITY_APPLY_FOG(i.fogCoord, o); o.a = saturate(rag * lerp(0.35, 0.96, max(hole, foam)) * i.c.b); return o;
            }
            ENDCG
        }
    }
}
