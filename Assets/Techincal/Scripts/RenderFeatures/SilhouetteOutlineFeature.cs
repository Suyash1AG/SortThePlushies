using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class SilhouetteOutlineFeature : ScriptableRendererFeature
{
    class OutlinePass : ScriptableRenderPass
    {
        private Material outlineMaterial;
        private LayerMask outlineLayer;

        public OutlinePass(Material mat, LayerMask layer)
        {
            outlineMaterial = mat;
            outlineLayer = layer;
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
        }

        private class PassData
        {
            public TextureHandle sourceTex;
            public TextureHandle maskTex;
            public Material outlineMaterial;
            public RendererListHandle rendererListHandle;
            public int passIndex;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (outlineMaterial == null) return;

            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();

            int width = cameraData.cameraTargetDescriptor.width;
            int height = cameraData.cameraTargetDescriptor.height;

            // 1. Setup the textures we need for blurring
            TextureDesc maskDesc = new TextureDesc(width, height)
            {
                colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8_UNorm,
                clearBuffer = true,
                clearColor = Color.black,
                name = "Outline_OriginalMask"
            };

            TextureDesc blurDesc = new TextureDesc(width, height)
            {
                colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8_UNorm,
                name = "Outline_TempBlur"
            };

            TextureHandle maskTex = renderGraph.CreateTexture(maskDesc);
            TextureHandle tempBlurTex = renderGraph.CreateTexture(blurDesc);
            TextureHandle finalBlurTex = renderGraph.CreateTexture(blurDesc);

            // 2. PASS ONE: Draw the original solid mask
            SortingSettings sortingSettings = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.CommonOpaque };
            DrawingSettings drawSettings = new DrawingSettings(new ShaderTagId("UniversalForward"), sortingSettings) { overrideMaterial = outlineMaterial, overrideMaterialPassIndex = 0 };
            drawSettings.SetShaderPassName(1, new ShaderTagId("UniversalForwardOnly"));
            drawSettings.SetShaderPassName(2, new ShaderTagId("SRPDefaultUnlit"));
            drawSettings.SetShaderPassName(3, new ShaderTagId("LightweightForward"));

            FilteringSettings filterSettings = new FilteringSettings(RenderQueueRange.all, outlineLayer);
            RendererListHandle rendererListHandle = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults, drawSettings, filterSettings));

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Silhouette Draw Mask", out var passData))
            {
                passData.rendererListHandle = rendererListHandle;
                builder.SetRenderAttachment(maskTex, 0);
                builder.UseRendererList(rendererListHandle);
                builder.SetRenderFunc((PassData data, RasterGraphContext context) => context.cmd.DrawRendererList(data.rendererListHandle));
            }

            // 3. PASS TWO: Horizontal Blur
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Silhouette H-Blur", out var passData))
            {
                passData.outlineMaterial = outlineMaterial;
                passData.sourceTex = maskTex;
                builder.UseTexture(maskTex, AccessFlags.Read);
                builder.SetRenderAttachment(tempBlurTex, 0);
                builder.SetRenderFunc((PassData data, RasterGraphContext context) => Blitter.BlitTexture(context.cmd, data.sourceTex, new Vector4(1, 1, 0, 0), data.outlineMaterial, 1));
            }

            // 4. PASS THREE: Vertical Blur
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Silhouette V-Blur", out var passData))
            {
                passData.outlineMaterial = outlineMaterial;
                passData.sourceTex = tempBlurTex;
                builder.UseTexture(tempBlurTex, AccessFlags.Read);
                builder.SetRenderAttachment(finalBlurTex, 0);
                builder.SetRenderFunc((PassData data, RasterGraphContext context) => Blitter.BlitTexture(context.cmd, data.sourceTex, new Vector4(1, 1, 0, 0), data.outlineMaterial, 2));
            }

            // 5. PASS FOUR: Composite (Subtract Original Mask from Blurred Mask to get the Outline)
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Silhouette Composite", out var passData))
            {
                passData.outlineMaterial = outlineMaterial;
                passData.sourceTex = finalBlurTex;
                passData.maskTex = maskTex;

                builder.UseTexture(finalBlurTex, AccessFlags.Read);
                builder.UseTexture(maskTex, AccessFlags.Read);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0);

                builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
                {
                    data.outlineMaterial.SetTexture("_OriginalMaskTex", data.maskTex);
                    Blitter.BlitTexture(context.cmd, data.sourceTex, new Vector4(1, 1, 0, 0), data.outlineMaterial, 3);
                });
            }
        }
    }

    public Material outlineMaterial;
    public LayerMask outlineLayer;
    private OutlinePass pass;

    public override void Create() => pass = new OutlinePass(outlineMaterial, outlineLayer);
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) { if (outlineMaterial != null) renderer.EnqueuePass(pass); }
}