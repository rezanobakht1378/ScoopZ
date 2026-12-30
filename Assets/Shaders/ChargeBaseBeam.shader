Shader "ScoopZ/ChargeBaseBeam"
{
    Properties
    {
        _FeedbackArray ("Charge Array", 2DArray) = "" {}
        _Color ("Color", Color) = (0.35, 1, 0.4, 1)
        _FrameCount ("Frame Count", Float) = 16
        _FramesPerSecond ("Frames Per Second", Float) = 12
        _ScrollSpeed ("Scroll Speed", Float) = 0.35
        _Brightness ("Brightness", Float) = 2.4
        _Fade ("Fade", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ChargeBaseBeam"
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D_ARRAY(_FeedbackArray);
            SAMPLER(sampler_FeedbackArray);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _FrameCount;
                float _FramesPerSecond;
                float _ScrollSpeed;
                float _Brightness;
                float _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 centered = uv - 0.5;
                float radial = saturate(1.0 - length(centered) * 1.7);
                float around = pow(radial, 1.15);

                float vertical = saturate(uv.y);
                float gradient = pow(1.0 - vertical, 0.7);
                float topFade = smoothstep(1.0, 0.45, vertical);
                float bottomBoost = lerp(1.6, 0.7, vertical);

                float frameCount = max(_FrameCount, 1.0);
                float frame = floor(_Time.y * max(_FramesPerSecond, 0.01));
                frame = frame - frameCount * floor(frame / frameCount);

                float2 spriteUv = saturate((uv - 0.18) / 0.64);
                half4 charge = SAMPLE_TEXTURE2D_ARRAY(
                    _FeedbackArray,
                    sampler_FeedbackArray,
                    spriteUv,
                    frame);
                float spriteMask = step(0.18, uv.x) * step(uv.x, 0.82) *
                    step(0.18, uv.y) * step(uv.y, 0.82);

                float pulse = 0.88 + 0.12 * sin(_Time.y * 6.0);
                float brightness = max(_Brightness, 1.0);
                half3 glow = _Color.rgb * around * gradient * bottomBoost * pulse * brightness;
                half3 sprite = charge.rgb * charge.a * spriteMask * brightness;
                half3 color = glow + sprite;

                half alpha = around * gradient * topFade * _Color.a;
                alpha = saturate(alpha * 0.85 + charge.a * spriteMask);
                alpha *= saturate(_Fade);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
