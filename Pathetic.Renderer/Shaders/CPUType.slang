module CPUType;

[__AttributeUsage(_AttributeTargets.Struct)]
public struct CPUTypeAttribute
{
    string uniqueName = "";
}

[__AttributeUsage(_AttributeTargets.Struct)]
public struct CPUTypeRefAttribute
{
    string Namespace = "";
}
