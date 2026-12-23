using System.Globalization;
using System.Text;
using Pathetic.Renderer.Shaders.Generator.Diagnostics;
using Pathetic.Renderer.Shaders.Generator.Generation;
using Pathetic.Renderer.Shaders.Generator.Models;
using Prowl.Slang;
using Attribute = Prowl.Slang.Attribute;

namespace Pathetic.Renderer.Shaders.Generator.Compilation;

internal static class SlangReflectionMapper
{
    private const string CpuTypeAttributeName = "CPUType";
    private const string CpuTypeRefAttributeName = "CPUTypeRef";
    private const string LayoutProbePrefix = "__pathetic_cpu_type_layout_probe_";
    private const DeclKind SlangEnumDeclKind = (DeclKind)7;
    private const TypeKind SlangEnumKind = (TypeKind)20;

    private static readonly Dictionary<ScalarType, string> ScalarTypes = new()
    {
        [ScalarType.Float32] = "float",
        [ScalarType.Float64] = "double",
        [ScalarType.Int32] = "int",
        [ScalarType.UInt32] = "uint",
        [ScalarType.Int64] = "long",
        [ScalarType.UInt64] = "ulong",
        [ScalarType.Int16] = "short",
        [ScalarType.UInt16] = "ushort",
        [ScalarType.Int8] = "sbyte",
        [ScalarType.UInt8] = "byte",
        [ScalarType.Bool] = "bool",
    };

    private static readonly Dictionary<uint, string> VectorTypes = new()
    {
        [2] = "global::System.Numerics.Vector2",
        [3] = "global::System.Numerics.Vector3",
        [4] = "global::System.Numerics.Vector4",
    };

    public static void CollectTopLevelEnumNames(Module module, HashSet<string> names)
    {
        foreach (DeclReflection declaration in module.GetModuleReflection().Children)
        {
            if (declaration.Kind == SlangEnumDeclKind && !string.IsNullOrWhiteSpace(declaration.Name))
                names.Add(declaration.Name);
        }
    }

    public static void CollectTopLevelCpuTypeNames(Module module, HashSet<string> names)
    {
        foreach (DeclReflection declaration in module.GetModuleReflection().Children)
        {
            if (declaration.Kind == DeclKind.Struct && ReadCpuTypeAttribute(declaration.Type) is { } cpuType)
                names.Add(cpuType.Name);
        }
    }

    public static ModuleModel ReadModule(Session session, ShaderSource source, Module module, PipelineModel? pipeline)
    {
        List<ResourceBinding> bindings = [];
        List<(DeclReflection Declaration, CpuTypeAttribute Attribute)> cpuTypes = [];
        List<EnumModel> enums = [];

        foreach (DeclReflection declaration in module.GetModuleReflection().Children)
        {
            if (declaration.Kind == DeclKind.Struct)
            {
                TypeReflection type = declaration.Type;

                if (ReadCpuTypeAttribute(type) is not { } cpuType)
                    continue;

                if (ReadCpuTypeRefAttribute(type) is not null)
                    throw new ShaderCompilerException($"Struct '{type.Name}' cannot use both [CPUType] and [CPUTypeRef].");

                cpuTypes.Add((declaration, cpuType));
            }
            else if (declaration.Kind == SlangEnumDeclKind)
            {
                if (ReadEnum(source, declaration) is { } enumModel)
                    enums.Add(enumModel);
            }
            else if (declaration.Kind == DeclKind.Variable)
            {
                VariableReflection variable = declaration.AsVariable();

                if (GetBindingKind(variable.Type) is { } kind)
                {
                    string? primitiveType = kind is BindingKind.Buffer or BindingKind.MutableBuffer
                        ? ReadPrimitiveBindingTypeName(variable.Type)
                        : null;
                    bindings.Add(new ResourceBinding(variable.Name, kind, primitiveType));
                }
            }
        }

        List<TypeModel> types = ReadCpuTypes(session, source, cpuTypes);

        return new ModuleModel(source.ModuleName, pipeline, bindings, types, enums);
    }

