Shader "Overworking/UI/Eyelids"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _EyeOpening ("Eye Opening", Range(0, 1)) = 0
        _UpperLidShare ("Upper Lid Travel", Range(0.5, 0.7)) = 0.62
        _EdgeSoftness ("Edge Softness", Range(0, 0.06)) = 0.018
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float _EyeOpening;
            float _UpperLidShare;
            float _EdgeSoftness;

            Varyings vert(appdata_img input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                // Viewport UVs keep the opening framed at every aspect ratio.
                float opening = saturate(_EyeOpening);
                float span = 2.0 * pow(opening, 2.1);
                float2 radius = float2(lerp(0.54, 1.25, opening * opening), max(span * 0.5, 0.0001));
                float centerY = 0.5 + span * (_UpperLidShare - 0.5);
                float2 ellipse = (input.uv - float2(0.5, centerY)) / radius;

                // Convert the ellipse field to a distance near its edge for an even feather.
                float distance = (dot(ellipse, ellipse) - 1.0) /
                    max(2.0 * length(ellipse / radius), 1.0 / radius.y);
                float feather = max(_EdgeSoftness, fwidth(distance));
                float darkness = smoothstep(-feather, 0.0, distance);
                if (opening <= 0.0) darkness = 1.0;
                if (opening >= 1.0) darkness = 0.0;
                return fixed4(0.0, 0.0, 0.0, darkness);
            }
            ENDCG
        }
    }
}
