using UnityEngine;

/// <summary>What a projectile does when the player taps during its flight.</summary>
public enum AbilityKind
{
    None,
    /// <summary>One wing-beat: a hop upward that stretches the arc.</summary>
    Flap,
    /// <summary>Flies straight and bores through blocks for a moment.</summary>
    Drill,
    /// <summary>Stops and plunges straight down.</summary>
    Dive
}

/// <summary>One kind of projectile. A level lists which ones the player gets, in order.</summary>
[CreateAssetMenu(menuName = "Game/Projectile Definition", fileName = "Projectile")]
public class ProjectileDefinition : ScriptableObject
{
    [Tooltip("Stable id used by saved or shared level data.")]
    public string id = "projectile";
    public string displayName = "Projectile";
    [Tooltip("The look: any prefab with a Projectile component. Behaviour comes from the fields below.")]
    public Projectile prefab;
    [Tooltip("Shown in the HUD's shot queue.")]
    public Sprite icon;

    [Header("Flight")]
    public float mass = 2.5f;
    [Tooltip("Collider radius in metres, used to seat it on the tee and to sweep the aim preview.")]
    public float radius = 0.7f;
    [Tooltip("Multiplies the launcher's speed for this projectile.")]
    public float speedScale = 1f;
    [Tooltip("Multiplies the damage its impacts do to blocks.")]
    public float impactDamage = 1f;

    [Header("Ability")]
    public AbilityKind ability = AbilityKind.None;
    [Tooltip("The word shown on the tap prompt, such as FLAP.")]
    public string abilityLabel = "";
    public AudioClip launchSound;
    public AudioClip abilitySound;

    [Header("Flap")]
    [Tooltip("Upward speed after the wing-beat, in m/s.")]
    public float flapLift = 9f;
    [Tooltip("Forward speed gained from the wing-beat, as a share of current speed.")]
    public float flapBoost = 0.12f;

    [Header("Drill")]
    public float drillSeconds = 1.3f;
    public float drillSpeed = 30f;
    [Tooltip("Damage multiplier against blocks while drilling.")]
    public float drillDamage = 6f;
    [Tooltip("Share of its speed kept on breaking a block while drilling.")]
    [Range(0f, 1f)] public float drillPunchThrough = 0.92f;

    [Header("Dive")]
    public float diveSpeed = 32f;
    [Tooltip("Share of the forward speed kept when the dive starts.")]
    [Range(0f, 1f)] public float diveForwardKeep = 0.12f;
    public float diveDamage = 2.5f;
}
