using Microsoft.Extensions.DependencyInjection;
using Pathetic.Editor;

namespace Pathetic.App.Editor;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppEditor()
        {
            services.AddSingleton<SelectionTool>();
            services.AddSingleton<IEditorUpdate, ConvergenceProgress>();
            return services;
        }
    }
}
