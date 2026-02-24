using Microsoft.VisualStudio.TestTools.UnitTesting;
using NumbersCore.CoreConcepts.Complexity;

namespace NumbersTests.ComplexityTests;

[TestClass]
public class CSpaceTests
{
    [TestMethod]
    public void IntegerSpaceCreation()
    {
        var space = CSpace.Integer(-100, 100);
        Assert.AreEqual(1, space.Dims);
        Assert.AreEqual("integer", space.Name);
        Assert.AreEqual(+1, space.Axes[0].Direction);
        Assert.AreEqual(-100.0, space.Axes[0].MinBound);
        Assert.AreEqual(100.0, space.Axes[0].MaxBound);
        Assert.AreEqual(1L, space.Axes[0].TicksPerUnit);
        Assert.AreEqual(1, space.Algebra.Length); // value*value -> value
    }

    [TestMethod]
    public void SegmentSpaceCreation()
    {
        var space = CSpace.Segment(-100, 100, resolution: 10);
        Assert.AreEqual(2, space.Dims);
        Assert.AreEqual("segment", space.Name);

        // First axis: unot (direction = -1)
        Assert.AreEqual("unot", space.Axes[0].Name);
        Assert.AreEqual(-1, space.Axes[0].Direction);

        // Second axis: unit (direction = +1)
        Assert.AreEqual("unit", space.Axes[1].Name);
        Assert.AreEqual(+1, space.Axes[1].Direction);

        // 4 algebra entries for complex multiplication
        Assert.AreEqual(4, space.Algebra.Length);
    }

    [TestMethod]
    public void ProportionSpaceCreation()
    {
        var space = CSpace.Proportion(100);
        Assert.AreEqual(1, space.Dims);
        Assert.AreEqual(0.0, space.Axes[0].MinBound);
        Assert.AreEqual(1.0, space.Axes[0].MaxBound);
        Assert.AreEqual(100L, space.Axes[0].TicksPerUnit);
    }

    [TestMethod]
    public void ModularSpaceCreation()
    {
        var space = CSpace.Modular(12);
        Assert.AreEqual(1, space.Dims);
        Assert.IsTrue(space.Axes[0].IsCyclic);
        Assert.AreEqual(12.0, space.Axes[0].CyclePeriod);
        Assert.AreEqual(0.0, space.Axes[0].MinBound);
        Assert.AreEqual(11.0, space.Axes[0].MaxBound);
    }

    [TestMethod]
    public void QuaternionSpaceCreation()
    {
        var space = CSpace.Quaternion();
        Assert.AreEqual(4, space.Dims);
        Assert.AreEqual("quaternion", space.Name);
        Assert.AreEqual(+1, space.Axes[0].Direction); // 1
        Assert.AreEqual(-1, space.Axes[1].Direction); // i
        Assert.AreEqual(-1, space.Axes[2].Direction); // j
        Assert.AreEqual(-1, space.Axes[3].Direction); // k
        Assert.AreEqual(16, space.Algebra.Length);     // 4x4 multiplication table
    }

    [TestMethod]
    public void SplitComplexSpaceCreation()
    {
        var space = CSpace.SplitComplex();
        Assert.AreEqual(2, space.Dims);
        Assert.AreEqual(4, space.Algebra.Length);
        // j*j -> +1 (not -1 like complex)
        var jj = space.Algebra.First(e => e.Left == 0 && e.Right == 0);
        Assert.AreEqual(+1, jj.Sign);
        Assert.AreEqual(1, jj.Target); // goes to real axis
    }

    [TestMethod]
    public void DualNumberSpaceCreation()
    {
        var space = CSpace.DualNumber();
        Assert.AreEqual(2, space.Dims);
        // epsilon*epsilon -> 0 (nilpotent)
        var ee = space.Algebra.First(e => e.Left == 0 && e.Right == 0);
        Assert.AreEqual(0, ee.Sign); // nilpotent!
    }

    [TestMethod]
    public void ZeroAndOneValues()
    {
        var space = CSpace.Segment();
        var zero = space.Zero();
        var one = space.One();

        Assert.AreEqual(0.0, zero.Components[0]);
        Assert.AreEqual(0.0, zero.Components[1]);
        Assert.IsTrue(zero.IsZero);

        Assert.AreEqual(0.0, one.Components[0]); // unot = 0
        Assert.AreEqual(1.0, one.Components[1]); // unit = 1
        Assert.IsFalse(one.IsZero);
    }

    [TestMethod]
    public void DegreesOfFreedomTests()
    {
        var space = CSpace.Segment();
        Assert.AreEqual(2, space.DegreesOfFreedom());
        Assert.AreEqual(1, space.DegreesOfFreedom(new HashSet<int> { 0 }));
        Assert.AreEqual(0, space.DegreesOfFreedom(new HashSet<int> { 0, 1 }));
    }

    [TestMethod]
    public void MergeSpacesTest()
    {
        var xSpace = CSpace.Integer(-100, 100);
        var ySpace = CSpace.Integer(-100, 100);

        var merged = CSpace.Merge(xSpace, ySpace);
        Assert.AreEqual(2, merged.Dims);
        Assert.AreEqual(2, merged.Algebra.Length); // 1 from each internal
        Assert.AreEqual("integer×integer", merged.Name);

        // First axis from xSpace, second from ySpace (shifted)
        Assert.AreEqual(+1, merged.Axes[0].Direction);
        Assert.AreEqual(+1, merged.Axes[1].Direction);
    }

    [TestMethod]
    public void MergeSpacesWithCrossAlgebra()
    {
        var a = CSpace.Integer();
        var b = CSpace.Integer();

        var cross = new[] { new AlgebraEntry(0, 1, 0, +1) }; // a*b -> a
        var merged = CSpace.Merge(a, b, cross);
        Assert.AreEqual(3, merged.Algebra.Length); // 1 + 1 + 1 cross
    }

    [TestMethod]
    public void ProjectAndEmbedTest()
    {
        var space2D = CSpace.Segment();
        var space1D = CSpace.Integer();

        // Embed 1D into 2D (put integer on the unit axis)
        var intVal = new CValue(space1D, new[] { 5.0 });
        var embedded = CSpace.Embed(intVal, space2D, new[] { 1 }); // axis 0 -> axis 1 (unit)
        Assert.AreEqual(0.0, embedded.Components[0]); // unot = 0
        Assert.AreEqual(5.0, embedded.Components[1]); // unit = 5

        // Project 2D back to 1D (extract the unit axis)
        var segVal = new CValue(space2D, new[] { 3.0, 7.0 });
        var projected = CSpace.Project(segVal, space1D, new[] { 1 }); // axis 0 -> source axis 1
        Assert.AreEqual(7.0, projected.Components[0]); // got the unit value
    }

    [TestMethod]
    public void ValueFactoryMethodTest()
    {
        var space = CSpace.Segment();
        var val = space.Value(2.0, 6.0);
        Assert.AreEqual(2.0, val.Components[0]); // unot
        Assert.AreEqual(6.0, val.Components[1]); // unit
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void ValueFactoryWrongDimsThrows()
    {
        var space = CSpace.Segment();
        space.Value(1.0, 2.0, 3.0); // 3 components for a 2D space
    }
}
