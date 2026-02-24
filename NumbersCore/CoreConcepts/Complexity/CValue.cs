namespace NumbersCore.CoreConcepts.Complexity;

/// <summary>
/// A value living in a complexity space. Generalizes PRange from 2 doubles to N doubles.
///
/// components[i] is the value along axis i, in unit-scale.
/// certainty is how confident this value is (0 = unknown, 1 = certain).
///
/// For a 2D segment space, components[0]=unot (Start/imaginary) and
/// components[1]=unit (End/real), matching PRange exactly.
///
/// All operators create new CValues — the Components array is never mutated
/// through operator results.
/// </summary>
public struct CValue : IEquatable<CValue>
{
    public static readonly double Tolerance = 0.000000001;

    public CSpace Space { get; }
    public double[] Components { get; }
    public double Certainty { get; set; }

    public CValue(CSpace space, double[] components, double certainty = 1.0)
    {
        Space = space;
        Components = (double[])components.Clone(); // defensive copy
        Certainty = certainty;
    }

    public bool IsValid => Space != null && Components != null;
    public bool IsZero
    {
        get
        {
            if (!IsValid) return true;
            for (int i = 0; i < Space.Dims; i++)
                if (Math.Abs(Components[i]) > Tolerance) return false;
            return true;
        }
    }

    // ================================================================
    //  TICK CONVERSION (for storage, matches Focal's long positions)
    // ================================================================

    public long[] ToTicks()
    {
        var result = new long[Space.Dims];
        for (int i = 0; i < Space.Dims; i++)
            result[i] = (long)Math.Round(Components[i] * Space.Axes[i].TicksPerUnit);
        return result;
    }

    public static CValue FromTicks(CSpace space, long[] ticks)
    {
        var comps = new double[space.Dims];
        for (int i = 0; i < space.Dims; i++)
            comps[i] = (double)ticks[i] / space.Axes[i].TicksPerUnit;
        return new CValue(space, comps);
    }

    // ================================================================
    //  UNIT/UNOT ACCESSORS (compatibility with PRange)
    // ================================================================

    /// <summary>
    /// Value on the first direction=+1 axis (the "real" / "End" component).
    /// </summary>
    public double UnitValue
    {
        get
        {
            if (!IsValid) return 0.0;
            for (int i = 0; i < Space.Dims; i++)
                if (Space.Axes[i].Direction == 1) return Components[i];
            return 0.0;
        }
    }

    /// <summary>
    /// Value on the first direction=-1 axis (the "imaginary" / "Start" component).
    /// </summary>
    public double UnotValue
    {
        get
        {
            if (!IsValid) return 0.0;
            for (int i = 0; i < Space.Dims; i++)
                if (Space.Axes[i].Direction == -1) return Components[i];
            return 0.0;
        }
    }

    // ================================================================
    //  TENSION
    // ================================================================

    /// <summary>
    /// Compute how well this value fits its space's bounds.
    /// </summary>
    public Tension ComputeTension() => Tension.Compute(this);

    // ================================================================
    //  SNAP TO BOUNDS AND RESOLUTION
    // ================================================================

    /// <summary>
    /// Quantize to resolution, clamp to bounds, wrap cyclic axes.
    /// </summary>
    public CValue Snap()
    {
        var comps = new double[Space.Dims];
        for (int i = 0; i < Space.Dims; i++)
        {
            var ax = Space.Axes[i];
            // Quantize to resolution
            long tick = (long)Math.Round(Components[i] * ax.TicksPerUnit);
            comps[i] = (double)tick / ax.TicksPerUnit;
            // Clamp to bounds
            if (ax.HasMinBound)
                comps[i] = Math.Max(comps[i], ax.MinBound);
            if (ax.HasMaxBound)
                comps[i] = Math.Min(comps[i], ax.MaxBound);
            // Cyclic wrap
            if (ax.IsCyclic && ax.CyclePeriod > 0)
            {
                comps[i] = comps[i] % ax.CyclePeriod;
                if (comps[i] < 0) comps[i] += ax.CyclePeriod;
            }
        }
        return new CValue(Space, comps, Certainty);
    }

