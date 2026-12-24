using Microsoft.Extensions.DependencyInjection;

namespace Pathetic.App.Editor;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppEditor()
        {
            services.AddSingleton<SelectionTool>();
            return services;
        }
    }
}