    public static PipelineModel ReadPipeline(ShaderReflection program)
    {
        (uint x, uint y, uint z) = program.EntryPoints.First().GetComputeThreadGroupSize();
        List<PipelineParameter> parameters = [];

        for (uint i = 0; i < program.ParameterCount; i++)
        {
            VariableLayoutReflection parameter = program.GetParameterByIndex(i);

            if (parameter.Category != ParameterCategory.DescriptorTableSlot)
                continue;

            BindingKind kind = GetBindingKind(parameter.Type)
                ?? throw new ShaderCompilerException($"Shader parameter '{parameter.Name}' is not a supported resource.");

            parameters.Add(new PipelineParameter(parameter.Name, kind, parameter.BindingIndex, parameter.BindingSpace));
        }

        return new PipelineModel(new ThreadGroupSize(x, y, z), parameters);
    }

    private static List<TypeModel> ReadCpuTypes(
        Session session,
        ShaderSource source,
        IReadOnlyList<(DeclReflection Declaration, CpuTypeAttribute Attribute)> cpuTypes)
    {
        List<TypeModel> types = [];

        if (cpuTypes.Count == 0)
            return types;

        StringBuilder probeSource = new(File.ReadAllText(source.Path));
        probeSource.AppendLine();

        for (int i = 0; i < cpuTypes.Count; i++)
            probeSource.AppendLine(string.Create(CultureInfo.InvariantCulture, $"StructuredBuffer<{cpuTypes[i].Declaration.Name}> {LayoutProbePrefix}{i};"));

        try
        {
            Module probeModule = session.LoadModuleFromSourceString(
                $"{source.ModuleName}__CpuTypeLayoutProbe",
                $"{source.Path}.layoutprobe.slang",
                probeSource.ToString(),
                out DiagnosticInfo diagnostics);
            SlangDiagnostics.ThrowIfErrors(diagnostics);

            Dictionary<string, TypeLayoutReflection> layouts = new(StringComparer.Ordinal);

            foreach (DeclReflection declaration in probeModule.GetModuleReflection().Children)
            {
                if (declaration.Kind != DeclKind.Variable)
                    continue;

                VariableReflection variable = declaration.AsVariable();

                if (!variable.Name.StartsWith(LayoutProbePrefix, StringComparison.Ordinal))
                    continue;

                TypeLayoutReflection layout = session.GetTypeLayout(variable.Type, 0, LayoutRules.Default, out diagnostics);
                SlangDiagnostics.ThrowIfErrors(diagnostics);

                TypeLayoutReflection? elementLayout = layout.ElementTypeLayout;

                if (elementLayout is null)
                    throw new ShaderCompilerException($"Failed to reflect the buffer layout of CPU type '{variable.Name}'.");

                layouts.Add(variable.Name, elementLayout.Value);
            }

            for (int i = 0; i < cpuTypes.Count; i++)
            {
                (DeclReflection declaration, CpuTypeAttribute attribute) = cpuTypes[i];

                if (!layouts.TryGetValue($"{LayoutProbePrefix}{i}", out TypeLayoutReflection layout))
                    throw new ShaderCompilerException($"Failed to reflect the buffer layout of CPU type '{declaration.Name}'.");

                types.Add(ReadCpuType(source, declaration, attribute, layout));
            }
        }
        catch (CompilationException exception)
        {
            throw new SlangDiagnosticException(DiagnosticFormatter.Format(exception.Message));
        }

        return types;
    }