    // ================================================================
    //  ADDITION — always component-wise (structural in all spaces)
    // ================================================================

    public static CValue operator +(CValue a, CValue b)
    {
        var comps = new double[a.Space.Dims];
        for (int i = 0; i < a.Space.Dims; i++)
        {
            comps[i] = a.Components[i] + b.Components[i];
            if (a.Space.Axes[i].IsCyclic && a.Space.Axes[i].CyclePeriod > 0)
            {
                comps[i] = comps[i] % a.Space.Axes[i].CyclePeriod;
                if (comps[i] < 0) comps[i] += a.Space.Axes[i].CyclePeriod;
            }
        }
        return new CValue(a.Space, comps, Math.Min(a.Certainty, b.Certainty));
    }

    public static CValue operator -(CValue a)
    {
        var comps = new double[a.Space.Dims];
        for (int i = 0; i < a.Space.Dims; i++)
            comps[i] = -a.Components[i];
        return new CValue(a.Space, comps, a.Certainty);
    }

    public static CValue operator -(CValue a, CValue b) => a + (-b);

    // ================================================================
    //  MULTIPLICATION — the algebra table drives everything
    //
    //  For PRange, the hardcoded formula is:
    //    result.Start = a.Start*b.End + a.End*b.Start
    //    result.End   = a.End*b.End   - a.Start*b.Start
    //
    //  That IS this loop with the segment algebra table:
    //    (unit,unit)->unit(+1)   →  a.End*b.End * (+1)   → result.End
    //    (unot,unot)->unit(-1)   →  a.Start*b.Start * (-1) → result.End
    //    (unit,unot)->unot(+1)   →  a.End*b.Start * (+1)  → result.Start
    //    (unot,unit)->unot(+1)   →  a.Start*b.End * (+1)  → result.Start
    //
    //  For integers, the table is just: (0,0)->0(+1), giving a*b.
    //  For quaternions, 16 entries. Same loop, different table.
    // ================================================================

    public static CValue operator *(CValue a, CValue b)
    {
        var comps = new double[a.Space.Dims];
        foreach (var entry in a.Space.Algebra)
        {
            comps[entry.Target] += a.Components[entry.Left] * b.Components[entry.Right] * entry.Sign;
        }
        return new CValue(a.Space, comps, Math.Min(a.Certainty, b.Certainty));
    }

    public static CValue operator /(CValue a, CValue b) => a * Inverse(b);

    /// <summary>
    /// Multiply by a scalar, embedded as the unit value in the space.
    /// Matches PRange behavior: PRange * double creates PRange(0, value) and complex-multiplies.
    /// For a segment space, this gives the correct complex * real multiplication.
    /// </summary>
    public static CValue operator *(CValue a, double scalar)
    {
        var scalarVal = a.Space.One();
        // Scale the unit axis by the scalar
        for (int i = 0; i < a.Space.Dims; i++)
        {
            scalarVal.Components[i] *= scalar;
        }
        return a * scalarVal;
    }

    public static CValue operator *(double scalar, CValue a) => a * scalar;

    public static CValue operator /(CValue a, double scalar) => a * (1.0 / scalar);

    // ================================================================
    //  CONJUGATE — negate all axes with direction == -1
    // ================================================================

    /// <summary>
    /// Generalized conjugate: negate all inverted-direction (direction=-1) axes.
    /// For complex/segment: conjugate(a + bi) = a - bi.
    /// For quaternions: conjugate(a + bi + cj + dk) = a - bi - cj - dk.
    /// </summary>
    public static CValue Conjugate(CValue a)
    {
        var comps = new double[a.Space.Dims];
        for (int i = 0; i < a.Space.Dims; i++)
        {
            comps[i] = a.Space.Axes[i].Direction == -1
                ? -a.Components[i]
                : a.Components[i];
        }
        return new CValue(a.Space, comps, a.Certainty);
    }

    public CValue Conjugate() => Conjugate(this);

    // ================================================================
    //  MAGNITUDE
    // ================================================================

