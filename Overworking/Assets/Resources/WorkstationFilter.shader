Shader "Hidden/Overworking/WorkstationFilter"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _MainTex_TexelSize, _Options;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 stepUV = abs(_MainTex_TexelSize.xy);
                float3 color = tex2D(_MainTex, uv).rgb;
                float2 depthUV = uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) depthUV.y = 1 - depthUV.y;
                #endif
                float depth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, depthUV));
                float occlusion = 0;
                float3 halo = 0;
                for (int n = 0; n < 8; n++)
                {
                    float angle = n * 0.785398;
                    float2 direction = float2(cos(angle), sin(angle));
                    if (_Options.x > 0)
                    {
                        float neighbor = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, depthUV + stepUV * direction * 5));
                        float delta = depth - neighbor;
                        occlusion += smoothstep(0.008, 0.09, delta) * (1 - smoothstep(0.12, 0.55, delta));
                    }
                    if (_Options.y > 0) halo += max(0, tex2D(_MainTex, uv + stepUV * direction * 4).rgb - 0.55);
                }
                color = color * (1 - occlusion * 0.05) + halo * 0.08;
                if (_Options.z > 0) color += (frac(sin(dot(floor(uv / stepUV), float2(12.9898,78.233)) + frac(_Options.w) * 17) * 43758.5453) - 0.5) * 0.055;
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
