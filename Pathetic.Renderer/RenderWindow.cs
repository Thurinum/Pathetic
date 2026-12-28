using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NeoVeldrid;
using NeoVeldrid.Sdl2;
using NeoVeldrid.StartupUtilities;

namespace Pathetic.Renderer;

public sealed partial class RenderWindow(IOptions<RendererOptions> options, ILogger<RenderWindow> logger) : IDisposable
{
    private Sdl2Window? _window;
    private Texture? _headlessTarget;
    private GraphicsDevice? _device;
    private CommandList? _cmd;
    private Fence? _submitFence;
    private bool _disposed;
    private uint _headlessFrames;

    public bool IsHeadless => options.Value.Headless;
    public bool Exists => IsHeadless
        ? options.Value.HeadlessFrames == 0 || _headlessFrames < options.Value.HeadlessFrames
        : _window is { Exists: true };
    public bool CanRender => IsHeadless || _window is { Exists: true, WindowState: not (WindowState.Minimized or WindowState.Hidden) };
    public int Width => IsHeadless ? (int)(_headlessTarget?.Width ?? options.Value.WindowWidth) : _window?.Width ?? 0;
    public int Height => IsHeadless ? (int)(_headlessTarget?.Height ?? options.Value.WindowHeight) : _window?.Height ?? 0;
    public Sdl2Window? Window => _window;
    public uint FramebufferWidth => IsHeadless ? _headlessTarget?.Width ?? options.Value.WindowWidth : _device?.SwapchainFramebuffer.ColorTargets[0].Target.Width ?? 0;
    public uint FramebufferHeight => IsHeadless ? _headlessTarget?.Height ?? options.Value.WindowHeight : _device?.SwapchainFramebuffer.ColorTargets[0].Target.Height ?? 0;
    public Texture TargetTexture => IsHeadless
        ? _headlessTarget ?? throw new InvalidOperationException("RenderWindow is not initialized.")
        : _device?.SwapchainFramebuffer?.ColorTargets[0].Target ?? throw new InvalidOperationException("RenderWindow is not initialized.");
    public PixelFormat TargetFormat => TargetTexture.Format;
    public string? HeadlessOutputPath => string.IsNullOrWhiteSpace(options.Value.HeadlessOutput)
        ? null
        : Path.GetFullPath(options.Value.HeadlessOutput);
    public GraphicsDevice Device => _device ?? throw new InvalidOperationException("RenderWindow is not initialized.");
    public CommandList CommandList => _cmd ?? throw new InvalidOperationException("RenderWindow is not initialized.");
    public event Action? Resized;

    [Profile]
    public void Initialize()
    {
        var config = options.Value;

        GraphicsDeviceOptions deviceOptions = new()
        {
            PreferStandardClipSpaceYDirection = true,
            PreferDepthRangeZeroToOne = true,
            SyncToVerticalBlank = config.VSync,
        };

        if (config.Headless)
        {
            _device = GraphicsDevice.CreateVulkan(deviceOptions);
            _headlessTarget = _device.ResourceFactory.CreateTexture(new TextureDescription(
                config.WindowWidth,
                config.WindowHeight,
                1,
                1,
                1,
                PixelFormat.B8_G8_R8_A8_UNorm,
                TextureUsage.Sampled | TextureUsage.Storage | TextureUsage.RenderTarget,
                TextureType.Texture2D));
            LogDevice(logger, _device.DeviceName, _device.VendorName);
            _cmd = _device.ResourceFactory.CreateCommandList();
            return;
        }

        WindowCreateInfo windowDescription = new()
        {
            X = config.X,
            Y = config.Y,
            WindowWidth = (int)config.WindowWidth,
            WindowHeight = (int)config.WindowHeight,
            WindowTitle = config.WindowTitle
        };

        NeoVeldridStartup.CreateWindowAndGraphicsDevice
        (
            windowDescription,
            deviceOptions,
            GraphicsBackend.Vulkan,
            out _window,
            out _device
        );

        LogDevice(logger, _device.DeviceName, _device.VendorName);

        _window.Resized += OnWindowResized;
        _cmd = _device.ResourceFactory.CreateCommandList();
    }

    [Profile(Frame = true)]
    public InputSnapshot PumpEvents()
    {
        return IsHeadless ? EmptyInputSnapshot.Instance : _window!.PumpEvents();
    }

    public void BeginFrame()
    {
        CommandList.Begin();
        if (!IsHeadless)
            CommandList.SetFramebuffer(Device.SwapchainFramebuffer); // for imgui
    }

