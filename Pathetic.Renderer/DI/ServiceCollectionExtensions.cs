using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Pathetic.Profiling.Gpu;
using Pathetic.Renderer.Buffers;
using Pathetic.Renderer.Camera;
using Pathetic.Renderer.Graph;
#if PROFILING
using Pathetic.Renderer.Profiling;
#endif
using Pathetic.Renderer.Raycast;
using Pathetic.Renderer.Lighting;
using Pathetic.Renderer.MeshTransforms;
using Pathetic.Renderer.Resources;
using Pathetic.Renderer.Shaders;
using Pathetic.Renderer.Shaders.Gpu;
using Pathetic.Renderer.Shaders.Gpu.Bindings;
using Pathetic.Renderer.Tonemapping;

namespace Pathetic.Renderer.DI;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public void AddStructuredBuffer<TProvider>() where TProvider : class, IResourceUploader
        {
            services.AddSingleton<TProvider>();
            services.AddSingleton<IResourceUploader>(sp => sp.GetRequiredService<TProvider>());
        }

        /// <summary>
        /// Registers a type of buffer for upload from the CPU to the GPU.
        /// </summary>
        /// <param name="name">Name of the resource as used in shaders.</param>
        /// <param name="sparseStorage">Whether to use a sparse set, which provides safe element removal while preserving buffer packing.</param>
        /// <param name="resizable">Whether to auto-grow the buffer when capacity is reached.</param>
        /// <param name="dynamic">Whether the buffer will be updated frequently.</param>
        /// <param name="capacity">How many elements the buffer can hold.</param>
        /// <typeparam name="T"></typeparam>
        public void AddStructuredBuffer<T>(
            BufferName name,
            bool sparseStorage = false,
            bool resizable = true,
            bool dynamic = true,
            uint capacity = 256) where T : unmanaged, IEquatable<T>
        {
            var buffer = new StructuredBuffer<T>(name.Value, resizable, dynamic, capacity, 64);
            services.AddSingleton(buffer);
            services.AddSingleton<IResourceUploader>(buffer);

            if (sparseStorage)
                services.AddSingleton(new SparseSet<T>(buffer));
        }

        public void AddSnapshotBuffer<T>(string name, uint capacity = 256) where T : unmanaged
        {
            var buffer = new SnapshotBuffer<T>(name, capacity);
            services.AddSingleton(buffer);
            services.AddSingleton<IResourceUploader>(buffer);
        }

        public void AddWritableBuffer<T>(string name, uint elementCount = 1) where T : unmanaged
        {
            services.AddSingleton(sp => new WritableBufferSpec<T>(
                name, elementCount, sp.GetRequiredService<GpuReadback<T>>()));
            services.AddSingleton<IResourceUploader>(sp => sp.GetRequiredService<WritableBufferSpec<T>>());
        }
        
        public IServiceCollection AddRenderer()
        {
            if (services.Any(descriptor => descriptor.ServiceType == typeof(RendererCoreRegistration)))
                return services;

            services.AddSingleton<RendererCoreRegistration>();
            services.AddSingleton<PrecompiledShaderLibrary>();

            services.TryAddSingleton<IGpuTimer, NullGpuTimer>();
#if PROFILING
            services.AddStructuredBuffer<ShaderCounterBuffer>();
            services.AddSingleton<IShaderCounterReadback>(sp => sp.GetRequiredService<ShaderCounterBuffer>());
#endif
            services.AddSingleton<RenderPassFactory>();
            services.AddSingleton<RenderGraphPipelineFactory>();
            services.AddSingleton<RenderGraphFactory>();
            services.AddSingleton<RenderWindow>();
            services.AddSingleton(typeof(GpuReadback<>));
            services.AddSingleton<ImGuiHost>();
            services.AddSingleton<RenderGraphHost>();
            services.AddSingleton<RenderDebugSettings>();
            services.AddStructuredBuffer<CameraProvider>();
            services.AddSingleton<RaycastService>();
            services.AddSingleton<SceneLights>();
            services.AddSingleton<IResourceUploader>(sp => new LightBufferUploader(
                LightBufferUploader.ResourceName,
                sp.GetRequiredService<SceneLights>()));
            services.AddWritableBuffer<Gpu.RaycastHit>(Gpu.Bindings.Raycast.RaycastHits);
            services.AddOptions<TonemappingOptions>()
                .BindConfiguration(TonemappingOptions.Section)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddOptions<CameraOptions>()
                .BindConfiguration(CameraOptions.Section)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddSingleton<MaterialLibrary>();
            services.AddSingleton<MeshTransformLibrary>();

            services.AddSingleton<IOptions<RenderGraphSpec>>(sp =>
            {
                RendererOptions options = sp.GetRequiredService<IOptions<RendererOptions>>().Value;
                IRenderer[] renderers = [.. sp.GetServices<IRenderer>()];

                IRenderer renderer = renderers.FirstOrDefault(candidate => string.Equals(candidate.Name, options.ActiveRenderer, StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidOperationException($"Renderer '{options.ActiveRenderer}' is not registered. Available renderers: {string.Join(", ", renderers.Select(candidate => candidate.Name))}.");

                var specBuilder = new RenderGraphSpecBuilder();
                renderer.ConfigureRenderGraph(specBuilder);
                specBuilder.AddPass<TonemapPass>();
                specBuilder.AddPass<RaycastPass>();

                foreach (RenderGraphContribution contribution in sp.GetServices<RenderGraphContribution>())
                    contribution.Configure(specBuilder);

                specBuilder.Present(Tonemap.Color);
                return Options.Create(specBuilder.Build());
            });

            return services;
        }

        public IServiceCollection AddRenderer(IRenderer renderer)
        {
            services.AddRenderer();
            renderer.ConfigureServices(services);
            services.AddSingleton(renderer);
            return services;
        }

        public IServiceCollection AddRenderer<T>() where T : class, IRenderer, new()
        {
            return services.AddRenderer(new T());
        }

        public IServiceCollection AddRenderer(Action<RenderGraphSpecBuilder> configureGraph)
        {
            services.AddRenderer();
            services.AddSingleton(new RenderGraphContribution(configureGraph));
            return services;
        }
    }
}
