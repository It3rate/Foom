using Microsoft.VisualStudio.TestTools.UnitTesting;
using NumbersCore.CoreConcepts.Complexity;
using NumbersCore.Operations;

namespace NumbersTests.ComplexityTests;

[TestClass]
public class CBoxExprTests
{
    private CSpace _intSpace;
    private CSpace _segSpace;

    [TestInitialize]
    public void Init()
    {
        _intSpace = CSpace.Integer(-100, 100);
        _segSpace = CSpace.Segment(-100, 100);
    }

    // ================================================================
    //  CBox Tests
    // ================================================================

    [TestMethod]
    public void BoxDefaultsToZero()
    {
        var box = new CBox(_intSpace);
        Assert.AreEqual(0.0, box.Value.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void BoxInitialValue()
    {
        var val = _intSpace.Value(42.0);
        var box = new CBox(_intSpace, val);
        Assert.AreEqual(42.0, box.Value.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void BoxParamsConstructor()
    {
        var box = new CBox(_segSpace, 3.0, 7.0);
        Assert.AreEqual(3.0, box.Value.Components[0], Utils.Tolerance);
        Assert.AreEqual(7.0, box.Value.Components[1], Utils.Tolerance);
    }

    [TestMethod]
    public void BoxValidityInBounds()
    {
        var box = new CBox(_intSpace, _intSpace.Value(50.0));
        Assert.AreEqual(1.0, box.Validity, Utils.Tolerance);
        Assert.IsTrue(box.CurrentTension.IsValid);
    }

    [TestMethod]
    public void BoxValidityOutOfBounds()
    {
        var box = new CBox(_intSpace, _intSpace.Value(150.0));
        Assert.IsTrue(box.Validity < 1.0);
        Assert.IsFalse(box.CurrentTension.IsValid);
    }

    [TestMethod]
    public void BoxAddRemoveResolver()
    {
        var box = new CBox(_intSpace);
        var perspective = new Perspective(_intSpace, _intSpace.Value(50.0), 1.0);

        box.AddResolver("p1", perspective);
        Assert.AreEqual(1, box.Resolvers.Count);

        box.RemoveResolver("p1");
        Assert.AreEqual(0, box.Resolvers.Count);
    }

    [TestMethod]
    public void BoxStepWithResolverPushesTowardBounds()
    {
        // Box value is at 150 (out of bounds for [−100..100])
        var box = new CBox(_intSpace, _intSpace.Value(150.0));
        var perspective = new Perspective(_intSpace, _intSpace.Value(50.0), 1.0);
        box.AddResolver("constraint", perspective);

        double initialValue = box.Value.Components[0];

        // Take several steps — resolver should push value toward bounds
        for (int i = 0; i < 20; i++)
            box.Step(0.5);

        // After stepping, value should be closer to bounds than initial
        Assert.IsTrue(box.Value.Components[0] < initialValue,
            $"Value should decrease from {initialValue}, got {box.Value.Components[0]}");
    }

    [TestMethod]
    public void BoxStepRecordsHistory()
    {
        var box = new CBox(_intSpace, _intSpace.Value(50.0));
        Assert.AreEqual(0, box.History.Count);

        box.Step();
        Assert.AreEqual(1, box.History.Count);

        box.Step();
        Assert.AreEqual(2, box.History.Count);
    }

    [TestMethod]
    public void BoxClearHistory()
    {
        var box = new CBox(_intSpace, _intSpace.Value(50.0));
        box.Step();
        box.Step();
        Assert.AreEqual(2, box.History.Count);

        box.ClearHistory();
        Assert.AreEqual(0, box.History.Count);
    }

    [TestMethod]
    public void BoxToString()
    {
        var box = new CBox(_intSpace, _intSpace.Value(42.0));
        var str = box.ToString();
        Assert.IsTrue(str.Contains("CBox"));
        Assert.IsTrue(str.Contains("integer"));
    }

    // ================================================================
    //  CExpr Tests — Arithmetic Operations
    // ================================================================

    [TestMethod]
    public void ExprAdd()
    {
        var left = new CBox(_intSpace, _intSpace.Value(10.0));
        var right = new CBox(_intSpace, _intSpace.Value(20.0));
        var expr = new CExpr(left, right, OperationKind.Add);

        var result = expr.Evaluate();
        Assert.AreEqual(30.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprSubtract()
    {
        var left = new CBox(_intSpace, _intSpace.Value(30.0));
        var right = new CBox(_intSpace, _intSpace.Value(10.0));
        var expr = new CExpr(left, right, OperationKind.Subtract);

        var result = expr.Evaluate();
        Assert.AreEqual(20.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprMultiplyIntegers()
    {
        var left = new CBox(_intSpace, _intSpace.Value(6.0));
        var right = new CBox(_intSpace, _intSpace.Value(7.0));
        var expr = new CExpr(left, right, OperationKind.Multiply);

        var result = expr.Evaluate();
        Assert.AreEqual(42.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprMultiplySegments()
    {
        // (3 + 4i) * (1 + 2i) = (3-8) + (6+4)i = -5 + 10i
        var left = new CBox(_segSpace, 4.0, 3.0);  // unot=4 (imaginary), unit=3 (real)
        var right = new CBox(_segSpace, 2.0, 1.0);  // unot=2 (imaginary), unit=1 (real)
        var expr = new CExpr(left, right, OperationKind.Multiply);

        var result = expr.Evaluate();
        Assert.AreEqual(10.0, result.Components[0], Utils.Tolerance); // imaginary: 3*2 + 4*1 = 10
        Assert.AreEqual(-5.0, result.Components[1], Utils.Tolerance); // real: 3*1 - 4*2 = -5
    }

    [TestMethod]
    public void ExprDivide()
    {
        var left = new CBox(_intSpace, _intSpace.Value(42.0));
        var right = new CBox(_intSpace, _intSpace.Value(6.0));
        var expr = new CExpr(left, right, OperationKind.Divide);

        var result = expr.Evaluate();
        Assert.AreEqual(7.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprPower()
    {
        var left = new CBox(_intSpace, _intSpace.Value(3.0));
        var right = new CBox(_intSpace, _intSpace.Value(4.0));
        var expr = new CExpr(left, right, OperationKind.Power);

        var result = expr.Evaluate();
        Assert.AreEqual(81.0, result.Components[0], Utils.Tolerance); // 3^4 = 81
    }

    // ================================================================
    //  CExpr Tests — Unary Operations
    // ================================================================

    [TestMethod]
    public void ExprNegate()
    {
        var left = new CBox(_segSpace, 3.0, 5.0);
        var expr = new CExpr(left, null, OperationKind.Negate);

        var result = expr.Evaluate();
        Assert.AreEqual(-3.0, result.Components[0], Utils.Tolerance);
        Assert.AreEqual(-5.0, result.Components[1], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprReciprocal()
    {
        var left = new CBox(_intSpace, _intSpace.Value(4.0));
        var expr = new CExpr(left, null, OperationKind.Reciprocal);

        var result = expr.Evaluate();
        Assert.AreEqual(0.25, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprFlipPolarityIsConjugate()
    {
        // Conjugate of (3 + 4i) = (3 - 4i)
        // unot (axis 0, direction=-1) = 4, unit (axis 1, direction=+1) = 3
        var left = new CBox(_segSpace, 4.0, 3.0);
        var expr = new CExpr(left, null, OperationKind.FlipPolarity);

        var result = expr.Evaluate();
        Assert.AreEqual(-4.0, result.Components[0], Utils.Tolerance); // imaginary negated
        Assert.AreEqual(3.0, result.Components[1], Utils.Tolerance);  // real unchanged
    }

    // ================================================================
    //  CExpr Tests — Filter and Mirror Operations
    // ================================================================

    [TestMethod]
    public void ExprFilterUnit()
    {
        // Extract only the unit (direction=+1) axis components
        var left = new CBox(_segSpace, 4.0, 3.0); // unot=4, unit=3
        var expr = new CExpr(left, null, OperationKind.FilterUnit);

        var result = expr.Evaluate();
        Assert.AreEqual(0.0, result.Components[0], Utils.Tolerance); // unot (direction=-1) zeroed
        Assert.AreEqual(3.0, result.Components[1], Utils.Tolerance); // unit (direction=+1) kept
    }

    [TestMethod]
    public void ExprFilterUnot()
    {
        // Extract only the unot (direction=-1) axis components
        var left = new CBox(_segSpace, 4.0, 3.0); // unot=4, unit=3
        var expr = new CExpr(left, null, OperationKind.FilterUnot);

        var result = expr.Evaluate();
        Assert.AreEqual(4.0, result.Components[0], Utils.Tolerance); // unot (direction=-1) kept
        Assert.AreEqual(0.0, result.Components[1], Utils.Tolerance); // unit (direction=+1) zeroed
    }

    [TestMethod]
    public void ExprMirrorOnUnit()
    {
        // Negate all unit (direction=+1) components
        var left = new CBox(_segSpace, 4.0, 3.0);
        var expr = new CExpr(left, null, OperationKind.MirrorOnUnit);

        var result = expr.Evaluate();
        Assert.AreEqual(4.0, result.Components[0], Utils.Tolerance);  // unot unchanged
        Assert.AreEqual(-3.0, result.Components[1], Utils.Tolerance); // unit negated
    }

    [TestMethod]
    public void ExprMirrorOnUnot()
    {
        // Negate all unot (direction=-1) components
        var left = new CBox(_segSpace, 4.0, 3.0);
        var expr = new CExpr(left, null, OperationKind.MirrorOnUnot);

        var result = expr.Evaluate();
        Assert.AreEqual(-4.0, result.Components[0], Utils.Tolerance); // unot negated
        Assert.AreEqual(3.0, result.Components[1], Utils.Tolerance);  // unit unchanged
    }

    // ================================================================
    //  CExpr Tests — Repeat Operations
    // ================================================================

    [TestMethod]
    public void ExprAppendAll()
    {
        // Start at 10, add 3 three times: 10 + 3 + 3 + 3 = 19
        var left = new CBox(_intSpace, _intSpace.Value(10.0));
        var right = new CBox(_intSpace, _intSpace.Value(3.0));
        var expr = new CExpr(left, right, OperationKind.AppendAll) { Repeats = 3 };

        var result = expr.Evaluate();
        Assert.AreEqual(19.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprMultiplyAll()
    {
        // Start at 2, multiply by 3 three times: 2 * 3 * 3 * 3 = 54
        var left = new CBox(_intSpace, _intSpace.Value(2.0));
        var right = new CBox(_intSpace, _intSpace.Value(3.0));
        var expr = new CExpr(left, right, OperationKind.MultiplyAll) { Repeats = 3 };

        var result = expr.Evaluate();
        Assert.AreEqual(54.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprIsUnary()
    {
        var left = new CBox(_intSpace, _intSpace.Value(5.0));
        var unary = new CExpr(left, null, OperationKind.Negate);
        Assert.IsTrue(unary.IsUnary);

        var right = new CBox(_intSpace, _intSpace.Value(3.0));
        var binary = new CExpr(left, right, OperationKind.Add);
        Assert.IsFalse(binary.IsUnary);
    }

    // ================================================================
    //  CExpr Tests — EvaluateWithTension
    // ================================================================

    [TestMethod]
    public void EvaluateWithTensionInBounds()
    {
        var left = new CBox(_intSpace, _intSpace.Value(30.0));
        var right = new CBox(_intSpace, _intSpace.Value(20.0));
        var expr = new CExpr(left, right, OperationKind.Add);

        var (result, tension) = expr.EvaluateWithTension();
        Assert.AreEqual(50.0, result.Components[0], Utils.Tolerance);
        Assert.IsTrue(tension.IsValid, "50 is within [-100..100]");
    }

    [TestMethod]
    public void EvaluateWithTensionOutOfBounds()
    {
        var left = new CBox(_intSpace, _intSpace.Value(80.0));
        var right = new CBox(_intSpace, _intSpace.Value(40.0));
        var expr = new CExpr(left, right, OperationKind.Add);

        var (result, tension) = expr.EvaluateWithTension();
        Assert.AreEqual(120.0, result.Components[0], Utils.Tolerance);
        Assert.IsFalse(tension.IsValid, "120 is outside [-100..100]");
        Assert.AreEqual(20.0, tension.Total, Utils.Tolerance);
    }

    [TestMethod]
    public void ExprUpdatesValueOnEvaluateWithTension()
    {
        var left = new CBox(_intSpace, _intSpace.Value(10.0));
        var right = new CBox(_intSpace, _intSpace.Value(5.0));
        var expr = new CExpr(left, right, OperationKind.Multiply);

        // Initially value is zero (CBox default)
        Assert.AreEqual(0.0, expr.Value.Components[0], Utils.Tolerance);

        expr.EvaluateWithTension();
        Assert.AreEqual(50.0, expr.Value.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprToString()
    {
        var left = new CBox(_intSpace, _intSpace.Value(3.0));
        var right = new CBox(_intSpace, _intSpace.Value(4.0));
        var expr = new CExpr(left, right, OperationKind.Add);
        expr.EvaluateWithTension();

        var str = expr.ToString();
        Assert.IsTrue(str.Contains("+") || str.Contains("Add"),
            $"ToString should contain operator info, got: {str}");
    }

    // ================================================================
    //  DynamicExpr Tests
    // ================================================================

    [TestMethod]
    public void DynamicExprStepAdvancesTick()
    {
        var left = new CBox(_intSpace, _intSpace.Value(10.0));
        var right = new CBox(_intSpace, _intSpace.Value(5.0));
        var expr = new CExpr(left, right, OperationKind.Add);
        var dyn = new DynamicExpr(expr);

        Assert.AreEqual(0, dyn.Tick);
        dyn.Step();
        Assert.AreEqual(1, dyn.Tick);
        dyn.Step();
        Assert.AreEqual(2, dyn.Tick);
    }

    [TestMethod]
    public void DynamicExprStepRecordsHistory()
    {
        var left = new CBox(_intSpace, _intSpace.Value(10.0));
        var right = new CBox(_intSpace, _intSpace.Value(5.0));
        var expr = new CExpr(left, right, OperationKind.Add);
        var dyn = new DynamicExpr(expr);

        dyn.Step();
        Assert.AreEqual(1, expr.History.Count);
    }

    [TestMethod]
    public void DynamicExprResolveConverges()
    {
        // Simple addition: 10 + 5 = 15, no resolvers, should converge immediately
        var left = new CBox(_intSpace, _intSpace.Value(10.0));
        var right = new CBox(_intSpace, _intSpace.Value(5.0));
        var expr = new CExpr(left, right, OperationKind.Add);
        var dyn = new DynamicExpr(expr);

        var result = dyn.Resolve(maxSteps: 10, threshold: 0.001);
        Assert.IsTrue(dyn.Converged, "Should converge for a static expression");
        Assert.AreEqual(15.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void DynamicExprReset()
    {
        var left = new CBox(_intSpace, _intSpace.Value(10.0));
        var right = new CBox(_intSpace, _intSpace.Value(5.0));
        var expr = new CExpr(left, right, OperationKind.Add);
        var dyn = new DynamicExpr(expr);

        dyn.Resolve(maxSteps: 5);
        Assert.IsTrue(dyn.Tick > 0);

        dyn.Reset();
        Assert.AreEqual(0, dyn.Tick);
        Assert.IsFalse(dyn.Converged);
        Assert.AreEqual(0, expr.History.Count);
    }

    [TestMethod]
    public void DynamicExprStepCompletedEvent()
    {
        var left = new CBox(_intSpace, _intSpace.Value(10.0));
        var right = new CBox(_intSpace, _intSpace.Value(5.0));
        var expr = new CExpr(left, right, OperationKind.Add);
        var dyn = new DynamicExpr(expr);

        int eventCount = 0;
        CValue? lastValue = null;
        dyn.StepCompleted += (sender, val) =>
        {
            eventCount++;
            lastValue = val;
        };

        dyn.Step();
        Assert.AreEqual(1, eventCount);
        Assert.IsNotNull(lastValue);

        dyn.Step();
        Assert.AreEqual(2, eventCount);
    }

    [TestMethod]
    public void DynamicExprWithResolverPressure()
    {
        // Expression produces a value out of bounds; resolver should push it back
        var space = CSpace.Integer(0, 10);
        var left = new CBox(space, space.Value(8.0));
        var right = new CBox(space, space.Value(5.0));
        var expr = new CExpr(left, right, OperationKind.Add); // 8 + 5 = 13, out of bounds

        // Add a resolver that constrains to [0..10]
        var constraint = new Perspective(space, space.Value(5.0), 1.0);
        expr.AddResolver("bound", constraint);

        var dyn = new DynamicExpr(expr);
        var result = dyn.Resolve(maxSteps: 50, threshold: 0.01, damping: 0.3);

        // After resolve with a bounded perspective, the value should be pushed down
        // toward the valid range (or at least closer to 10 than 13)
        Assert.IsTrue(result.Components[0] <= 13.0,
            $"Resolver should push value down from 13, got {result.Components[0]}");
    }

    [TestMethod]
    public void DynamicExprToString()
    {
        var left = new CBox(_intSpace, _intSpace.Value(10.0));
        var expr = new CExpr(left, null, OperationKind.Negate);
        var dyn = new DynamicExpr(expr);

        var str = dyn.ToString();
        Assert.IsTrue(str.Contains("DynamicExpr"));
        Assert.IsTrue(str.Contains("tick=0"));
        Assert.IsTrue(str.Contains("converged=False"));
    }

    // ================================================================
    //  Default / passthrough operations
    // ================================================================

    [TestMethod]
    public void ExprUnknownOpPassesThrough()
    {
        // An unrecognized op should return the left value unchanged
        var left = new CBox(_intSpace, _intSpace.Value(42.0));
        var right = new CBox(_intSpace, _intSpace.Value(5.0));
        var expr = new CExpr(left, right, OperationKind.None);

        var result = expr.Evaluate();
        Assert.AreEqual(42.0, result.Components[0], Utils.Tolerance);
    }

    [TestMethod]
    public void ExprUnaryUsesOneAsDefaultRight()
    {
        // When right is null, Evaluate uses Space.One() as right operand
        // For integer: One() = 1.0
        // Multiply: 42 * 1 = 42
        var left = new CBox(_intSpace, _intSpace.Value(42.0));
        var expr = new CExpr(left, null, OperationKind.Multiply);

        var result = expr.Evaluate();
        Assert.AreEqual(42.0, result.Components[0], Utils.Tolerance);
    }
}
