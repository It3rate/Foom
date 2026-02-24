namespace NumbersCore.CoreConcepts.Complexity;

/// <summary>
/// One axis of a complexity space: a bounded path with direction and resolution.
/// Generalizes what BasisFocal + MinMaxFocal do for a single dimension.
/// direction = +1 is "normal" (like the unit/real axis in PRange).
/// direction = -1 is "inverted" (like the unot/imaginary axis in PRange).
/// </summary>
public struct Axis
{
    public string Name { get; }
    public int Direction { get; }
    public double MinBound { get; set; }
    public double MaxBound { get; set; }
    public long TicksPerUnit { get; set; }
    public bool IsCyclic { get; set; }
    public double CyclePeriod { get; set; }

    public bool HasMinBound => !double.IsNaN(MinBound);
    public bool HasMaxBound => !double.IsNaN(MaxBound);

    public Axis(string name, int direction,
        double minBound = double.NaN, double maxBound = double.NaN,
        long ticksPerUnit = 1, bool isCyclic = false, double cyclePeriod = 0.0)
    {
        Name = name;
        Direction = direction;
        MinBound = minBound;
        MaxBound = maxBound;
        TicksPerUnit = ticksPerUnit;
        IsCyclic = isCyclic;
        CyclePeriod = cyclePeriod;
    }

    public override string ToString() =>
        $"{Name}({(Direction == 1 ? "+" : "-")}, [{(HasMinBound ? MinBound.ToString("0.##") : "?")}..{(HasMaxBound ? MaxBound.ToString("0.##") : "?")}])";
}
