using UnityEngine;

/// <summary>
/// The art bible's colours, as the single source for code-driven colour: UI, effects,
/// floating text. Materials in Assets/Art/Materials are authored from the same values.
///
/// Style: toy-box diorama at golden hour. Flat toon bands, rounded shapes, no textures.
/// Mood: low warm sun across the play axis, violet-blue shadows, peach-to-periwinkle sky.
/// </summary>
public static class Palette
{
    // World
    public static readonly Color Ground = Hex("3F8F80");
    public static readonly Color GroundDark = Hex("2A5E69");
    public static readonly Color BlockLight = Hex("F6E7C8");
    public static readonly Color BlockWarm = Hex("EE8A68");
    public static readonly Color Shadow = Hex("4A4580");
    public static readonly Color SkyTop = Hex("4B5AA8");
    public static readonly Color SkyHorizon = Hex("FFC9A0");
    public static readonly Color SunLight = Hex("FFE2B0");

    // Characters
    public static readonly Color Hero = Hex("FFC83D");
    public static readonly Color HeroTrail = Hex("FF7A4D");
    public static readonly Color Target = Hex("9C93D6");
    public static readonly Color TargetDark = Hex("2E2A5E");
    public static readonly Color TargetLight = Hex("FFF4DC");
    public static readonly Color Launcher = Hex("2D3561");
    public static readonly Color Brass = Hex("F2A93B");

    // Block materials
    public static readonly Color Balsa = Hex("FBEFCF");
    public static readonly Color Wood = Hex("EE8A68");
    public static readonly Color Stone = Hex("5878B4");

    // UI
    public static readonly Color Ink = Hex("1B2040");
    public static readonly Color Panel = Hex("252B55");
    public static readonly Color PanelLight = Hex("353C73");
    public static readonly Color Text = Hex("FFF4DC");
    public static readonly Color TextDim = Hex("A9ADD6");
    public static readonly Color Accent = Hex("FFC83D");
    public static readonly Color Good = Hex("3EC9A7");
    public static readonly Color Bad = Hex("EE6A5F");

    public static Color WithAlpha(Color c, float a)
    {
        c.a = a;
        return c;
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }
}
