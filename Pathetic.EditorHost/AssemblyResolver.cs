using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace Pathetic.EditorHost;

public sealed class AssemblyResolver : IDisposable
{
    private readonly List<(string Directory, AssemblyDependencyResolver Resolver)> _resolvers = [];
    private bool _disposed;

    public AssemblyResolver()
    {
        AssemblyLoadContext.Default.Resolving += OnResolvingAssembly;
        AssemblyLoadContext.Default.ResolvingUnmanagedDll += OnResolvingUnmanagedDll;
    }

    public Assembly LoadAppAssembly(string assemblyPath, string fallbackDirectory)
    {
        Add(assemblyPath, fallbackDirectory);
        return AssemblyLoadContext.Default.LoadFromAssemblyPath(assemblyPath);
    }

    public Assembly LoadEditorAssembly(string assemblyPath, string fallbackDirectory)
    {
        Add(assemblyPath, fallbackDirectory);
        AssemblyName candidateName = AssemblyName.GetAssemblyName(assemblyPath);
        Assembly? assembly = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(loaded => string.Equals(loaded.GetName().Name, candidateName.Name, StringComparison.OrdinalIgnoreCase));
        return assembly ?? AssemblyLoadContext.Default.LoadFromAssemblyPath(assemblyPath);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        AssemblyLoadContext.Default.Resolving -= OnResolvingAssembly;
        AssemblyLoadContext.Default.ResolvingUnmanagedDll -= OnResolvingUnmanagedDll;
    }

    private void Add(string assemblyPath, string fallbackDirectory)
    {
        string directory = Path.GetDirectoryName(assemblyPath) ?? fallbackDirectory;
        _resolvers.Add((directory, new AssemblyDependencyResolver(assemblyPath)));
    }

    private Assembly? OnResolvingAssembly(AssemblyLoadContext context, AssemblyName name)
    {
        foreach ((string directory, AssemblyDependencyResolver resolver) in _resolvers)
        {
            string? path = resolver.ResolveAssemblyToPath(name);

            if (path is null && name.Name is not null)
            {
                string candidate = Path.Combine(directory, name.Name + ".dll");
                if (File.Exists(candidate))
                    path = candidate;
            }

            if (path is not null)
                return context.LoadFromAssemblyPath(path);
        }

        return null;
    }

    private IntPtr OnResolvingUnmanagedDll(Assembly assembly, string name)
    {
        foreach ((_, AssemblyDependencyResolver resolver) in _resolvers)
        {
            string? path = resolver.ResolveUnmanagedDllToPath(name);
            if (path is not null)
                return NativeLibrary.Load(path);
        }

        return IntPtr.Zero;
    }
}
