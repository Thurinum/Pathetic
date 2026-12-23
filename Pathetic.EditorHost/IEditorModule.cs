using Microsoft.Extensions.DependencyInjection;

namespace Pathetic.EditorHost;

public interface IEditorModule
{
    void ConfigureServices(IServiceCollection services);
}
