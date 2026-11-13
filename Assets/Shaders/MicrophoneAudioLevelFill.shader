Shader "UI/MicrophoneAudioLevelFill"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _IdleColor ("Idle Color (Gray)", Color) = (0.294, 0.333, 0.388, 1)          // #4B5563
        _FillColorLow ("Fill Color Low (Blue)", Color) = (0.129, 0.588, 0.953, 1)     // #2196F3
        _FillColorHigh ("Fill Color High (Cyan)", Color) = (0.220, 0.741, 0.973, 1)   // #38BDF8
        _StandColor ("Stand Color", Color) = (0.294, 0.333, 0.388, 1)                // #4B5563

        _FillAmount ("Audio Level (0 to 1)", Range(0, 1)) = 0.0
        _SpeakingActive ("Is Speaking (0 or 1)", Range(0, 1)) = 0.0
        _StandFollowSpeaking ("Stand Turns Blue When Speaking", Float) = 1.0

        // Y bounds of the capsule in normalized texture UV coordinates [0, 1]
        _CapsuleYBottom ("Capsule Y Bottom", Float) = 0.34574
        _CapsuleYTop ("Capsule Y Top", Float) = 0.94149
        _CapsuleXMin ("Capsule X Min", Float) = 0.31217
        _CapsuleXMax ("Capsule X Max", Float) = 0.68783

        // Mask & Stencil for Canvas UI compatibility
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
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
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
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord  : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            fixed4 _IdleColor;
            fixed4 _FillColorLow;
            fixed4 _FillColorHigh;
            fixed4 _StandColor;
            float _FillAmount;
            float _SpeakingActive;
            float _StandFollowSpeaking;

            float _CapsuleYBottom;
            float _CapsuleYTop;
            float _CapsuleXMin;
            float _CapsuleXMax;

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

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 texCol = tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd;
                half alpha = texCol.a * IN.color.a;

                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                if (alpha <= 0.005)
                {
                    discard;
                }

                // Determine whether current UV is inside the capsule or on the stand
                float u = IN.texcoord.x;
                float v = IN.texcoord.y;

                bool isCapsule = (u >= _CapsuleXMin && u <= _CapsuleXMax && v >= _CapsuleYBottom && v <= _CapsuleYTop);

                fixed4 finalRgb;

                if (isCapsule)
                {
                    // Normalized height inside capsule [0.0 at bottom, 1.0 at top]
                    float capsuleNormY = saturate((v - _CapsuleYBottom) / max(0.001, (_CapsuleYTop - _CapsuleYBottom)));

                    // Fill boundary with anti-aliased edge
                    float fillCutoff = saturate(_FillAmount);
                    float edgeWidth = 0.015;
                    float fillFactor = smoothstep(fillCutoff + edgeWidth, fillCutoff - edgeWidth, capsuleNormY);

                    // Dynamic gradient between Low Blue and High Cyan based on vertical position
                    fixed4 speakingGradient = lerp(_FillColorLow, _FillColorHigh, saturate(capsuleNormY * 1.2));

                    // When speaking is active or fillFactor > 0, blend from Idle to Speaking color
                    fixed4 capsuleColor = lerp(_IdleColor, speakingGradient, fillFactor);

                    // If not speaking at all and fill is 0, guarantee clean Idle color
                    if (_SpeakingActive < 0.01 && _FillAmount < 0.005)
                    {
                        capsuleColor = _IdleColor;
                    }

                    finalRgb = capsuleColor;
                }
                else
                {
                    // Stand / Base part
                    // When speaking and _StandFollowSpeaking is true, Stand turns blue (#2196F3)
                    fixed4 activeStand = _FillColorLow;
                    fixed4 standColor = lerp(_IdleColor, activeStand, _SpeakingActive * _StandFollowSpeaking);
                    finalRgb = standColor;
                }

                finalRgb.a = alpha;

                #ifdef UNITY_UI_CLIP_RECT
                finalRgb.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                return finalRgb;
            }
        ENDCG
        }
    }
}

