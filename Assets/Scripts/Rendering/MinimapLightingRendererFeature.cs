using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace VRScavengerHunt
{
    namespace Rendering
    {
        public sealed class MinimapLightingRendererFeature : ScriptableRendererFeature
        {
            [SerializeField] private Shader lightingShader;
            [SerializeField, Min(0f)] private float brightness = 1.35f;
            [SerializeField] private string targetCameraName = "MapCamera";

            private Material material;
            private MinimapLightingPass pass;

            public override void Create()
            {
                if (material != null)
                    CoreUtils.Destroy(material);

                material = lightingShader != null ? CoreUtils.CreateEngineMaterial(lightingShader) : null;
                pass = new MinimapLightingPass();
                pass.renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
            }

            protected override void Dispose(bool disposing)
            {
                if (material != null)
                    CoreUtils.Destroy(material);
                material = null;
            }

            public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
            {
                Camera camera = renderingData.cameraData.camera;
                if (material == null || camera == null || camera.name != targetCameraName)
                    return;

                pass.Setup(material, brightness);
                renderer.EnqueuePass(pass);
            }

            private sealed class MinimapLightingPass : ScriptableRenderPass
            {
                private Material material;
                private float brightness;

                internal void Setup(Material passMaterial, float passBrightness)
                {
                    material = passMaterial;
                    brightness = passBrightness;
                }

                public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
                {
                    UniversalResourceData resources = frameData.Get<UniversalResourceData>();
                    if (resources.isActiveTargetBackBuffer)
                        return;

                    TextureHandle source = resources.activeColorTexture;
                    var destinationDescriptor = renderGraph.GetTextureDesc(source);
                    destinationDescriptor.name = "Minimap Lighting";
                    destinationDescriptor.clearBuffer = false;
                    destinationDescriptor.depthBufferBits = 0;
                    TextureHandle destination = renderGraph.CreateTexture(destinationDescriptor);

                    var parameters = new RenderGraphUtils.BlitMaterialParameters(
                        source, destination, material, 0);
                    parameters.material.SetFloat("_Brightness", brightness);
                    renderGraph.AddBlitPass(parameters, passName: "Minimap Lighting");

                    // Tell URP to use the processed texture as this camera's color output.
                    resources.cameraColor = destination;
                }
            }
        }
    }
}
