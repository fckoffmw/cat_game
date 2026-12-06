Shader "Rooftop/Fish Halo"
{
    Properties
    {
        _Tint ("Halo tint", Color) = (1, 0.53, 0.14, 0.5)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Tint;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_img input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float radius = length(input.uv * 2.0 - 1.0);
                float softGlow = 1.0 - smoothstep(0.18, 0.98, radius);
                float ring = 1.0 - smoothstep(0.014, 0.067, abs(radius - 0.69));
                float pulse = 0.86 + 0.14 * sin(_Time.y * 3.2);
                return fixed4(_Tint.rgb, _Tint.a * pulse * (0.32 * softGlow + 0.68 * ring));
            }
            ENDCG
        }
    }
}