    private static TypeModel ReadCpuType(ShaderSource source, DeclReflection declaration, CpuTypeAttribute cpuType, TypeLayoutReflection layout)
    {
        List<FieldModel> fields = [];

        foreach (VariableLayoutReflection fieldLayout in layout.Fields)
        {
            (string csType, string? enumName, string? nestedTypeName) = MapFieldType($"{source.ModuleName}.{declaration.Name}.{fieldLayout.Name}", fieldLayout);

            fields.Add(new FieldModel(fieldLayout.Name, (int)fieldLayout.GetOffset(), csType, enumName, nestedTypeName));
        }

        return new TypeModel(cpuType.Name, (int)layout.GetSize(ParameterCategory.Uniform), fields);
    }

    private static EnumModel? ReadEnum(ShaderSource source, DeclReflection declaration)
    {
        if (string.IsNullOrWhiteSpace(declaration.Name))
            return null;

        string enumName = $"{source.ModuleName}.{declaration.Name}";
        TypeReflection type = declaration.Type;
        ScalarType scalar = type.ElementType.ScalarType;
        string underlyingType = MapScalar(enumName, scalar);
        bool isUnsigned = scalar is ScalarType.UInt8 or ScalarType.UInt16 or ScalarType.UInt32 or ScalarType.UInt64;
        List<EnumCaseModel> cases = [];

        foreach (VariableReflection field in type.Fields)
            cases.Add(new EnumCaseModel(field.Name, field.GetDefaultValueInt()));

        return new EnumModel(declaration.Name, underlyingType, isUnsigned, HasFlagsAttribute(type), cases);
    }

    private static string? ReadPrimitiveBindingTypeName(TypeReflection type)
    {
        while (type.Kind == TypeKind.Array)
            type = type.ElementType;

        if (type.Kind is not (TypeKind.Resource or TypeKind.ShaderStorageBuffer or TypeKind.TextureBuffer))
            return null;

        if (type.ResourceShape != ResourceShape.StructuredBuffer)
            return null;

        TypeReflection elementType = type.ElementType;

        if (elementType.Kind != TypeKind.Struct)
            return null;

        if (ReadCpuTypeAttribute(elementType) is not { } cpuType)
            return null;

        if (!HasAttribute(elementType, "Primitive"))
            return null;

        return cpuType.Name;
    }

