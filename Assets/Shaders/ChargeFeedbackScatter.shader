Shader "ScoopZ/ChargeFeedbackScatter"
{
    Properties
    {
        [PerRendererData] _MainTex ("Mask", 2D) = "white" {}
        _MaskTex ("Mask Texture", 2D) = "white" {}
        _FeedbackArray ("Feedback Array", 2DArray) = "" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _InstanceCount ("Instance Count", Float) = 15
        _MinInstanceSize ("Min Instance Size", Float) = 0.08
        _MaxInstanceSize ("Max Instance Size", Float) = 0.16
        _FrameCount ("Frame Count", Float) = 16
        _FramesPerSecond ("Frames Per Second", Float) = 12
        _Seed ("Seed", Float) = 1
        _UseMaskTex ("Use Mask Texture", Float) = 0
        _CycleSpeed ("Cycle Speed", Float) = 0.45

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _MaskTex;
            UNITY_DECLARE_TEX2DARRAY(_FeedbackArray);
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _InstanceCount;
            float _MinInstanceSize;
            float _MaxInstanceSize;
            float _FrameCount;
            float _FramesPerSecond;
            float _Seed;
            float _UseMaskTex;
            float _CycleSpeed;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            float Hash11(float n)
            {
                return frac(sin(n) * 43758.5453123);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float maskAlpha = tex2D(_MainTex, IN.texcoord).a + _TextureSampleAdd.a;
                if (_UseMaskTex > 0.5)
                {
                    maskAlpha *= tex2D(_MaskTex, IN.texcoord).a;
                }

                float instanceCount = clamp(_InstanceCount, 0.0, 24.0);
                float minSize = max(min(_MinInstanceSize, _MaxInstanceSize), 0.02);
                float maxSize = max(max(_MinInstanceSize, _MaxInstanceSize), minSize);
                float frameCount = max(_FrameCount, 1.0);
                float fps = max(_FramesPerSecond, 0.01);

                fixed4 scattered = fixed4(0, 0, 0, 0);
                [loop]
                for (int i = 0; i < 24; i++)
                {
                    if (i >= instanceCount)
                    {
                        break;
                    }

                    float id = (float)i + 1.0;
                    float instanceSize = lerp(
                        minSize,
                        maxSize,
                        Hash11(_Seed + id * 5.91));
                    float halfSize = instanceSize * 0.5;
                    float cycle = frac(
                        _Time.y * max(_CycleSpeed, 0.01) +
                        Hash11(_Seed + id * 21.17));
                    float2 center = float2(
                        lerp(halfSize, 1.0 - halfSize, Hash11(_Seed + id * 17.13)),
                        lerp(-halfSize, 1.0 + halfSize, cycle));
                    float fadeIn = smoothstep(0.0, 0.18, cycle);
                    float fadeOut = 1.0 - smoothstep(0.82, 1.0, cycle);
                    float instanceFade = fadeIn * fadeOut;

                    float2 localUv = (IN.texcoord - (center - halfSize)) / instanceSize;
                    if (localUv.x < 0.0 || localUv.x > 1.0 ||
                        localUv.y < 0.0 || localUv.y > 1.0)
                    {
                        continue;
                    }

                    float startFrame = floor(Hash11(_Seed + id * 9.37) * frameCount);
                    float frame = fmod(
                        startFrame + floor(_Time.y * fps),
                        frameCount);
                    fixed4 sample = UNITY_SAMPLE_TEX2DARRAY(
                        _FeedbackArray,
                        float3(localUv, frame));
                    sample.a *= instanceFade;

                    scattered.rgb = lerp(scattered.rgb, sample.rgb, sample.a);
                    scattered.a = scattered.a + sample.a * (1.0 - scattered.a);
                }

                fixed4 color = scattered * IN.color;
                color.a *= maskAlpha;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
