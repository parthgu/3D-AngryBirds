/// <summary>
/// The one place the game's name lives. Every screen, the browser tab title set by
/// the build, and the save keys read it from here.
/// </summary>
public static class GameInfo
{
    /// <summary>The game's name. Change it here and nowhere else.</summary>
    public const string Title = "KNOCKDOWN";

    /// <summary>Line under the title on the menu.</summary>
    public const string Tagline = "Wind up. Let fly. Send the raccoons packing.";

    /// <summary>Prefix for PlayerPrefs keys, so a rename does not have to carry old saves.</summary>
    public const string SaveKeyPrefix = "slingshot";
}
