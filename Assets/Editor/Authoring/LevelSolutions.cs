using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// What LevelProver found for each level: the shots that clear it, the score they
/// reached, and the star thresholds set from that. Kept as JSON beside this file so
/// the proof can be replayed and reviewed.
/// </summary>
public static class LevelSolutions
{
    public const string Path = "Assets/Editor/Authoring/LevelSolutions.json";

    [Serializable]
    public class Shot
    {
        public float turn;     // -1 (full left) to 1 (full right), as AimPad gives the launcher
        public float power;    // 0 to 1
        public float tap;      // seconds into the flight the ability is used; negative for never
    }

    [Serializable]
    public class Entry
    {
        public string levelId;
        public List<Shot> shots = new List<Shot>();
        public int score;            // lowest score over the verification runs
        public int shotsUsed;
        public int twoStarScore;
        public int threeStarScore;
        public int verifiedRuns;
        public int verifiedThreeStarRuns;
    }

    [Serializable]
    public class File
    {
        public List<Entry> levels = new List<Entry>();
    }

    public static File Load()
    {
        if (!System.IO.File.Exists(Path)) return new File();
        return JsonUtility.FromJson<File>(System.IO.File.ReadAllText(Path)) ?? new File();
    }

    public static void Save(File file)
    {
        System.IO.File.WriteAllText(Path, JsonUtility.ToJson(file, true));
        AssetDatabase.ImportAsset(Path);
    }

    public static Entry Find(File file, string levelId)
    {
        return file.levels.Find(e => e.levelId == levelId);
    }

    /// <summary>Copies the proven star thresholds onto the level assets.</summary>
    public static void ApplyThresholds(List<LevelDefinition> levels)
    {
        File file = Load();
        foreach (LevelDefinition level in levels)
        {
            Entry entry = Find(file, level.id);
            if (entry == null || entry.threeStarScore <= 0) continue;
            level.twoStarScore = entry.twoStarScore;
            level.threeStarScore = entry.threeStarScore;
            EditorUtility.SetDirty(level);
        }
    }
}