    public void EndFrame()
    {
        CommandList.End();

        if (_submitFence is { } fence)
        {
            _submitFence = null;
            Device.SubmitCommands(CommandList, fence);
        }
        else
        {
            Device.SubmitCommands(CommandList);
        }

        if (IsHeadless)
        {
            Device.WaitForIdle();
            _headlessFrames++;
        }
        else
        {
            Device.SwapBuffers(Device.MainSwapchain);
        }
    }

    internal void SignalOnSubmit(Fence fence)
    {
        if (_submitFence is not null)
            throw new InvalidOperationException("Only one readback fence can be signaled per frame.");

        _submitFence = fence;
    }

    public byte[] ReadTargetPixels()
    {
        Texture target = TargetTexture;
        uint width = target.Width;
        uint height = target.Height;
        uint rowBytes = width * 4;
        byte[] pixels = new byte[checked(rowBytes * height)];
        ResourceFactory factory = Device.ResourceFactory;

        using Texture staging = factory.CreateTexture(new TextureDescription(
            width,
            height,
            1,
            1,
            1,
            target.Format,
            TextureUsage.Staging,
            TextureType.Texture2D));
        using CommandList commandList = factory.CreateCommandList();

        commandList.Begin();
        commandList.CopyTexture(target, staging);
        commandList.End();
        Device.SubmitCommands(commandList);
        Device.WaitForIdle();

        MappedResource mapped = Device.Map(staging, MapMode.Read);
        try
        {
            for (uint y = 0; y < height; y++)
            {
                Marshal.Copy(
                    mapped.Data + (int)(y * mapped.RowPitch),
                    pixels,
                    (int)(y * rowBytes),
                    (int)rowBytes);
            }
        }
        finally
        {
            Device.Unmap(staging);
        }

        return pixels;
    }

    public void SaveHeadlessOutput()
    {
        string? path = HeadlessOutputPath;
        if (path is null)
            return;

        string? directory = Path.GetDirectoryName(path);
        if (directory is not null)
            Directory.CreateDirectory(directory);

        byte[] pixels = ReadTargetPixels();
        int width = (int)TargetTexture.Width;
        int height = (int)TargetTexture.Height;
        WritePng(path, pixels, width, height);
        LogHeadlessSaved(logger, path);
    }

    private static void WritePng(string path, byte[] bgra, int width, int height)
    {
        byte[] raw = new byte[height * (1 + width * 4)];
        for (int y = 0; y < height; y++)
        {
            int rowOffset = y * (1 + width * 4);
            raw[rowOffset] = 0;
            int sourceOffset = y * width * 4;
            for (int x = 0; x < width; x++)
            {
                int s = sourceOffset + x * 4;
                int d = rowOffset + 1 + x * 4;
                raw[d + 0] = bgra[s + 2];
                raw[d + 1] = bgra[s + 1];
                raw[d + 2] = bgra[s + 0];
                raw[d + 3] = bgra[s + 3];
            }
        }

        using FileStream stream = File.Create(path);
        stream.Write([137, 80, 78, 71, 13, 10, 26, 10]);

        byte[] header = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0, 4), (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4, 4), (uint)height);
        header[8] = 8;
        header[9] = 6;
        WritePngChunk(stream, "IHDR", header);

        using MemoryStream compressed = new();
        using (ZLibStream deflate = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
            deflate.Write(raw);
        WritePngChunk(stream, "IDAT", compressed.ToArray());
        WritePngChunk(stream, "IEND", []);
    }

    private static void WritePngChunk(Stream stream, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)data.Length);
        stream.Write(length);

        byte[] typeBytes = Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);

        uint crc = Crc32(typeBytes, data);
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        stream.Write(crcBytes);
    }

    private static uint Crc32(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFF;

        foreach (byte value in type)
            crc = UpdateCrc32(crc, value);

        foreach (byte value in data)
            crc = UpdateCrc32(crc, value);

        return ~crc;
    }

    private static uint UpdateCrc32(uint crc, byte value)
    {
        crc ^= value;
        for (int i = 0; i < 8; i++)
            crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1;

        return crc;
    }

    private void OnWindowResized()
    {
        if (IsHeadless || !CanRender || Width <= 0 || Height <= 0)
            return;

        Device.ResizeMainWindow((uint)Width, (uint)Height);
        Resized?.Invoke();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_device is null)
            return;

        _device.WaitForIdle();
        _cmd?.Dispose();
        _headlessTarget?.Dispose();
        _device.Dispose();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Device: {DeviceName} ({VendorName})")]
    private static partial void LogDevice(ILogger logger, string deviceName, string vendorName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Saved headless texture to {Path}")]
    private static partial void LogHeadlessSaved(ILogger logger, string path);
}
