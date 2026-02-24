using Microsoft.VisualStudio.TestTools.UnitTesting;
using NumbersCore.CoreConcepts.Complexity;
using NumbersCore.Utils;

namespace NumbersTests.ComplexityTests;

[TestClass]
public class CValueTests
{
    private CSpace _segmentSpace;
    private CSpace _integerSpace;

    [TestInitialize]
    public void Init()
    {
        _segmentSpace = CSpace.Segment(-100, 100, resolution: 10);
        _integerSpace = CSpace.Integer(-1000, 1000);
    }

    // ================================================================
    //  SEGMENT SPACE ←→ PRANGE EQUIVALENCE
    //  The segment algebra table must produce the same results as PRange.
    // ================================================================

    [TestMethod]
    public void SegmentAdditionMatchesPRange()
    {
        // PRange: (2,6) + (1,3) = UnitValue + UnitValue, UnotValue + UnotValue
        // In PRange, operator+ adds UnitValue and UnotValue separately
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 }); // 2i + 6
        var b = new CValue(_segmentSpace, new[] { 1.0, 3.0 }); // 1i + 3

        var pr_a = new PRange(2.0, 6.0);
        var pr_b = new PRange(1.0, 3.0);
        var pr_result = pr_a + pr_b;

        var result = a + b;
        Assert.AreEqual(pr_result.Start, result.Components[0], Utils.Tolerance); // unot
        Assert.AreEqual(pr_result.End, result.Components[1], Utils.Tolerance);   // unit
    }

    [TestMethod]
    public void SegmentMultiplicationMatchesPRange()
    {
        // PRange(2,6) * PRange(1,3) = (2*3 + 6*1, 6*3 - 2*1) = (12, 16)
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var b = new CValue(_segmentSpace, new[] { 1.0, 3.0 });

        var pr_a = new PRange(2.0, 6.0);
        var pr_b = new PRange(1.0, 3.0);
        var pr_result = pr_a * pr_b;

        var result = a * b;
        Assert.AreEqual(pr_result.Start, result.Components[0], Utils.Tolerance); // unot = ad+bc = 2*3+6*1 = 12
        Assert.AreEqual(pr_result.End, result.Components[1], Utils.Tolerance);   // unit = ac-bd = 6*3-2*1 = 16
    }

    [TestMethod]
    public void SegmentSquareMatchesPRange()
    {
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var pr_a = new PRange(2.0, 6.0);
        var pr_sq = PRange.Square(pr_a);

        var sq = a.Square();
        Assert.AreEqual(pr_sq.Start, sq.Components[0], Utils.Tolerance);
        Assert.AreEqual(pr_sq.End, sq.Components[1], Utils.Tolerance);
    }

    [TestMethod]
    public void SegmentDivisionMatchesPRange()
    {
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var b = new CValue(_segmentSpace, new[] { 1.0, 3.0 });

        var pr_a = new PRange(2.0, 6.0);
        var pr_b = new PRange(1.0, 3.0);
        var pr_result = pr_a / pr_b;

        var result = a / b;
        Assert.AreEqual(pr_result.Start, result.Components[0], Utils.Tolerance);
        Assert.AreEqual(pr_result.End, result.Components[1], Utils.Tolerance);
    }

    [TestMethod]
    public void SegmentNegationMatchesPRange()
    {
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var pr_a = new PRange(2.0, 6.0);
        var pr_neg = -pr_a;

        var neg = -a;
        Assert.AreEqual(pr_neg.Start, neg.Components[0], Utils.Tolerance);
        Assert.AreEqual(pr_neg.End, neg.Components[1], Utils.Tolerance);
    }

    [TestMethod]
    public void SegmentConjugateTest()
    {
        // Conjugate negates inverted-direction (unot) axis
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var conj = a.Conjugate();
        Assert.AreEqual(-2.0, conj.Components[0], Utils.Tolerance); // unot negated
        Assert.AreEqual(6.0, conj.Components[1], Utils.Tolerance);  // unit unchanged
    }

    [TestMethod]
    public void SegmentMagnitudeSquaredTest()
    {
        // |a+bi|² = a² + b² for complex. |6+2i|² = 36+4 = 40
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var magSq = a.MagnitudeSquared();
        Assert.AreEqual(40.0, magSq, Utils.Tolerance);
    }

    [TestMethod]
    public void SegmentMagnitudeMatchesPRangeAbs()
    {
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var pr_a = new PRange(2.0, 6.0);
        Assert.AreEqual(PRange.Abs(pr_a), a.Magnitude(), Utils.Tolerance);
    }

    [TestMethod]
    public void SegmentInverseTimesOriginalIsOne()
    {
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var inv = a.Inverse();
        var product = a * inv;

        Assert.AreEqual(0.0, product.Components[0], Utils.Tolerance); // unot ≈ 0
        Assert.AreEqual(1.0, product.Components[1], Utils.Tolerance); // unit ≈ 1
    }

    [TestMethod]
    public void SegmentPow2MatchesPRange()
    {
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var pr_a = new PRange(2.0, 6.0);
        var pr_pow = PRange.Pow(pr_a, 2.0);

        var pow = CValue.Pow(a, 2.0);
        Assert.AreEqual(pr_pow.Start, pow.Components[0], 0.01);
        Assert.AreEqual(pr_pow.End, pow.Components[1], 0.01);
    }

    [TestMethod]
    public void SegmentPow3MatchesPRange()
    {
        var a = new CValue(_segmentSpace, new[] { 1.0, 2.0 });
        var pr_a = new PRange(1.0, 2.0);
        var pr_pow = PRange.Pow(pr_a, 3.0);

        var pow = CValue.Pow(a, 3.0);
        Assert.AreEqual(pr_pow.Start, pow.Components[0], 0.01);
        Assert.AreEqual(pr_pow.End, pow.Components[1], 0.01);
    }

    [TestMethod]
    public void SegmentScalarMultiply()
    {
        // Multiplying by a scalar: embed scalar on unit axis, then complex multiply.
        // (2i + 6) * 3 = PRange(2,6) * PRange(0,3) = (2*3+6*0, 6*3-2*0) = (6, 18)
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var pr_a = new PRange(2.0, 6.0);
        var pr_result = pr_a * 3.0;

        var result = a * 3.0;
        Assert.AreEqual(pr_result.Start, result.Components[0], Utils.Tolerance);
        Assert.AreEqual(pr_result.End, result.Components[1], Utils.Tolerance);
    }

    // ================================================================
    //  INTEGER SPACE TESTS
    // ================================================================

    [TestMethod]
    public void IntegerAddition()
    {
        var a = new CValue(_integerSpace, new[] { 7.0 });
        var b = new CValue(_integerSpace, new[] { 3.0 });
        var result = a + b;
        Assert.AreEqual(10.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void IntegerMultiplication()
    {
        var a = new CValue(_integerSpace, new[] { 7.0 });
        var b = new CValue(_integerSpace, new[] { 3.0 });
        var result = a * b;
        Assert.AreEqual(21.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void IntegerDivision()
    {
        var a = new CValue(_integerSpace, new[] { 21.0 });
        var b = new CValue(_integerSpace, new[] { 3.0 });
        var result = a / b;
        Assert.AreEqual(7.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void IntegerPower()
    {
        var a = new CValue(_integerSpace, new[] { 3.0 });
        var result = CValue.Pow(a, 4.0);
        Assert.AreEqual(81.0, result.Components[0], Utils.Tolerance);
    }

    // ================================================================
    //  QUATERNION SPACE TESTS
    // ================================================================

    [TestMethod]
    public void QuaternionISquaredIsNegativeOne()
    {
        var space = CSpace.Quaternion();
        // i = [0, 1, 0, 0]  (axes: 1, i, j, k)
        var i = new CValue(space, new[] { 0.0, 1.0, 0.0, 0.0 });
        var iSq = i * i;
        // i² = -1, so result should be [-1, 0, 0, 0]
        Assert.AreEqual(-1.0, iSq.Components[0], Utils.Tolerance);
        Assert.AreEqual(0.0, iSq.Components[1], Utils.Tolerance);
        Assert.AreEqual(0.0, iSq.Components[2], Utils.Tolerance);
        Assert.AreEqual(0.0, iSq.Components[3], Utils.Tolerance);
    }

    [TestMethod]
    public void QuaternionJSquaredIsNegativeOne()
    {
        var space = CSpace.Quaternion();
        var j = new CValue(space, new[] { 0.0, 0.0, 1.0, 0.0 });
        var jSq = j * j;
        Assert.AreEqual(-1.0, jSq.Components[0], Utils.Tolerance);
        Assert.AreEqual(0.0, jSq.Components[1], Utils.Tolerance);
        Assert.AreEqual(0.0, jSq.Components[2], Utils.Tolerance);
        Assert.AreEqual(0.0, jSq.Components[3], Utils.Tolerance);
    }

    [TestMethod]
    public void QuaternionITimesJIsK()
    {
        var space = CSpace.Quaternion();
        var i = new CValue(space, new[] { 0.0, 1.0, 0.0, 0.0 });
        var j = new CValue(space, new[] { 0.0, 0.0, 1.0, 0.0 });
        var ij = i * j;
        // i*j = k = [0, 0, 0, 1]
        Assert.AreEqual(0.0, ij.Components[0], Utils.Tolerance);
        Assert.AreEqual(0.0, ij.Components[1], Utils.Tolerance);
        Assert.AreEqual(0.0, ij.Components[2], Utils.Tolerance);
        Assert.AreEqual(1.0, ij.Components[3], Utils.Tolerance);
    }

    [TestMethod]
    public void QuaternionJTimesIIsNegativeK()
    {
        var space = CSpace.Quaternion();
        var i = new CValue(space, new[] { 0.0, 1.0, 0.0, 0.0 });
        var j = new CValue(space, new[] { 0.0, 0.0, 1.0, 0.0 });
        var ji = j * i;
        // j*i = -k = [0, 0, 0, -1]  (non-commutative!)
        Assert.AreEqual(0.0, ji.Components[0], Utils.Tolerance);
        Assert.AreEqual(0.0, ji.Components[1], Utils.Tolerance);
        Assert.AreEqual(0.0, ji.Components[2], Utils.Tolerance);
        Assert.AreEqual(-1.0, ji.Components[3], Utils.Tolerance);
    }

    [TestMethod]
    public void QuaternionInverseTimesOriginalIsOne()
    {
        var space = CSpace.Quaternion();
        var q = new CValue(space, new[] { 1.0, 2.0, 3.0, 4.0 });
        var inv = q.Inverse();
        var product = q * inv;

        Assert.AreEqual(1.0, product.Components[0], 0.001); // scalar ≈ 1
        Assert.AreEqual(0.0, product.Components[1], 0.001); // i ≈ 0
        Assert.AreEqual(0.0, product.Components[2], 0.001); // j ≈ 0
        Assert.AreEqual(0.0, product.Components[3], 0.001); // k ≈ 0
    }

    // ================================================================
    //  SPLIT-COMPLEX TESTS
    // ================================================================

    [TestMethod]
    public void SplitComplexJSquaredIsPlusOne()
    {
        var space = CSpace.SplitComplex();
        // j = [1, 0] (axes: j, 1)
        var j = new CValue(space, new[] { 1.0, 0.0 });
        var jSq = j * j;
        // j² = +1, so result should be [0, 1]
        Assert.AreEqual(0.0, jSq.Components[0], Utils.Tolerance); // j component
        Assert.AreEqual(1.0, jSq.Components[1], Utils.Tolerance); // real component
    }

    // ================================================================
    //  DUAL NUMBER TESTS
    // ================================================================

    [TestMethod]
    public void DualNumberEpsilonSquaredIsZero()
    {
        var space = CSpace.DualNumber();
        // ε = [1, 0] (axes: ε, 1)
        var eps = new CValue(space, new[] { 1.0, 0.0 });
        var epsSq = eps * eps;
        // ε² = 0
        Assert.AreEqual(0.0, epsSq.Components[0], Utils.Tolerance);
        Assert.AreEqual(0.0, epsSq.Components[1], Utils.Tolerance);
    }

    [TestMethod]
    public void DualNumberMultiplication()
    {
        var space = CSpace.DualNumber();
        // (2 + 3ε) * (4 + 5ε) = 8 + (10+12)ε + 15ε² = 8 + 22ε
        var a = new CValue(space, new[] { 3.0, 2.0 }); // 3ε + 2
        var b = new CValue(space, new[] { 5.0, 4.0 }); // 5ε + 4
        var result = a * b;
        Assert.AreEqual(22.0, result.Components[0], Utils.Tolerance); // ε component: 2*5 + 3*4 = 22
        Assert.AreEqual(8.0, result.Components[1], Utils.Tolerance);  // real: 2*4 + 3*5*0 = 8
    }

    // ================================================================
    //  MODULAR SPACE TESTS
    // ================================================================

    [TestMethod]
    public void ModularAdditionWraps()
    {
        var space = CSpace.Modular(12); // clock arithmetic
        var a = new CValue(space, new[] { 10.0 });
        var b = new CValue(space, new[] { 5.0 });
        var result = a + b;
        Assert.AreEqual(3.0, result.Components[0], Utils.Tolerance); // 15 mod 12 = 3
    }

    // ================================================================
    //  TICK CONVERSION
    // ================================================================

    [TestMethod]
    public void TickConversionRoundtrip()
    {
        var space = CSpace.Segment(-100, 100, resolution: 10);
        var original = new CValue(space, new[] { 2.5, 6.3 });
        var ticks = original.ToTicks();
        var restored = CValue.FromTicks(space, ticks);

        Assert.AreEqual(25L, ticks[0]); // 2.5 * 10
        Assert.AreEqual(63L, ticks[1]); // 6.3 * 10
        Assert.AreEqual(original.Components[0], restored.Components[0], Utils.Tolerance);
        Assert.AreEqual(original.Components[1], restored.Components[1], Utils.Tolerance);
    }

    // ================================================================
    //  UNIT/UNOT ACCESSORS
    // ================================================================

    [TestMethod]
    public void UnitUnotAccessors()
    {
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        Assert.AreEqual(6.0, a.UnitValue, Utils.Tolerance);
        Assert.AreEqual(2.0, a.UnotValue, Utils.Tolerance);
    }

    // ================================================================
    //  SNAP
    // ================================================================

    [TestMethod]
    public void SnapClampsToBounds()
    {
        var space = CSpace.Integer(0, 100);
        var val = new CValue(space, new[] { 150.0 });
        var snapped = val.Snap();
        Assert.AreEqual(100.0, snapped.Components[0], Utils.Tolerance);

        var val2 = new CValue(space, new[] { -50.0 });
        var snapped2 = val2.Snap();
        Assert.AreEqual(0.0, snapped2.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void SnapQuantizesToResolution()
    {
        var space = CSpace.Proportion(4); // 4 ticks per unit → values at 0, 0.25, 0.5, 0.75, 1.0
        var val = new CValue(space, new[] { 0.3 });
        var snapped = val.Snap();
        Assert.AreEqual(0.25, snapped.Components[0], Utils.Tolerance); // rounds to nearest tick
    }

    // ================================================================
    //  NORMALIZE
    // ================================================================

    [TestMethod]
    public void NormalizeProducesUnitMagnitude()
    {
        var a = new CValue(_segmentSpace, new[] { 3.0, 4.0 });
        var norm = a.Normalize();
        Assert.AreEqual(1.0, norm.Magnitude(), 0.001);
    }

    // ================================================================
    //  DISTANCE
    // ================================================================

    [TestMethod]
    public void DistanceTest()
    {
        var a = new CValue(_segmentSpace, new[] { 0.0, 0.0 });
        var b = new CValue(_segmentSpace, new[] { 3.0, 4.0 });
        Assert.AreEqual(5.0, CValue.Distance(a, b), Utils.Tolerance);
    }

    // ================================================================
    //  EQUALITY
    // ================================================================

    [TestMethod]
    public void EqualityTest()
    {
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var b = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var c = new CValue(_segmentSpace, new[] { 2.0, 7.0 });

        Assert.AreEqual(a, b);
        Assert.AreNotEqual(a, c);
        Assert.IsTrue(a == b);
        Assert.IsTrue(a != c);
    }

    [TestMethod]
    public void CloneTest()
    {
        var a = new CValue(_segmentSpace, new[] { 2.0, 6.0 });
        var b = a.Clone();
        Assert.AreEqual(a, b);
        // Modifying clone shouldn't affect original
        b.Components[0] = 99.0;
        Assert.AreNotEqual(a.Components[0], b.Components[0]);
    }
}
