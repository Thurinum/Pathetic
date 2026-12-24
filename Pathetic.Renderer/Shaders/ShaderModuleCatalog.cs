using System.Reflection;

namespace Pathetic.Renderer.Shaders;

public readonly record struct ShaderModuleRegistration(ShaderModule Module, Assembly Assembly);

public sealed class ShaderModuleCatalog
{
    private readonly Dictionary<string, ShaderModuleRegistration> _modules = new(StringComparer.Ordinal);
    private readonly HashSet<Assembly> _scanned = [];
    private readonly Lock _lock = new();

    public ShaderModuleRegistration Get(string moduleName)
    {
        lock (_lock)
        {
            if (_modules.TryGetValue(moduleName, out ShaderModuleRegistration registration))
                return registration;

            ScanLoadedAssemblies();

            if (_modules.TryGetValue(moduleName, out registration))
                return registration;

            throw new InvalidOperationException($"No precompiled shader module named '{moduleName}'.");
        }
    }

    private void ScanLoadedAssemblies()
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic || !_scanned.Add(assembly))
                continue;

            if (assembly.GetCustomAttribute<ShaderModuleAssemblyAttribute>() is null)
                continue;

            IShaderModuleSource source = CreateSource(assembly);

            foreach (ShaderModule module in source.GetModules())
            {
                if (_modules.TryGetValue(module.Name, out ShaderModuleRegistration existing))
                {
                    throw new InvalidOperationException(
                        $"Shader module '{module.Name}' is defined in both '{existing.Assembly.GetName().Name}' and '{assembly.GetName().Name}'. Shader module names must be unique across assemblies.");
                }

                _modules.Add(module.Name, new ShaderModuleRegistration(module, assembly));
            }
        }
    }

    private static IShaderModuleSource CreateSource(Assembly assembly)
    {
        Type? sourceType = GetLoadableTypes(assembly)
            .FirstOrDefault(type => !type.IsAbstract && !type.IsInterface && typeof(IShaderModuleSource).IsAssignableFrom(type));

        if (sourceType is null)
            throw new InvalidOperationException($"Shader assembly '{assembly.GetName().Name}' is marked with {nameof(ShaderModuleAssemblyAttribute)} but contains no {nameof(IShaderModuleSource)} implementation.");

        if (Activator.CreateInstance(sourceType) is not IShaderModuleSource source)
            throw new InvalidOperationException($"Shader module source '{sourceType.FullName}' in assembly '{assembly.GetName().Name}' could not be created.");

        return source;
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>();
        }
    }
}
