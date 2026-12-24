using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.EditorHost;

public sealed class EditorRegistry(IServiceProvider services, EditorMenu menu)
{
    private readonly List<Editor> _editors = [];

    public void RegisterAssembly(Assembly assembly)
    {
        foreach (Type type in assembly.GetTypes())
        {
            if (type.IsAbstract || type.IsGenericTypeDefinition || !typeof(Editor).IsAssignableFrom(type))
                continue;

            Editor editor = (Editor)ActivatorUtilities.CreateInstance(services, type);

            if (TargetType(type) is { } targetType)
                editor.BindTarget(services.GetRequiredService(targetType));

            _editors.Add(editor);

            if (editor.MenuPath is { } path)
                menu.Register(path);
        }

        _editors.Sort((left, right) => string.CompareOrdinal(left.MenuPath, right.MenuPath));
    }

    public void Draw(Scene scene)
    {
        foreach (Editor editor in _editors)
        {
            if (!ReferenceEquals(editor.Scene, scene))
            {
                editor.Scene = scene;
                editor.OnSceneChanged();
            }

            if (editor.MenuPath is { } path && menu.IsOpen(path))
                editor.Draw();
        }
    }

    private static Type? TargetType(Type editorType)
    {
        for (Type? type = editorType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Editor<>))
                return type.GetGenericArguments()[0];
        }

        return null;
    }
}
