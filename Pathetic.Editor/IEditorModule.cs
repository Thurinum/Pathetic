using Microsoft.Extensions.DependencyInjection;

namespace Pathetic.Editor;

public interface IEditorModule
{
    void ConfigureServices(IServiceCollection services);
}
