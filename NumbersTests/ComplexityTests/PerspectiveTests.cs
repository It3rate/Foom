using Microsoft.VisualStudio.TestTools.UnitTesting;
using NumbersCore.CoreConcepts.Complexity;

namespace NumbersTests.ComplexityTests;

[TestClass]
public class PerspectiveTests
{
    [TestMethod]
    public void ReadFromSubstrateExtractsCorrectAxes()
    {
        var space = CSpace.Integer(0, 100);
        var val = new CValue(space, new[] { 50.0 });
        var perspective = new Perspective(space, val, 1.0);

        var substrate = new double[] { 42.0 };
        var read = perspective.ReadFromSubstrate(substrate);
        Assert.AreEqual(42.0, read.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ReadFromSubstrateWithAxisMap()
    {
        // Perspective maps local axis 0 to substrate index 2
        var space = CSpace.Integer(0, 100);
        var val = space.Value(50.0);
        var perspective = new Perspective(space, val, 1.0, new[] { 2 });

        var substrate = new double[] { 10.0, 20.0, 30.0 };
        var read = perspective.ReadFromSubstrate(substrate);
        Assert.AreEqual(30.0, read.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void NoPressureWhenWithinBounds()
    {
        var space = CSpace.Integer(0, 100);
        var val = space.Value(50.0);
        var perspective = new Perspective(space, val, 1.0);

        var substrate = new double[] { 50.0 };
        var pressure = perspective.ComputePressure(substrate);
        Assert.AreEqual(0.0, pressure[0], Utils.Tolerance);
    }

    [TestMethod]
    public void PressurePushesUpWhenBelowMin()
    {
        var space = CSpace.Integer(0, 100);
        var val = space.Value(50.0);
        var perspective = new Perspective(space, val, 1.0);

        // Substrate is at -20, which is 20 below min of 0
        var substrate = new double[] { -20.0 };
        var pressure = perspective.ComputePressure(substrate);
        Assert.IsTrue(pressure[0] > 0, "Pressure should push upward");
        Assert.AreEqual(20.0, pressure[0], Utils.Tolerance); // direction(+1) * magnitude(20) * confidence(1.0)
    }

    [TestMethod]
    public void PressurePushesDownWhenAboveMax()
    {
        var space = CSpace.Integer(0, 100);
        var val = space.Value(50.0);
        var perspective = new Perspective(space, val, 1.0);

        // Substrate is at 130, which is 30 above max of 100
        var substrate = new double[] { 130.0 };
        var pressure = perspective.ComputePressure(substrate);
        Assert.IsTrue(pressure[0] < 0, "Pressure should push downward");
        Assert.AreEqual(-30.0, pressure[0], Utils.Tolerance); // direction(-1) * magnitude(30) * confidence(1.0)
    }

    [TestMethod]
    public void ConfidenceScalesPressure()
    {
        var space = CSpace.Integer(0, 100);
        var val = space.Value(50.0);

        var weakPerspective = new Perspective(space, val, 0.25);
        var strongPerspective = new Perspective(space, val, 1.0);

        var substrate = new double[] { -20.0 }; // 20 below min
        var weakPressure = weakPerspective.ComputePressure(substrate);
        var strongPressure = strongPerspective.ComputePressure(substrate);

        Assert.AreEqual(5.0, weakPressure[0], Utils.Tolerance);  // 20 * 0.25
        Assert.AreEqual(20.0, strongPressure[0], Utils.Tolerance); // 20 * 1.0
    }

    [TestMethod]
    public void ResidualTensionMatchesDirect()
    {
        var space = CSpace.Integer(0, 100);
        var val = space.Value(50.0);
        var perspective = new Perspective(space, val, 1.0);

        var substrate = new double[] { 120.0 };
        var residual = perspective.ResidualTension(substrate);
        Assert.IsFalse(residual.IsValid);
        Assert.AreEqual(20.0, residual.Total, Utils.Tolerance);
    }

    [TestMethod]
    public void TwoAxisPerspectivePressure()
    {
        var space = CSpace.Segment(0, 10);
        var val = space.Value(5.0, 5.0);
        var perspective = new Perspective(space, val, 1.0);

        // unot=-5 (5 below min=0), unit=15 (5 above max=10)
        var substrate = new double[] { -5.0, 15.0 };
        var pressure = perspective.ComputePressure(substrate);

        Assert.IsTrue(pressure[0] > 0, "Unot pressure should push up");
        Assert.IsTrue(pressure[1] < 0, "Unit pressure should push down");
        Assert.AreEqual(5.0, pressure[0], Utils.Tolerance);
        Assert.AreEqual(-5.0, pressure[1], Utils.Tolerance);
    }

    [TestMethod]
    public void NegotiationConvergesForCompatiblePerspectives()
    {
        // Two perspectives that both want a value in [0..100]
        // Starting at -50, both should push toward 0
        var space = CSpace.Integer(0, 100);
        var p1 = new Perspective(space, space.Value(50.0), 1.0);
        var p2 = new Perspective(space, space.Value(50.0), 1.0);

        var (state, residuals) = Negotiation.Negotiate(
            new[] { p1, p2 },
            new double[] { -50.0 },
            maxIterations: 200,
            threshold: 0.01,
            damping: 0.3);

        // Should converge to within bounds
        Assert.IsTrue(state[0] >= -0.1, $"State should be near or within bounds, got {state[0]}");
    }

    [TestMethod]
    public void NegotiationWithConflictingPerspectives()
    {
        // P1 wants [0..10], P2 wants [20..30] on the same axis
        var space1 = CSpace.Integer(0, 10);
        var space2 = CSpace.Integer(20, 30);

        var p1 = new Perspective(space1, space1.Value(5.0), 1.0);
        var p2 = new Perspective(space2, space2.Value(25.0), 1.0);

        var (state, residuals) = Negotiation.Negotiate(
            new[] { p1, p2 },
            new double[] { 15.0 }, // start in the middle
            maxIterations: 200,
            threshold: 0.01,
            damping: 0.3);

        // Both perspectives pull equally — result should be near the gap
        // P1 pushes down (above max=10), P2 pushes up (below min=20)
        // They should balance somewhere between 10 and 20
        Assert.IsTrue(state[0] >= 9.0, $"State should be >= 9, got {state[0]}");
        Assert.IsTrue(state[0] <= 21.0, $"State should be <= 21, got {state[0]}");
    }

    [TestMethod]
    public void NegotiationWithUnequalConfidence()
    {
        // P1 (confidence=0.1) wants [0..10], P2 (confidence=1.0) wants [20..30]
        // P2 should dominate
        var space1 = CSpace.Integer(0, 10);
        var space2 = CSpace.Integer(20, 30);

        var p1 = new Perspective(space1, space1.Value(5.0), 0.1);
        var p2 = new Perspective(space2, space2.Value(25.0), 1.0);

        var (state, residuals) = Negotiation.Negotiate(
            new[] { p1, p2 },
            new double[] { 15.0 },
            maxIterations: 300,
            threshold: 0.01,
            damping: 0.3);

        // P2 is much stronger, state should be closer to P2's range
        Assert.IsTrue(state[0] > 15.0, $"Strong perspective should pull state higher, got {state[0]}");
    }

    [TestMethod]
    public void NegotiationResidualTensions()
    {
        var space = CSpace.Integer(0, 100);
        var p1 = new Perspective(space, space.Value(50.0), 1.0);

        var (state, residuals) = Negotiation.Negotiate(
            new[] { p1 },
            new double[] { 50.0 }, // already in bounds
            maxIterations: 10);

        Assert.AreEqual(1, residuals.Length);
        Assert.IsTrue(residuals[0].IsValid, "Should have no residual tension when already in bounds");
    }

    [TestMethod]
    public void PerspectiveToStringTest()
    {
        var space = CSpace.Integer(0, 100);
        var perspective = new Perspective(space, space.Value(50.0), 0.8);
        var str = perspective.ToString();
        Assert.IsTrue(str.Contains("integer"));
        Assert.IsTrue(str.Contains("0.8"));
    }
}
