// ============================================================
//  Outbreak / InteractableOutline.shader
//  Kỹ thuật: Inverted Hull — vẽ backfaces scale ra ngoài theo
//  view-space normal → tạo silhouette viền sáng.
//
//  Compatible:
//    • URP  (SubShader 1 — HLSLPROGRAM)
//    • Built-in RP (SubShader 2 — CGPROGRAM)
//
//  HDRP: dùng Custom Pass Volume (xem InteractableOutline.cs)
// ============================================================
Shader "Outbreak/InteractableOutline"
{
    Properties
    {
        _OutlineColor ("Outline Color",            Color) = (1, 1, 1, 1)
        _OutlineWidth ("Outline Width", Range(0.001, 0.05)) = 0.012
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "HDRenderPipeline"
            "RenderType"     = "Transparent"
            "Queue"          = "Transparent+1"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }

            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   4.5

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float  _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                Varyings OUT;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posVS = TransformWorldToView(TransformObjectToWorld(IN.positionOS.xyz));
                float3 normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(IN.normalOS), true);
                float lenXY = length(normalVS.xy);
                if (lenXY > 0.0001)
                {
                    posVS.xy += (normalVS.xy / lenXY) * _OutlineWidth;
                }

                OUT.positionCS = TransformWViewToHClip(posVS);
                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }

    // ── SubShader 1: URP ─────────────────────────────────────────────
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType"     = "Opaque"
            "Queue"          = "Transparent+1"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "OUTLINE_URP"

            Cull Front          // Chỉ vẽ mặt sau → tạo viền bên ngoài
            ZWrite Off          // Không ghi depth (outline nằm đúng vị trí)
            ZTest LEqual        // Chỉ hiện khi không bị che khuất
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   2.0

            // URP core — chỉ dùng matrix transforms, không cần lighting
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float  _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                Varyings OUT;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                // Chuyển vertex và normal sang View Space
                float3 posVS    = TransformWorldToView(
                                    TransformObjectToWorld(IN.positionOS.xyz));
                float3 normalVS = TransformWorldToViewDir(
                                    TransformObjectToWorldNormal(IN.normalOS), true);

                // Đẩy vertex ra ngoài theo hướng normal (view space → không méo khi nhìn xiên)
                posVS.xy += normalize(normalVS.xy) * _OutlineWidth;

                OUT.positionCS = TransformWViewToHClip(posVS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return half4(_OutlineColor.rgb, _OutlineColor.a);
            }
            ENDHLSL
        }
    }

    // ── SubShader 2: Built-in RP ──────────────────────────────────────
    SubShader
    {
        Tags
        {
            "RenderType"     = "Opaque"
            "Queue"          = "Transparent+1"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "OUTLINE_BUILTIN"

            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   2.0
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float  _OutlineWidth;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                v2f o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                // Chuyển normal sang View Space (UNITY_MATRIX_IT_MV đảo normal đúng khi scale)
                float3 viewNormal = normalize(mul((float3x3)UNITY_MATRIX_IT_MV, v.normal));

                // Tính clip position của vertex gốc
                float4 clipPos = UnityObjectToClipPos(v.vertex);

                // Offset theo view-space normal, nhân clipPos.w để nhất quán ở mọi depth
                float2 screenOffset = normalize(viewNormal.xy);
                // Bù aspect ratio để viền không bị kéo dài
                screenOffset.x *= (_ScreenParams.y / _ScreenParams.x);

                clipPos.xy += screenOffset * (_OutlineWidth * clipPos.w);
                o.pos = clipPos;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }
    }

    // Fallback hiển thị solid nếu cả hai SubShader không được hỗ trợ
    FallBack "Unlit/Color"
}
