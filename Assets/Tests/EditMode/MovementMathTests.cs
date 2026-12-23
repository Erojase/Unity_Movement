using NUnit.Framework;
using UnityEngine;

public class MovementMathTests
{
    [Test]
    public void Accelerate_KeepsOverspeed()
    {
        Vector3 result = MovementMath.Accelerate(Vector3.forward * 45f, Vector3.forward, 30f, 150f, 0.1f);

        Assert.AreEqual(45f, result.magnitude, 0.001f);
    }

    [Test]
    public void Accelerate_StopsAtWishSpeed()
    {
        Vector3 result = MovementMath.Accelerate(Vector3.forward * 29f, Vector3.forward, 30f, 150f, 0.1f);

        Assert.AreEqual(30f, result.magnitude, 0.001f);
    }

    [Test]
    public void Accelerate_OpposingInputBrakes()
    {
        Vector3 result = MovementMath.Accelerate(Vector3.forward * 45f, Vector3.back, 30f, 150f, 0.1f);

        Assert.AreEqual(30f, result.z, 0.001f);
    }

    [Test]
    public void Decelerate_NeverBelowTarget()
    {
        Vector3 result = MovementMath.Decelerate(Vector3.forward * 31f, 30f, 120f, 0.1f);

        Assert.AreEqual(30f, result.magnitude, 0.001f);
    }

    [Test]
    public void Decelerate_SameResultAt20And240Fps()
    {
        float slow = SpeedAfterHalfSecond(20);
        float fast = SpeedAfterHalfSecond(240);

        Assert.AreEqual(fast, slow, fast * 0.05f);
    }

    [Test]
    public void Rope_RemovesOutwardKeepsTangent()
    {
        // anchor straight up, moving away (down) and sideways, past the rope length
        Vector3 result = MovementMath.Rope(new Vector3(7f, -5f, 0f), Vector3.up * 12f, 10f, 0f, 1000f, 0.1f);

        Assert.AreEqual(7f, result.x, 0.001f);
        Assert.AreEqual(0f, result.y, 0.001f);
        Assert.AreEqual(0f, result.z, 0.001f);
    }

    [Test]
    public void Rope_InsideLengthOnlyPulls()
    {
        // moving away from the anchor with slack left: outward speed is kept
        Vector3 result = MovementMath.Rope(new Vector3(7f, -5f, 0f), Vector3.up * 5f, 10f, 20f, 1000f, 0.1f);

        Assert.AreEqual(7f, result.x, 0.001f);
        Assert.AreEqual(-3f, result.y, 0.001f);
        Assert.AreEqual(0f, result.z, 0.001f);
    }

    [Test]
    public void Rope_BrakesOutwardAtTensionRate()
    {
        Vector3 result = MovementMath.Rope(new Vector3(7f, -20f, 0f), Vector3.up * 12f, 10f, 0f, 50f, 0.1f);

        Assert.AreEqual(7f, result.x, 0.001f);
        Assert.AreEqual(-15f, result.y, 0.001f);
    }

    static float SpeedAfterHalfSecond(int fps)
    {
        Vector3 vel = Vector3.forward * 45f;
        for (int i = 0; i < fps / 2; i++)
            vel = MovementMath.Decelerate(vel, 30f, 20f, 1f / fps);
        return vel.magnitude;
    }
}
