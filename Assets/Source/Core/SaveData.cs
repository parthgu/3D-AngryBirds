using UnityEngine;

/// <summary>
/// Settings and best results, kept in PlayerPrefs (IndexedDB in the web build).
/// </summary>
public static class SaveData
{
    static string Key(string name) { return GameInfo.SaveKeyPrefix + "." + name; }

    public static float MusicVolume
    {
        get { return PlayerPrefs.GetFloat(Key("music"), 0.7f); }
        set { PlayerPrefs.SetFloat(Key("music"), Mathf.Clamp01(value)); }
    }

    public static float SfxVolume
    {
        get { return PlayerPrefs.GetFloat(Key("sfx"), 0.9f); }
        set { PlayerPrefs.SetFloat(Key("sfx"), Mathf.Clamp01(value)); }
    }

    public static bool ScreenShake
    {
        get { return PlayerPrefs.GetInt(Key("shake"), 1) != 0; }
        set { PlayerPrefs.SetInt(Key("shake"), value ? 1 : 0); }
    }

    public static bool TutorialDone
    {
        get { return PlayerPrefs.GetInt(Key("tutorial"), 0) != 0; }
        set { PlayerPrefs.SetInt(Key("tutorial"), value ? 1 : 0); }
    }

    /// <summary>Index of the level last played, so the menu comes back to it.</summary>
    public static int LastLevel
    {
        get { return PlayerPrefs.GetInt(Key("level"), 0); }
        set { PlayerPrefs.SetInt(Key("level"), Mathf.Max(0, value)); }
    }

    /// <summary>Whether the player has already been shown how something works, by its id.</summary>
    public static bool Taught(string id) { return PlayerPrefs.GetInt(Key("taught." + id), 0) != 0; }

    public static void MarkTaught(string id)
    {
        PlayerPrefs.SetInt(Key("taught." + id), 1);
        Flush();
    }

    public static int BestScore(string levelId) { return PlayerPrefs.GetInt(Key("best." + levelId), 0); }

    public static int BestStars(string levelId) { return PlayerPrefs.GetInt(Key("stars." + levelId), 0); }

    /// <summary>Records a finished run. Returns true when the score is a new best.</summary>
    public static bool RecordResult(string levelId, int score, int stars)
    {
        bool newBest = score > BestScore(levelId);
        if (newBest) PlayerPrefs.SetInt(Key("best." + levelId), score);
        if (stars > BestStars(levelId)) PlayerPrefs.SetInt(Key("stars." + levelId), stars);
        Flush();
        return newBest;
    }

    /// <summary>Writes pending changes now; the web build only persists on an explicit save.</summary>
    public static void Flush() { PlayerPrefs.Save(); }
}
