using Microsoft.Extensions.DependencyInjection;
using Pathetic.App.Editor.DI;
using Pathetic.Editor;

namespace Pathetic.App.Editor;

public sealed class AppEditorModule : IEditorModule
{
    public void ConfigureServices(IServiceCollection services) => services.AddAppEditor();
}
