using Microsoft.Extensions.DependencyInjection;

namespace Pathetic.App.Editor;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppEditor()
        {
            services.AddSingleton<SelectionInput>();
            services.AddSingleton(provider => provider.GetRequiredService<SelectionInput>().Context);
            services.AddSingleton<SelectionTool>();
            services.AddSingleton<Pathetic.Editor.IEditorUpdate>(provider => provider.GetRequiredService<SelectionTool>());
            services.AddSingleton<Pathetic.Editor.Editor, CameraEditor>();
            services.AddSingleton<Pathetic.Editor.Editor, SceneEditor>();
            services.AddSingleton<Pathetic.Editor.Editor, SelectionEditor>();
            return services;
        }
    }
}
