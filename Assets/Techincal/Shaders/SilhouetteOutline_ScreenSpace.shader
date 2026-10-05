Shader "Custom/SilhouetteOutline_ScreenSpace"
{
    Properties
    {
        _OutlineColor("Outline Color", Color) = (1,1,0,1)
        _OutlineThickness("Outline Spread", Range(1, 15)) = 5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        // Shared variables injected into all passes safely
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        
        TEXTURE2D(_BlitTexture);
        SAMPLER(sampler_BlitTexture);
        float4 _BlitTexture_TexelSize;
        
        TEXTURE2D(_OriginalMaskTex);
        SAMPLER(sampler_OriginalMaskTex);

        CBUFFER_START(UnityPerMaterial)
            half4 _OutlineColor;
            float _OutlineThickness;
        CBUFFER_END
        ENDHLSL

        // PASS 0: Draw Solid Mask
        Pass
        {
            Name "DrawMask"
            ZTest Always 
            ZWrite Off 
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            
            // Required for GPUResidentDrawer and DOTS Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DOTS_INSTANCING_ON
            
            struct MaskAttributes 
            { 
                float4 positionOS : POSITION; 
                UNITY_VERTEX_INPUT_INSTANCE_ID // Pulls the instance ID from the batch
            };
            
            struct MaskVaryings 
            { 
                float4 positionCS : SV_POSITION; 
                UNITY_VERTEX_INPUT_INSTANCE_ID // Passes the ID to the fragment if needed
            };

            MaskVaryings vert(MaskAttributes input)
            {
                MaskVaryings output;
                
                // Sets up the specific instance data for this vertex
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            
            half4 frag(MaskVaryings input) : SV_Target 
            { 
                UNITY_SETUP_INSTANCE_ID(input);
                return half4(1,0,0,0); 
            }
            ENDHLSL
        }

        // PASS 1: Horizontal Blur
        Pass
        {
            Name "HorizontalBlur"
            ZTest Always ZWrite Off Cull Off

            HLSLPROGRAM
            #pragma vertex vertFullscreen
            #pragma fragment frag
            
            struct BlurVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            BlurVaryings vertFullscreen(uint vertexID : SV_VertexID)
            {
                BlurVaryings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
                output.uv = GetFullScreenTriangleTexCoord(vertexID);
                return output;
            }
            
            half4 frag(BlurVaryings input) : SV_Target
            {
                float2 uv = input.uv;
                float offset = _BlitTexture_TexelSize.x * _OutlineThickness;
                float sum = 0;
                
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(-4.0 * offset, 0)).r * 0.01621622;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(-3.0 * offset, 0)).r * 0.05405405;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(-2.0 * offset, 0)).r * 0.12162162;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(-1.0 * offset, 0)).r * 0.19459459;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv).r * 0.22702703;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(1.0 * offset, 0)).r * 0.19459459;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(2.0 * offset, 0)).r * 0.12162162;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(3.0 * offset, 0)).r * 0.05405405;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(4.0 * offset, 0)).r * 0.01621622;
                
                return half4(sum, 0, 0, 0);
            }
            ENDHLSL
        }

        // PASS 2: Vertical Blur
        Pass
        {
            Name "VerticalBlur"
            ZTest Always ZWrite Off Cull Off

            HLSLPROGRAM
            #pragma vertex vertFullscreen
            #pragma fragment frag
            
            struct BlurVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            BlurVaryings vertFullscreen(uint vertexID : SV_VertexID)
            {
                BlurVaryings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
                output.uv = GetFullScreenTriangleTexCoord(vertexID);
                return output;
            }
            
            half4 frag(BlurVaryings input) : SV_Target
            {
                float2 uv = input.uv;
                float offset = _BlitTexture_TexelSize.y * _OutlineThickness;
                float sum = 0;
                
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0, -4.0 * offset)).r * 0.01621622;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0, -3.0 * offset)).r * 0.05405405;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0, -2.0 * offset)).r * 0.12162162;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0, -1.0 * offset)).r * 0.19459459;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv).r * 0.22702703;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0, 1.0 * offset)).r * 0.19459459;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0, 2.0 * offset)).r * 0.12162162;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0, 3.0 * offset)).r * 0.05405405;
                sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0, 4.0 * offset)).r * 0.01621622;
                
                return half4(sum, 0, 0, 0);
            }
            ENDHLSL
        }

        // PASS 3: Composite over Camera
        Pass
        {
            Name "Composite"
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha 

            HLSLPROGRAM
            #pragma vertex vertFullscreen
            #pragma fragment frag
            
            struct BlurVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            BlurVaryings vertFullscreen(uint vertexID : SV_VertexID)
            {
                BlurVaryings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
                output.uv = GetFullScreenTriangleTexCoord(vertexID);
                return output;
            }

            half4 frag(BlurVaryings input) : SV_Target
            {
                // FIX: Re-add the screen boundary check to prevent wrap-around artifacts
                float2 edgeTexel = _BlitTexture_TexelSize.xy * (_OutlineThickness * 2.0); // Buffer based on blur spread
                if (input.uv.x <= edgeTexel.x || input.uv.x >= 1.0 - edgeTexel.x || input.uv.y <= edgeTexel.y || input.uv.y >= 1.0 - edgeTexel.y)
                {
                    return half4(0,0,0,0);
                }

                float blurredMask = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, input.uv).r;
                float originalMask = SAMPLE_TEXTURE2D(_OriginalMaskTex, sampler_OriginalMaskTex, input.uv).r;
                
                // Subtract the sharp mask from the blurred mask to get the hollow outline
                float outlineAlpha = saturate(blurredMask - originalMask);
                
                // Sharpen the falloff to make it solid
                outlineAlpha = smoothstep(0.01, 0.2, outlineAlpha);

                return half4(_OutlineColor.rgb, outlineAlpha * _OutlineColor.a);
            }
            ENDHLSL
        }
    }
}