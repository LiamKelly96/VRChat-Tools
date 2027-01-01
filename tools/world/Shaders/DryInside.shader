// Keeps the water out of a boat. Put it on a flat sheet that fits the inside of the hull, just above the waterline. It is drawn before the water and hides it. Your water has to draw later than Geometry+455.
Shader "World Tools/Dry inside"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+455" "IgnoreProjector"="True" }
        Pass
        {
            ColorMask 0 ZWrite On Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v) { v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos = UnityObjectToClipPos(v.vertex); return o; }
            fixed4 frag (v2f i) : SV_Target { return 0; }
            ENDCG
        }
    }
}
