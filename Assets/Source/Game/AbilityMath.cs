using UnityEngine;

/// <summary>
/// What each ability does to a projectile's velocity, in one place, so the game
/// and the level prover agree on where a shot goes.
/// </summary>
public static class AbilityMath
{
    /// <summary>The velocity straight after the ability is used.</summary>
    public static Vector3 VelocityAfter(ProjectileDefinition definition, Vector3 velocity)
    {
        Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
        switch (definition.ability)
        {
            case AbilityKind.Flap:
                // A wing-beat: cancel most of any fall, add lift and a little push.
                float up = Mathf.Max(velocity.y, 0f) * 0.5f + definition.flapLift;
                return flat * (1f + definition.flapBoost) + Vector3.up * up;
            case AbilityKind.Drill:
                // Straight ahead along the current heading, at least at drilling speed.
                float speed = Mathf.Max(velocity.magnitude, definition.drillSpeed);
                return velocity.sqrMagnitude > 0.001f ? velocity.normalized * speed : velocity;
            case AbilityKind.Dive:
                return flat * definition.diveForwardKeep + Vector3.down * definition.diveSpeed;
            default:
                return velocity;
        }
    }

    /// <summary>Seconds after the ability during which gravity does not act.</summary>
    public static float GravityFreeSeconds(ProjectileDefinition definition)
    {
        return definition.ability == AbilityKind.Drill ? definition.drillSeconds : 0f;
    }
}
