using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using NeoVeldrid;

namespace Pathetic.Renderer.Buffers;

public sealed class GpuReadback<T>(RenderWindow window) : IDisposable where T : unmanaged
{
    private static readonly uint SizeInBytes = (uint)Unsafe.SizeOf<T>();
    private DeviceBuffer Staging => field ??= window.Device.ResourceFactory.CreateBuffer(new BufferDescription(SizeInBytes, BufferUsage.Staging));
    private Fence Fence => field ??= window.Device.ResourceFactory.CreateFence(false);
    private bool _disposed;
    public bool Pending { get; private set; }
    private DeviceBuffer Source
    {
        get => field ?? throw new InvalidOperationException($"{nameof(GpuReadback<>)} has no source buffer; call {nameof(Bind)} first.");
        set;
    }

    public void Bind(DeviceBuffer source)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (source.SizeInBytes < SizeInBytes)
            throw new ArgumentException($"{source.SizeInBytes} bytes is too small for a {typeof(T).Name}.", nameof(source));

        Source = source;
    }
    
    public void RecordCopy(CommandList cmd)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        Fence.Reset();
        cmd.CopyBuffer(Source, 0, Staging, 0, SizeInBytes);
        window.SignalOnSubmit(Fence);
        Pending = true;
    }

    public bool TryRead(out T value)
    {
        value = default;

        if (!Pending || _disposed || !Fence.Signaled)
            return false;

        GraphicsDevice device = window.Device;
        MappedResource mapped = device.Map(Staging, MapMode.Read);
        try
        {
            value = Marshal.PtrToStructure<T>(mapped.Data);
            Pending = false;
            return true;
        }
        finally
        {
            device.Unmap(Staging);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Fence.Dispose();
        Staging.Dispose();
    }
}