    /// <summary>
    /// Magnitude squared: a * conjugate(a), taking the scalar (direction=+1) components.
    /// For complex: |a+bi|² = a² + b².
    /// The product a*conj(a) should have all inverted-axis components cancel to ~0.
    /// </summary>
    public static double MagnitudeSquared(CValue a)
    {
        var product = a * Conjugate(a);
        double total = 0.0;
        for (int i = 0; i < a.Space.Dims; i++)
        {
            if (a.Space.Axes[i].Direction == 1)
                total += product.Components[i];
        }
        return total;
    }

    public double MagnitudeSquared() => MagnitudeSquared(this);
    public double Magnitude() => Math.Sqrt(Math.Abs(MagnitudeSquared(this)));

    /// <summary>
    /// Absolute value using the generalized formula (matches PRange.Abs).
    /// For complex: sqrt(real² + imag²).
    /// </summary>
    public static double Abs(CValue a) => a.Magnitude();

    // ================================================================
    //  INVERSE
    // ================================================================

    /// <summary>
    /// Multiplicative inverse: inv(a) = conjugate(a) / |a|².
    /// Works for any algebra where a * conjugate(a) is scalar
    /// (complex, quaternions, split-complex, dual numbers, etc.).
    /// </summary>
    public static CValue Inverse(CValue a)
    {
        var conj = Conjugate(a);
        var magSq = MagnitudeSquared(a);
        if (Math.Abs(magSq) < Tolerance)
            return a.Space.Zero(); // division by zero fallback
        var comps = new double[a.Space.Dims];
        for (int i = 0; i < a.Space.Dims; i++)
            comps[i] = conj.Components[i] / magSq;
        return new CValue(a.Space, comps, a.Certainty);
    }

    public CValue Inverse() => Inverse(this);
    public CValue Reciprocal() => Inverse(this);

    // ================================================================
    //  POWER — generalized polar decomposition
    // ================================================================

    /// <summary>
    /// Raise to a power. Matches PRange.Pow (lines 224-239).
    /// 1D: scalar power. 2D: polar form (magnitude + angle).
    /// Higher: repeated multiplication for integer powers.
    /// </summary>
    public static CValue Pow(CValue baseVal, double exponent)
    {
        if (exponent == 0) return baseVal.Space.One();
        if (baseVal.IsZero) return baseVal.Space.Zero();

        var mag = baseVal.Magnitude();
        if (mag < Tolerance) return baseVal.Space.Zero();

        // 1D: simple scalar power
        if (baseVal.Space.Dims == 1)
        {
            return new CValue(baseVal.Space, new[] { Math.Pow(baseVal.Components[0], exponent) }, baseVal.Certainty);
        }

        // 2D: polar form — matches PRange.Pow exactly
        if (baseVal.Space.Dims == 2)
        {
            int iAxis = -1, rAxis = -1;
            for (int i = 0; i < 2; i++)
            {
                if (baseVal.Space.Axes[i].Direction == -1) iAxis = i;
                else rAxis = i;
            }
            if (iAxis < 0 || rAxis < 0) { iAxis = 0; rAxis = 1; } // fallback

            double real = baseVal.Components[rAxis];
            double imag = baseVal.Components[iAxis];
            double angle = Math.Atan2(imag, real);
            double newMag = Math.Pow(mag, exponent);
            double newAngle = angle * exponent;

            if (baseVal.Space.Axes[iAxis].IsCyclic && baseVal.Space.Axes[iAxis].CyclePeriod > 0)
                newAngle = newAngle % baseVal.Space.Axes[iAxis].CyclePeriod;

            var comps = new double[2];
            comps[iAxis] = newMag * Math.Sin(newAngle);
            comps[rAxis] = newMag * Math.Cos(newAngle);
            return new CValue(baseVal.Space, comps, baseVal.Certainty);
        }

        // Higher dimensions: repeated multiplication for integer exponents
        if (Math.Abs(exponent - Math.Round(exponent)) < Tolerance && exponent > 0 && exponent < 100)
        {
            var result = baseVal.Space.One();
            int n = (int)Math.Round(exponent);
            for (int i = 0; i < n; i++)
                result = result * baseVal;
            return result;
        }

        throw new NotImplementedException(
            $"Non-integer power ({exponent}) not yet supported for {baseVal.Space.Dims}D spaces. " +
            "Requires generalized polar decomposition (Cayley-Dickson).");
    }

