using UnityEngine;

public static class MovementMath
{
    // Only the speed along wishDir is limited, so existing overspeed is never clamped.
    // Input against the velocity still brakes, otherwise the player could not turn around.
    public static Vector3 Accelerate(Vector3 vel, Vector3 wishDir, float wishSpeed, float accel, float dt)
    {
        float missing = wishSpeed - Vector3.Dot(vel, wishDir);
        if (missing <= 0f) return vel;
        return vel + wishDir * Mathf.Min(accel * dt, missing);
    }

    public static Vector3 Decelerate(Vector3 vel, float targetSpeed, float decel, float dt)
    {
        if (vel.magnitude <= targetSpeed) return vel;
        return Vector3.MoveTowards(vel, vel.normalized * targetSpeed, decel * dt);
    }

    // toAnchor is the vector from the player to the anchor. A taut rope brakes outward speed at the
    // tension rate instead of deleting it.
    public static Vector3 Rope(Vector3 vel, Vector3 toAnchor, float ropeLength, float pull,
        float tension, float dt)
    {
        Vector3 dir = toAnchor.normalized;
        vel += dir * (pull * dt);

        float outward = -Vector3.Dot(vel, dir);
        if (toAnchor.magnitude > ropeLength && outward > 0f)
            vel += dir * Mathf.Min(outward, tension * dt);

        return vel;
    }
}
