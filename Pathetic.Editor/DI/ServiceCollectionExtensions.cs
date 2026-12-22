using Microsoft.Extensions.DependencyInjection;
using Pathetic.Editor.Progress;

namespace Pathetic.Editor.DI;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddEditor()
        {
            services.AddSingleton<EditorMenu>();
            services.AddSingleton<SlowTaskService>();
            services.AddSingleton<ProgressOverlay>();
            services.AddSingleton<EditorRegistry>();
            services.AddSingleton<EditorHost>();
            return services;
        }
    }
}
