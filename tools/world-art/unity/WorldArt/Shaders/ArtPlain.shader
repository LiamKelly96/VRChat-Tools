// The look of a model before it has been painted: its own colours, lit normally. Colours come from the mesh, and an alpha of 0 glows.
Shader "World Art/Plain"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows addshadow
        #pragma multi_compile_instancing
        struct Input { fixed4 color : COLOR; };
        void surf (Input IN, inout SurfaceOutput o) { half glow = step(IN.color.a, 0.25); o.Albedo = IN.color.rgb * (1 - glow * 0.7); o.Emission = IN.color.rgb * glow; }
        ENDCG
    }
    FallBack "Mobile/VertexLit"
}