    /// <summary>
    /// Power with a CValue exponent (for complex exponentiation).
    /// Mirrors PRange.Pow(PRange value, PRange power).
    /// </summary>
    public static CValue Pow(CValue baseVal, CValue power)
    {
        if (power.IsZero) return baseVal.Space.One();
        if (baseVal.IsZero) return baseVal.Space.Zero();

        // For 2D spaces, full complex exponentiation: b^p = e^(p * ln(b))
        if (baseVal.Space.Dims == 2)
        {
            int iAxis = -1, rAxis = -1;
            for (int i = 0; i < 2; i++)
            {
                if (baseVal.Space.Axes[i].Direction == -1) iAxis = i;
                else rAxis = i;
            }
            if (iAxis < 0 || rAxis < 0) { iAxis = 0; rAxis = 1; }

            double real1 = baseVal.Components[rAxis];
            double imag1 = baseVal.Components[iAxis];
            double real2 = power.Components[rAxis];
            double imag2 = power.Components[iAxis];

            double mag = Abs(baseVal);
            double angle = Math.Atan2(imag1, real1);
            double newAngle = real2 * angle + imag2 * Math.Log(mag);
            double newMag = Math.Pow(mag, real2) * Math.Pow(Math.E, -imag2 * angle);

            var comps = new double[2];
            comps[iAxis] = newMag * Math.Sin(newAngle);
            comps[rAxis] = newMag * Math.Cos(newAngle);
            return new CValue(baseVal.Space, comps, Math.Min(baseVal.Certainty, power.Certainty));
        }

        // For 1D: just use the unit component as scalar exponent
        return Pow(baseVal, power.UnitValue);
    }

    public CValue Pow(double exponent) => Pow(this, exponent);
    public CValue Pow(CValue power) => Pow(this, power);
    public CValue Square() => this * this;

    // ================================================================
    //  NORMALIZE
    // ================================================================

    /// <summary>
    /// Normalize: divide by self, giving the unit-length version.
    /// Matches PRange.Normalize.
    /// </summary>
    public CValue Normalize()
    {
        var mag = Magnitude();
        if (mag < Tolerance) return Space.One();
        return this / mag;
    }

    /// <summary>
    /// Normalize then scale to match target's magnitude.
    /// Matches PRange.NormalizeTo.
    /// </summary>
    public CValue NormalizeTo(CValue target) => Normalize() * target;

    // ================================================================
    //  DISTANCE
    // ================================================================

    /// <summary>
    /// Distance between two values in the same space.
    /// Used for convergence checks.
    /// </summary>
    public static double Distance(CValue a, CValue b)
    {
        double sum = 0;
        for (int i = 0; i < a.Space.Dims; i++)
        {
            double d = a.Components[i] - b.Components[i];
            sum += d * d;
        }
        return Math.Sqrt(sum);
    }

    // ================================================================
    //  CLONE / EQUALITY
    // ================================================================

    public CValue Clone() => new CValue(Space, Components, Certainty);

    public bool Equals(CValue other)
    {
        if (!IsValid || !other.IsValid) return !IsValid && !other.IsValid;
        if (Space != other.Space) return false;
        if (Components.Length != other.Components.Length) return false;
        for (int i = 0; i < Components.Length; i++)
        {
            if (Math.Abs(Components[i] - other.Components[i]) > Tolerance) return false;
        }
        return true;
    }

    public static bool operator ==(CValue a, CValue b) => a.Equals(b);
    public static bool operator !=(CValue a, CValue b) => !a.Equals(b);

    public override bool Equals(object? obj) => obj is CValue other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            if (Components != null)
            {
                for (int i = 0; i < Components.Length; i++)
                    hash = hash * 31 + Components[i].GetHashCode();
            }
            return hash;
        }
    }

    public override string ToString()
    {
        if (!IsValid) return "[invalid]";
        var parts = new string[Space.Dims];
        for (int i = 0; i < Space.Dims; i++)
            parts[i] = $"{Components[i]:0.##}{Space.Axes[i].Name[0]}";
        return $"[{string.Join(", ", parts)}]";
    }
}
