using Microsoft.VisualStudio.TestTools.UnitTesting;
using NumbersCore.CoreConcepts.Complexity;

namespace NumbersTests.ComplexityTests;

[TestClass]
public class TensionTests
{
    [TestMethod]
    public void ValueWithinBoundsHasNoTension()
    {
        var space = CSpace.Integer(0, 100);
        var val = new CValue(space, new[] { 50.0 });
        var tension = Tension.Compute(val);

        Assert.IsTrue(tension.IsValid);
        Assert.AreEqual(0.0, tension.Total, Utils.Tolerance);
        Assert.AreEqual(0, tension.PerAxis[0].Direction);
    }

    [TestMethod]
    public void ValueAboveMaxHasTensionPushingDown()
    {
        var space = CSpace.Integer(0, 100);
        var val = new CValue(space, new[] { 120.0 });
        var tension = Tension.Compute(val);

        Assert.IsFalse(tension.IsValid);
        Assert.AreEqual(20.0, tension.Total, Utils.Tolerance);
        Assert.AreEqual(-1, tension.PerAxis[0].Direction); // push down
        Assert.AreEqual(20.0, tension.PerAxis[0].Magnitude, Utils.Tolerance);
    }

    [TestMethod]
    public void ValueBelowMinHasTensionPushingUp()
    {
        var space = CSpace.Integer(0, 100);
        var val = new CValue(space, new[] { -30.0 });
        var tension = Tension.Compute(val);

        Assert.IsFalse(tension.IsValid);
        Assert.AreEqual(30.0, tension.Total, Utils.Tolerance);
        Assert.AreEqual(+1, tension.PerAxis[0].Direction); // push up
        Assert.AreEqual(30.0, tension.PerAxis[0].Magnitude, Utils.Tolerance);
    }

    [TestMethod]
    public void MultidimensionalTension()
    {
        var space = CSpace.Segment(0, 10);
        // Both axes bounded [0..10]
        var val = new CValue(space, new[] { -5.0, 15.0 });
        var tension = Tension.Compute(val);

        Assert.IsFalse(tension.IsValid);
        // unot axis: -5 is 5 below min of 0
        Assert.AreEqual(5.0, tension.PerAxis[0].Magnitude, Utils.Tolerance);
        Assert.AreEqual(+1, tension.PerAxis[0].Direction);
        // unit axis: 15 is 5 above max of 10
        Assert.AreEqual(5.0, tension.PerAxis[1].Magnitude, Utils.Tolerance);
        Assert.AreEqual(-1, tension.PerAxis[1].Direction);
        // Total tension = 5 + 5 = 10
        Assert.AreEqual(10.0, tension.Total, Utils.Tolerance);
    }

    [TestMethod]
    public void ValidityScoreDecreasesWithTension()
    {
        var space = CSpace.Integer(0, 100);

        var inBounds = new CValue(space, new[] { 50.0 });
        var slightlyOut = new CValue(space, new[] { 101.0 });
        var wayOut = new CValue(space, new[] { 200.0 });

        var t1 = Tension.Compute(inBounds);
        var t2 = Tension.Compute(slightlyOut);
        var t3 = Tension.Compute(wayOut);

        Assert.AreEqual(1.0, t1.Validity, Utils.Tolerance); // perfect
        Assert.IsTrue(t2.Validity < t1.Validity);
        Assert.IsTrue(t3.Validity < t2.Validity);
        Assert.IsTrue(t3.Validity > 0); // never actually zero
    }

    [TestMethod]
    public void WorstAxisTest()
    {
        var space = CSpace.Segment(0, 10);
        var val = new CValue(space, new[] { -2.0, 50.0 }); // unot: 2 off, unit: 40 off
        var tension = Tension.Compute(val);

        Assert.AreEqual(1, tension.Worst.AxisIndex); // unit axis is worse
        Assert.AreEqual(40.0, tension.Worst.Magnitude, Utils.Tolerance);
    }

    [TestMethod]
    public void CValueComputeTensionConvenience()
    {
        var space = CSpace.Integer(0, 100);
        var val = new CValue(space, new[] { 50.0 });
        var tension = val.ComputeTension();
        Assert.IsTrue(tension.IsValid);
    }

    [TestMethod]
    public void UnboundedAxesNeverHaveTension()
    {
        var space = CSpace.Segment(); // default: NaN bounds
        var val = new CValue(space, new[] { 999999.0, -999999.0 });
        var tension = Tension.Compute(val);
        Assert.IsTrue(tension.IsValid);
        Assert.AreEqual(0.0, tension.Total, Utils.Tolerance);
    }

    [TestMethod]
    public void ProportionOutOfRangeDetected()
    {
        var space = CSpace.Proportion(100);
        // 1.2 is 0.2 past the max of 1.0
        var val = new CValue(space, new[] { 1.2 });
        var tension = Tension.Compute(val);
        Assert.IsFalse(tension.IsValid);
        Assert.AreEqual(0.2, tension.PerAxis[0].Magnitude, 0.001);
        Assert.AreEqual(-1, tension.PerAxis[0].Direction); // push down
    }
}