    private static bool HasAttribute(TypeReflection type, string name)
    {
        foreach (Attribute attribute in type.UserAttributes)
        {
            if (string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static bool HasFlagsAttribute(TypeReflection type)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(type.FindAttributeByName("Flags").Name);
        }
        catch (ArgumentNullException)
        {
            return false;
        }
    }

    private sealed record CpuTypeAttribute(string Name);

    private static CpuTypeAttribute? ReadCpuTypeAttribute(TypeReflection type)
    {
        foreach (Attribute attribute in type.UserAttributes)
        {
            if (!string.Equals(attribute.Name, CpuTypeAttributeName, StringComparison.OrdinalIgnoreCase))
                continue;

            string? uniqueName = ReadStringArgument(attribute, 0);
            return new CpuTypeAttribute(string.IsNullOrWhiteSpace(uniqueName) ? type.Name : uniqueName);
        }

        return null;
    }

    private static string? ReadCpuTypeRefAttribute(TypeReflection type)
    {
        foreach (Attribute attribute in type.UserAttributes)
        {
            if (!string.Equals(attribute.Name, CpuTypeRefAttributeName, StringComparison.OrdinalIgnoreCase))
                continue;

            string? ns = ReadStringArgument(attribute, 0);

            if (string.IsNullOrWhiteSpace(ns))
                throw new ShaderCompilerException($"Struct '{type.Name}' uses [CPUTypeRef] without a C# namespace.");

            return ns;
        }

        return null;
    }

    private static string? ReadStringArgument(Attribute attribute, uint index) =>
        attribute.ArgumentCount > index ? attribute.GetArgumentValueString(index) : null;

    private static (string CsType, string? EnumName, string? CpuTypeName) MapFieldType(string field, VariableLayoutReflection fieldLayout)
    {
        TypeReflection type = fieldLayout.Variable.Type;
        TypeLayoutReflection layout = fieldLayout.TypeLayout;

        return type.Kind switch
        {
            TypeKind.Scalar => (MapScalar(field, layout.ScalarType), null, null),
            TypeKind.Vector => (MapVector(field, layout), null, null),
            SlangEnumKind => (MapEnum(field, type), type.Name, null),
            TypeKind.Struct => MapStruct(field, type),
            _ => throw new ShaderCompilerException($"Field '{field}' uses unsupported Slang type '{type.Name}' (kind {type.Kind})."),
        };
    }

    private static (string CsType, string? EnumName, string? CpuTypeName) MapStruct(string field, TypeReflection type)
    {
        CpuTypeAttribute? cpuType = ReadCpuTypeAttribute(type);
        string? referenceNamespace = ReadCpuTypeRefAttribute(type);

        if (cpuType is not null && referenceNamespace is not null)
            throw new ShaderCompilerException($"Field '{field}' uses struct '{type.Name}', which cannot use both [CPUType] and [CPUTypeRef].");

        if (referenceNamespace is not null)
            return ($"global::{referenceNamespace}.{CSharpNames.Escape(type.Name)}", null, null);

        if (cpuType is null)
            throw new ShaderCompilerException($"Field '{field}' uses struct '{type.Name}', which is not marked [CPUType] or [CPUTypeRef].");

        return ($"global::{CSharpNames.GpuNamespace}.{CSharpNames.Escape(cpuType.Name)}", null, cpuType.Name);
    }

    private static string MapEnum(string field, TypeReflection type)
    {
        if (string.IsNullOrWhiteSpace(type.Name))
            throw new ShaderCompilerException($"Field '{field}' uses an unnamed enum type, which cannot be generated.");

        return $"global::{CSharpNames.GpuNamespace}.{CSharpNames.Escape(type.Name)}";
    }

    private static string MapScalar(string field, ScalarType scalar) =>
        ScalarTypes.TryGetValue(scalar, out string? type)
            ? type
            : throw new ShaderCompilerException($"Field '{field}' uses unsupported scalar '{scalar}'.");

    private static string MapVector(string field, TypeLayoutReflection layout)
    {
        if (layout.ScalarType != ScalarType.Float32 || !VectorTypes.TryGetValue(layout.ColumnCount, out string? type))
            throw new ShaderCompilerException($"Field '{field}' uses unsupported vector '{layout.ScalarType}{layout.ColumnCount}'.");

        return type;
    }

    private static BindingKind? GetBindingKind(TypeReflection type)
    {
        while (type.Kind == TypeKind.Array)
            type = type.ElementType;

        return type.Kind switch
        {
            TypeKind.ConstantBuffer => BindingKind.UniformBuffer,
            TypeKind.SamplerState => BindingKind.Sampler,
            TypeKind.Resource or TypeKind.ShaderStorageBuffer or TypeKind.TextureBuffer => GetResourceKind(type),
            TypeKind.ParameterBlock => throw new ShaderCompilerException($"Parameter blocks are not supported ('{type.FullName}')."),
            _ => null,
        };
    }

    private static BindingKind GetResourceKind(TypeReflection type)
    {
        bool writable = type.ResourceAccess is ResourceAccess.ReadWrite or ResourceAccess.RasterOrdered or ResourceAccess.Write or ResourceAccess.Append or ResourceAccess.Consume;

        return type.ResourceShape switch
        {
            ResourceShape.StructuredBuffer or ResourceShape.ByteAddressBuffer or ResourceShape.TextureBuffer => writable ? BindingKind.MutableBuffer : BindingKind.Buffer,
            ResourceShape.AccelerationStructure => throw new ShaderCompilerException($"Ray tracing acceleration structures are not supported ('{type.FullName}')."),
            ResourceShape.None or ResourceShape.Unknown => throw new ShaderCompilerException($"Unsupported resource shape '{type.ResourceShape}' ('{type.FullName}')."),
            _ => writable ? BindingKind.MutableTexture : BindingKind.Texture,
        };
    }
}
