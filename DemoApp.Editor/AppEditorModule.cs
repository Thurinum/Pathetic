using Microsoft.Extensions.DependencyInjection;
using Pathetic.EditorHost;

namespace Pathetic.App.Editor;

public sealed class AppEditorModule : IEditorModule
{
    public void ConfigureServices(IServiceCollection services) => services.AddAppEditor();
}
