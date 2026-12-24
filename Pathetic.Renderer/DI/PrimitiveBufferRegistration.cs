using Microsoft.Extensions.DependencyInjection;
using Pathetic.Renderer.Shaders.Gpu;

namespace Pathetic.Renderer.DI;

internal interface IPrimitiveBufferRegistration
{
    void Register(IServiceCollection services);
}

internal sealed class PrimitiveBufferRegistration<T>(string bufferName) : IPrimitiveBufferRegistration
    where T : unmanaged, IEquatable<T>
{
    public void Register(IServiceCollection services) =>
        services.AddStructuredBuffer<T>(new BufferName(bufferName), sparseStorage: true);
}

internal sealed class PrimitiveBindingCatalog
{
    private readonly Dictionary<Type, string> _buffers = [];

    public bool Register(Type primitiveType, string bufferName)
    {
        if (_buffers.TryGetValue(primitiveType, out string? existing))
        {
            if (!string.Equals(existing, bufferName, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Primitive '{primitiveType.Name}' is bound to both '{existing}' and '{bufferName}'. Shared primitives must use one buffer name.");
            }

            return false;
        }

        _buffers.Add(primitiveType, bufferName);
        return true;
    }
}
