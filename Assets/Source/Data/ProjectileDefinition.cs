using UnityEngine;

/// <summary>One kind of projectile. A level lists which ones the player gets, in order.</summary>
[CreateAssetMenu(menuName = "Game/Projectile Definition", fileName = "Projectile")]
public class ProjectileDefinition : ScriptableObject
{
    public string id = "projectile";
    public string displayName = "Comet";
    public Projectile prefab;
    public float mass = 2.5f;
    [Tooltip("Multiplies the launcher's speed for this projectile.")]
    public float speedScale = 1f;
}
