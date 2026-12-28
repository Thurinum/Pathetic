using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pathetic.Editor.ImGui.Progress;
using Pathetic.Renderer;

namespace Pathetic.Editor.ImGui.DI;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddEditorImGui()
        {
            services.AddSingleton<ImGuiHost>();
            services.Replace(ServiceDescriptor.Singleton<IInputCapture>(sp => sp.GetRequiredService<ImGuiHost>()));
            services.AddSingleton<ImGuiEditorMenu>();
            services.AddSingleton<ImGuiEditorUiRenderer>();
            services.AddSingleton<ProgressOverlay>();
            services.AddSingleton<ImGuiEditorHost>();
            return services;
        }
    }
}
