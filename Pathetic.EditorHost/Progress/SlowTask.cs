namespace Pathetic.EditorHost.Progress;

public delegate void SlowTaskValueGetter(ref int value);

public sealed class SlowTask(
    string name,
    SlowTaskValueGetter updateValue,
    int maxValue,
    string? unit)
{
    public bool IsComplete => _value >= maxValue;
    public bool IsCancelled { get; private set; }
    public float Value01 { get; private set; }
    public void Cancel() => IsCancelled = true;

    public string Label => unit is null
        ? $"{name} - {(int)Math.Round(Value01 * 100)}%"
        : $"{name} - {_value}/{maxValue} {unit}";

    private int _value;

    public void Update()
    {
        if (!IsCancelled)
            updateValue(ref _value);

        int max = Math.Max(maxValue, 1);
        _value = Math.Clamp(_value, 0, max);
        Value01 = Math.Clamp(_value / (float)max, 0.0f, 1.0f);
    }
}
