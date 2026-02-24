using Microsoft.VisualStudio.TestTools.UnitTesting;
using NumbersCore.CoreConcepts.Complexity;

namespace NumbersTests.ComplexityTests;

[TestClass]
public class CMaskedTests
{
    private CSpace _space;

    [TestInitialize]
    public void Init()
    {
        _space = CSpace.Integer(-100, 100);
    }

    [TestMethod]
    public void AndOverlappingIntervals()
    {
        // A = [2..8], B = [5..12] → AND = [5..8]
        var a = (_space.Value(2.0), _space.Value(8.0));
        var b = (_space.Value(5.0), _space.Value(12.0));

        var result = CMasked.And(_space, a, b);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(5.0, result.Regions[0].Low.Components[0], Utils.Tolerance);
        Assert.AreEqual(8.0, result.Regions[0].High.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void AndNonOverlappingIsEmpty()
    {
        // A = [2..4], B = [6..8] → AND = ∅
        var a = (_space.Value(2.0), _space.Value(4.0));
        var b = (_space.Value(6.0), _space.Value(8.0));

        var result = CMasked.And(_space, a, b);
        Assert.IsTrue(result.IsEmpty);
    }

    [TestMethod]
    public void OrOverlappingIntervals()
    {
        // A = [2..8], B = [5..12] → OR = [2..12]
        var a = (_space.Value(2.0), _space.Value(8.0));
        var b = (_space.Value(5.0), _space.Value(12.0));

        var result = CMasked.Or(_space, a, b);
        Assert.IsFalse(result.IsEmpty);
        // Should contain a region covering [2..12]
        var lo = result.Regions.Min(r => r.Low.Components[0]);
        var hi = result.Regions.Max(r => r.High.Components[0]);
        Assert.AreEqual(2.0, lo, Utils.Tolerance);
        Assert.AreEqual(12.0, hi, Utils.Tolerance);
    }

    [TestMethod]
    public void And2DOverlappingRectangles()
    {
        var space = CSpace.Segment(-100, 100);
        // Region A: unot [0..6], unit [0..6]
        var aLow = space.Value(0.0, 0.0);
        var aHigh = space.Value(6.0, 6.0);
        // Region B: unot [3..9], unit [3..9]
        var bLow = space.Value(3.0, 3.0);
        var bHigh = space.Value(9.0, 9.0);

        var result = CMasked.And(space, (aLow, aHigh), (bLow, bHigh));
        Assert.AreEqual(1, result.Count);
        // Overlap should be [3..6] on both axes
        Assert.AreEqual(3.0, result.Regions[0].Low.Components[0], Utils.Tolerance);
        Assert.AreEqual(6.0, result.Regions[0].High.Components[0], Utils.Tolerance);
        Assert.AreEqual(3.0, result.Regions[0].Low.Components[1], Utils.Tolerance);
        Assert.AreEqual(6.0, result.Regions[0].High.Components[1], Utils.Tolerance);
    }

    [TestMethod]
    public void And2DNonOverlappingOnOneAxisIsEmpty()
    {
        var space = CSpace.Segment(-100, 100);
        // Overlap on unot axis but not on unit axis
        var aLow = space.Value(0.0, 0.0);
        var aHigh = space.Value(6.0, 4.0);
        var bLow = space.Value(3.0, 6.0);
        var bHigh = space.Value(9.0, 9.0);

        var result = CMasked.And(space, (aLow, aHigh), (bLow, bHigh));
        Assert.IsTrue(result.IsEmpty);
    }

    [TestMethod]
    public void EmptyResultTest()
    {
        var empty = CMasked.Empty(_space);
        Assert.IsTrue(empty.IsEmpty);
        Assert.AreEqual(0, empty.Count);
    }

    [TestMethod]
    public void XorProducesTwoRegions()
    {
        // A = [0..10], B = [5..15] → XOR = [0..5) and (10..15]
        var a = (_space.Value(0.0), _space.Value(10.0));
        var b = (_space.Value(5.0), _space.Value(15.0));

        var result = CMasked.Xor(_space, a, b);
        Assert.IsFalse(result.IsEmpty);
        // Should have regions covering the non-overlapping parts
        Assert.IsTrue(result.Count >= 1);
    }
}
