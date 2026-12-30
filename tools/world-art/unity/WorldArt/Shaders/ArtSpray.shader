// Soft billboards for spray and mist. They take the light of the time of day.
Shader "World Art/Spray"
{
    Properties { _MainTex ("Puffs", 2D) = "white" {} _Color ("Colour", Color) = (1,1,1,1) _Shine ("Glows at night", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+4" "IgnoreProjector"="True" } Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color; float _Shine, _UdonNight; float4 _UdonSkyLow, _UdonGlitter;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; UNITY_FOG_COORDS(1) fixed4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v) { v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos = UnityObjectToClipPos(v.vertex); o.uv = float3(v.uv, distance(mul(unity_ObjectToWorld, v.vertex).xyz, _WorldSpaceCameraPos)); o.c = v.color; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            fixed4 frag (v2f i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); fixed4 o = tex2D(_MainTex, i.uv.xy) * _Color * i.c; float3 day = _UdonSkyLow.rgb * 0.7 + _UdonGlitter.rgb * 0.3 + 0.06; o.rgb *= lerp(day * lerp(1, 0.8, _UdonNight), 1, _Shine); o.a *= smoothstep(0.4, 1.8, i.uv.z); UNITY_APPLY_FOG(i.fogCoord, o); return o; }
            ENDCG
        }
    }
}
