Shader "Polytope Studio/PT_Water_Shader"
{
	Properties
	{
		_DeepColor("Deep Color", Color) = (0.3114988, 0.5266015, 0.5283019, 0.8)
		_ShallowColor("Shallow Color", Color) = (0.5238074, 0.7314408, 0.745283, 0.8)
		_Depth("Depth", Range(0, 1)) = 0.3
		_DepthStrength("Depth Strength", Range(0, 1)) = 0.3
		_Smootness("Smoothness", Range(0, 1)) = 0.85
		_Mettalic("Metallic", Range(0, 1)) = 0.05
		_WaveSpeed("Wave Speed", Range(0, 1)) = 0.5
		_WaveTile("Wave Tile", Range(0, 0.9)) = 0.5
		_WaveAmplitude("Wave Amplitude", Range(0, 1)) = 0.2
		[NoScaleOffset][Normal]_NormalMapTexture("Normal Map Texture", 2D) = "bump" {}
		_NormalMapWavesSpeed("Normal Map Waves Speed", Range(0, 1)) = 0.1
		_NormalMapsWavesSize("Normal Maps Waves Size", Range(0, 10)) = 5
		_FoamColor("Foam Color", Color) = (0.3066038, 1, 0.9145772, 0.8)
		_FoamAmount("Foam Amount", Range(0, 10)) = 1.5
		_FoamPower("Foam Power", Range(0.1, 5)) = 0.5
		_FoamNoiseScale("Foam Noise Scale", Range(0, 1000)) = 150
	}
	SubShader
	{
		Tags { "RenderPipeline"="HDRenderPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
		Pass
		{
			Name "Forward"
			Tags { "LightMode" = "Forward" }
			
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			Cull Back

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 4.5

			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
			#include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

			struct Attributes
			{
				float3 positionOS : POSITION;
				float2 uv : TEXCOORD0;
				float3 normalOS : NORMAL;
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
				float3 normalWS : TEXCOORD1;
			};

			CBUFFER_START(UnityPerMaterial)
				float4 _DeepColor;
				float4 _ShallowColor;
				float4 _FoamColor;
				float _Depth;
				float _DepthStrength;
				float _Smootness;
				float _Mettalic;
				float _WaveSpeed;
				float _WaveTile;
				float _WaveAmplitude;
				float _NormalMapWavesSpeed;
				float _NormalMapsWavesSize;
				float _FoamAmount;
				float _FoamPower;
				float _FoamNoiseScale;
			CBUFFER_END

			TEXTURE2D(_NormalMapTexture);
			SAMPLER(sampler_NormalMapTexture);

			Varyings vert(Attributes input)
			{
				Varyings output;
				float3 positionWS = TransformObjectToWorld(input.positionOS);
				output.positionCS = TransformWorldToHClip(positionWS);
				output.uv = input.uv;
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				return output;
			}

			float4 frag(Varyings input) : SV_Target
			{
				float2 uvOffset = input.uv * _NormalMapsWavesSize + float2(_Time.y * _NormalMapWavesSpeed * 0.1, _Time.y * _NormalMapWavesSpeed * 0.1);
				float4 normalSample = SAMPLE_TEXTURE2D(_NormalMapTexture, sampler_NormalMapTexture, uvOffset);
				float4 col = lerp(_DeepColor, _ShallowColor, 0.5 + 0.5 * (normalSample.r - 0.5));
				return col;
			}
			ENDHLSL
		}
	}
	Fallback "HDRP/Lit"
}
