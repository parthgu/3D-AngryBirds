using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A whole level as data: what stands where, what the player is given, and what
/// counts as a good result. LevelBuilder turns one of these into the playfield.
/// </summary>
[CreateAssetMenu(menuName = "Game/Level Definition", fileName = "Level")]
public class LevelDefinition : ScriptableObject
{
    [Serializable]
    public struct BlockPlacement
    {
        public BlockDefinition block;
        public Vector3 position;
        public Vector3 eulerAngles;
    }

    [Serializable]
    public struct EnemyPlacement
    {
        public EnemyDefinition enemy;
        public Vector3 position;
        public float yaw;
    }

    [Tooltip("Stable id used for the saved best score.")]
    public string id = "level-01";
    public string displayName = "Level 1";
    [Tooltip("One line shown under the name when the level starts.")]
    public string tagline = "";

    [Tooltip("Off for the very first level, where the player is still learning to aim.")]
    public bool abilityHints = true;

    [Header("What the player gets")]
    [Tooltip("One entry per shot, in firing order.")]
    public List<ProjectileDefinition> shots = new List<ProjectileDefinition>();

    [Header("Scoring")]
    [Tooltip("Points for each shot left over when the level is cleared.")]
    public int unusedShotBonus = 1000;
    [Tooltip("Score needed for two stars. Clearing the level is always one star.")]
    public int twoStarScore = 6000;
    [Tooltip("Score needed for three stars.")]
    public int threeStarScore = 8000;

    [Header("Layout")]
    public List<BlockPlacement> blocks = new List<BlockPlacement>();
    public List<EnemyPlacement> enemies = new List<EnemyPlacement>();

    public int StarsFor(int score, bool cleared)
    {
        if (!cleared) return 0;
        if (score >= threeStarScore) return 3;
        if (score >= twoStarScore) return 2;
        return 1;
    }
}
