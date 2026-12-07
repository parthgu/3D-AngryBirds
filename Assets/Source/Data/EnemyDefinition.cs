using UnityEngine;

/// <summary>One kind of enemy: the prefab to spawn and how tough and valuable it is.</summary>
[CreateAssetMenu(menuName = "Game/Enemy Definition", fileName = "Enemy")]
public class EnemyDefinition : ScriptableObject
{
    public string id = "enemy";
    public Enemy prefab;
    [Tooltip("Points for knocking this enemy out.")]
    public int score = 500;
    [Tooltip("Any impact at or above this relative speed (m/s) knocks it out.")]
    public float knockoutSpeed = 5f;
    [Tooltip("The projectile only needs this speed (m/s) to knock it out.")]
    public float projectileKnockoutSpeed = 2f;
    [Tooltip("Shown beside the HUD counter.")]
    public Sprite icon;
    public AudioClip knockoutSound;
}
