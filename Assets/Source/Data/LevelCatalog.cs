using System.Collections.Generic;
using UnityEngine;

/// <summary>The levels in the order the player meets them.</summary>
[CreateAssetMenu(menuName = "Game/Level Catalog", fileName = "LevelCatalog")]
public class LevelCatalog : ScriptableObject
{
    public List<LevelDefinition> levels = new List<LevelDefinition>();

    public int Count { get { return levels.Count; } }
    public LevelDefinition this[int index] { get { return levels[Mathf.Clamp(index, 0, levels.Count - 1)]; } }
}
