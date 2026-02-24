namespace NumbersCore.CoreConcepts.Complexity;

/// <summary>
/// Per-axis tension: how far out of bounds a value is, and which direction to push.
/// Tension is error as first-class information — not a failure state, but an actionable signal.
/// "Where there is error/tension/surprise, there is a potential to learn."
/// </summary>
public readonly struct AxisTension
{
    public int AxisIndex { get; }

    /// <summary> 0 = within bounds, greater than 0 = distance outside. </summary>
    public double Magnitude { get; }

    /// <summary> +1 = value too low (push up), -1 = value too high (push down), 0 = fine. </summary>
    public int Direction { get; }

    public bool IsValid => Magnitude < CValue.Tolerance;

    public AxisTension(int axisIndex, double magnitude, int direction)
    {
        AxisIndex = axisIndex;
        Magnitude = magnitude;
        Direction = direction;
    }

    public override string ToString() =>
        Magnitude < CValue.Tolerance
            ? $"axis[{AxisIndex}]:ok"
            : $"axis[{AxisIndex}]:{Magnitude:0.##}({(Direction > 0 ? "↑" : "↓")})";
}

/// <summary>
/// Aggregate tension across all axes of a CValue.
/// Every value in a bounded space can be evaluated for how well it fits.
/// Out-of-bounds → tension, with a direction that says how to fix it.
///
/// This enables distributed intelligence: each space can detect error locally
/// and push toward correction without inspecting other spaces.
/// </summary>
public class Tension
{
    public static readonly Tension None = new Tension(Array.Empty<AxisTension>());

    public AxisTension[] PerAxis { get; }
    public double Total { get; }
    public bool IsValid { get; }

    public Tension(AxisTension[] perAxis)
    {
        PerAxis = perAxis;
        Total = 0;
        for (int i = 0; i < perAxis.Length; i++)
            Total += Math.Abs(perAxis[i].Magnitude);
        IsValid = Total < CValue.Tolerance;
    }

    /// <summary>
    /// The axis with the most tension (furthest out of bounds).
    /// </summary>
    public AxisTension Worst
    {
        get
        {
            if (PerAxis.Length == 0) return default;
            var worst = PerAxis[0];
            for (int i = 1; i < PerAxis.Length; i++)
            {
                if (Math.Abs(PerAxis[i].Magnitude) > Math.Abs(worst.Magnitude))
                    worst = PerAxis[i];
            }
            return worst;
        }
    }

    /// <summary>
    /// Validity as a 0..1 score. 1.0 when all in bounds, decreasing with tension.
    /// </summary>
    public double Validity => 1.0 / (1.0 + Total);

    /// <summary>
    /// Compute tension for a CValue against its space's bounds.
    /// </summary>
    public static Tension Compute(CValue val)
    {
        if (!val.IsValid) return None;

        var tensions = new AxisTension[val.Space.Dims];
        for (int i = 0; i < val.Space.Dims; i++)
        {
            var ax = val.Space.Axes[i];
            var v = val.Components[i];
            if (ax.HasMinBound && v < ax.MinBound)
                tensions[i] = new AxisTension(i, ax.MinBound - v, +1);
            else if (ax.HasMaxBound && v > ax.MaxBound)
                tensions[i] = new AxisTension(i, v - ax.MaxBound, -1);
            else
                tensions[i] = new AxisTension(i, 0.0, 0);
        }
        return new Tension(tensions);
    }

    public override string ToString()
    {
        if (IsValid) return "valid";
        return $"tension={Total:0.##} [{string.Join(", ", PerAxis.Where(t => !t.IsValid))}]";
    }
}
