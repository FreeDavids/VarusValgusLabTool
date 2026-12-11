// Copies a source frame into an upright, un-mirrored target.
// The output-to-source UV mapping is computed on the CPU by FrameOrientation.GetUvTransform
// (unit-tested) and passed as two affine rows, so this shader contains no orientation logic.
Shader "Hidden/VarusValgus/OrientBlit"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _UvRow0;
            float4 _UvRow1;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 uv1 = float3(i.uv, 1.0);
                float2 sourceUv = float2(dot(_UvRow0.xyz, uv1), dot(_UvRow1.xyz, uv1));
                return tex2D(_MainTex, sourceUv);
            }
            ENDCG
        }
    }
}
