using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The levels, written as code so a layout can be read and changed in one place,
/// and turned into LevelDefinition assets by Tools > Game > Rebuild Levels.
///
/// The launcher stands at x = -20 and throws toward +x. Targets sit roughly between
/// x = 6 and x = 30, and within 18 m either side (z). Block positions are centres.
/// Star thresholds come from LevelProver's last run when it has one (see
/// LevelSolutions.json); the numbers given here are only the starting point.
/// </summary>
public static class LevelAuthoring
{
    const string CatalogPath = AuthoringKit.LevelDir + "/LevelCatalog.asset";

    static LevelDefinition sLevel;
    static EnemyDefinition sRaccoon;
    static ProjectileDefinition sWren, sWoodpecker, sKingfisher;

    [MenuItem("Tools/Game/Rebuild Levels")]
    public static void Build()
    {
        sRaccoon = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AuthoringKit.LevelDir + "/Cast/Raccoon.asset");
        sWren = AssetDatabase.LoadAssetAtPath<ProjectileDefinition>(AuthoringKit.LevelDir + "/Cast/Wren.asset");
        sWoodpecker = AssetDatabase.LoadAssetAtPath<ProjectileDefinition>(AuthoringKit.LevelDir + "/Cast/Woodpecker.asset");
        sKingfisher = AssetDatabase.LoadAssetAtPath<ProjectileDefinition>(AuthoringKit.LevelDir + "/Cast/Kingfisher.asset");

        var levels = new List<LevelDefinition>
        {
            FirstFlight(), HighPerch(), BalsaYard(), Knock(), StoneGarden(), Plunge(), RaccoonTown(), TheKeep()
        };

        LevelCatalog catalog = AuthoringKit.Asset<LevelCatalog>(CatalogPath);
        catalog.levels = levels;
        LevelSolutions.ApplyThresholds(levels);
        AssetDatabase.SaveAssets();
        Debug.Log("Levels rebuilt: " + levels.Count);
    }

    // ---- The levels -----------------------------------------------------------------

    // 1. Teaches drag, aim, release. Three easy targets at three distances, nothing to break through.
    static LevelDefinition FirstFlight()
    {
        Begin("level-01", "First Flight", "Drag back, aim, let go", 4000, 5000, sWren, sWren, sWren, sWren);
        sLevel.abilityHints = false;
        Stack("wood", 10, 0, 0, 2);
        Raccoon(10, 4, 0);
        Table("balsa", "balsa", 17, 0, 8);
        Raccoon(17, 3.9f, 8);
        Table("balsa", "wood", 15, 0, -8);
        Table("balsa", "balsa", 15, 2.9f, -8);
        Raccoon(15, 6.8f, -8);
        return sLevel;
    }

    // 2. Teaches the wren's flap: one target sits higher than a plain throw can reach.
    static LevelDefinition HighPerch()
    {
        Begin("level-02", "High Perch", "Tap in the air to flap", 4500, 5500, sWren, sWren, sWren, sWren);
        // A stone column taller than any plain throw climbs, with the prize on top.
        for (int i = 0; i < 6; i++) Block("stone-post", 21, 1.25f + 2.5f * i, 3);
        Block("stone-cube", 21, 15.75f, 3);
        Raccoon(21, 17.5f, 3);
        Table("wood", "wood", 13, 0, -6);
        Raccoon(13, 3.9f, -6);
        Table("balsa", "balsa", 16, 0, 10);
        Table("balsa", "balsa", 16, 2.9f, 10);
        Raccoon(16, 6.8f, 10);
        return sLevel;
    }

    // 3. Teaches breaking: balsa snaps, and what it was holding up comes down.
    static LevelDefinition BalsaYard()
    {
        Begin("level-03", "Balsa Yard", "Balsa snaps. Break what holds things up", 6000, 7500, sWren, sWren, sWren, sWren, sWren);
        // Two balsa huts: the raccoon is behind a wall that a throw goes straight through.
        Hut("balsa", "balsa", 14, 0, -7);
        Raccoon(14, 1, -7);
        Hut("balsa", "balsa", 20, 0, 6);
        Raccoon(20, 1, 6);
        // A heavy wood roof on balsa legs, with a raccoon sheltering under it.
        Block("balsa-pillar", 24.5f, 1.25f, -3, 90);
        Block("balsa-pillar", 29.5f, 1.25f, -3, 90);
        Block("wood-slab", 27, 2.75f, -3);
        Block("wood-slab", 27, 3.25f, -3);
        Raccoon(27, 1, -3);
        // And one out in the open on a balsa tower, for a chain if it falls right.
        Table("balsa", "balsa", 11, 0, 4);
        Table("balsa", "balsa", 11, 2.9f, 4);
        Raccoon(11, 6.8f, 4);
        return sLevel;
    }

    // 4. Introduces the woodpecker: a staircase of wood bunkers. A drill coming down the stairs goes through all of them.
    static LevelDefinition Knock()
    {
        Begin("level-04", "Knock Knock", "Tap to drill through wood", 6500, 8000, sWoodpecker, sWoodpecker, sWren, sWren, sWren);
        // Three columns of bunkers, three, two and one high, stepping down away from the launcher.
        // Only the top bunker of each column is lived in.
        for (int column = 0; column < 3; column++)
        {
            float x = 13f + column * 3.6f;
            int height = 3 - column;
            for (int storey = 0; storey < height; storey++) Bunker("wood", "wood", x, storey * 2.9f, 0);
            Raccoon(x, (height - 1) * 2.9f + 1f, 0);
        }
        // A balsa-walled hut off to one side and an easy balsa table on the other, for the wrens.
        Hut("balsa", "wood", 19, 0, 11);
        Raccoon(19, 1, 11);
        Table("balsa", "balsa", 14, 0, -10);
        Raccoon(14, 3.9f, -10);
        return sLevel;
    }

    // 5. Introduces stone: it cannot be broken, so knock out what holds it up or get round it.
    static LevelDefinition StoneGarden()
    {
        Begin("level-05", "Stone Garden", "Stone will not break. Find what will", 6500, 8000, sWren, sWoodpecker, sWren, sWoodpecker, sWren, sWren);
        // A stone slab on wood legs with a raccoon on top: the legs are the weak point.
        Block("wood-post", 13, 1.25f, -8);
        Block("wood-post", 18, 1.25f, -8);
        Block("stone-slab", 15.5f, 2.75f, -8);
        Raccoon(15.5f, 4, -8);
        // A stone wall with a raccoon behind it: nothing goes through, so lob over.
        Block("stone-panel", 19, 1.25f, -1.5f);
        Raccoon(21.6f, 1, -1.5f);
        // A stone box with a wood lid: the walls will not give, but a drill comes in through the roof.
        Bunker("stone", "wood", 21, 0, 4);
        Raccoon(21, 1, 4);
        // Stone towers with raccoons standing on them: a direct hit knocks them off.
        Stack("stone", 12, 0, 6, 3);
        Raccoon(12, 5.5f, 6);
        Stack("stone", 27, 0, -2, 4);
        Raccoon(27, 7, -2);
        return sLevel;
    }

    // 6. Introduces the kingfisher: walled courtyards that only something falling straight down can enter.
    static LevelDefinition Plunge()
    {
        Begin("level-06", "The Plunge", "Tap to dive straight down", 6500, 8000, sWren, sKingfisher, sKingfisher, sKingfisher, sKingfisher);
        Courtyard("stone", 15, -6, null);
        Raccoon(15, 1, -6);
        Courtyard("stone", 24, 5, "balsa");
        Raccoon(24, 1, 5);
        Courtyard("wood", 14, 10, "balsa");
        Raccoon(14, 1, 10);
        // One on top of the far courtyard wall for the wren.
        Stack("wood", 27, 0, -8, 2);
        Raccoon(27, 4, -8);
        return sLevel;
    }

    // 7. The original town: six houses on balsa legs with wood roofs, and every bird to bring it down.
    static LevelDefinition RaccoonTown()
    {
        Begin("level-07", "Raccoon Town", "Bring the whole town down", 9000, 11000,
            sWren, sWoodpecker, sKingfisher, sWren, sWoodpecker, sKingfisher, sWren);
        House("balsa", "wood", 18, 0, -5);
        House("balsa", "wood", 15, 0, 15);
        House("balsa", "wood", 30, 0, 12);
        foreach (Vector2 c in new[] { new Vector2(20, 5), new Vector2(16, -15), new Vector2(30, -5) })
        {
            House("wood", "wood", c.x, 0, c.y);
            House("balsa", "wood", c.x, 6, c.y);
        }
        Raccoon(15f, 6.5f, -6.4f);
        Raccoon(16.95f, 6.5f, 4.5f);
        Raccoon(13.1f, 6.5f, -14.9f);
        Raccoon(12.05f, 6.5f, 15.15f);
        Raccoon(16.95f, 12.5f, 4.9f);
        Raccoon(27.15f, 12.5f, -5.3f);
        Raccoon(13.05f, 12.5f, -15.1f);
        Raccoon(27.05f, 6.5f, 12.2f);
        return sLevel;
    }

    // 8. Everything at once: a stone curtain wall, a wood keep behind it, balsa lofts on top.
    static LevelDefinition TheKeep()
    {
        Begin("level-08", "The Keep", "Stone outside, wood inside, balsa on top", 9000, 11000,
            sKingfisher, sWoodpecker, sWren, sKingfisher, sWoodpecker, sWren, sWren);
        // Curtain wall facing the launcher, with a gap in the middle guarded by a wood gate.
        for (int i = -2; i <= 2; i++)
        {
            if (i == 0) continue;
            Block("stone-panel", 14, 1.25f, i * 3.1f);
            Block("stone-panel", 14, 3.75f, i * 3.1f);
        }
        Block("wood-panel", 14, 1.25f, 0);
        Block("wood-panel", 14, 3.75f, 0);
        // Sentries behind the wall, one each side of the gate.
        Raccoon(16.5f, 1, 4.6f);
        Raccoon(16.5f, 1, -4.6f);
        // The keep: a two-storey wood house with a balsa loft and a raccoon on every floor.
        House("wood", "wood", 24, 0, 0);
        House("wood", "wood", 24, 6, 0);
        Raccoon(24, 1, 0);
        Raccoon(21, 6.5f, 0);
        Table("balsa", "balsa", 24, 12, 0);
        Raccoon(24, 15.9f, 0);
        // Corner towers of stone with a lookout on each.
        Stack("stone", 22, 0, 11, 4);
        Raccoon(22, 7, 11);
        Stack("stone", 22, 0, -11, 4);
        Raccoon(22, 7, -11);
        return sLevel;
    }

    // ---- Vocabulary ---------------------------------------------------------------------

    static void Begin(string id, string name, string tagline, int twoStars, int threeStars, params ProjectileDefinition[] shots)
    {
        string number = id.Substring(id.Length - 2);
        sLevel = AuthoringKit.Asset<LevelDefinition>(AuthoringKit.LevelDir + "/Level" + number + ".asset");
        sLevel.id = id;
        sLevel.displayName = name;
        sLevel.tagline = tagline;
        sLevel.abilityHints = true;
        sLevel.unusedShotBonus = 1000;
        sLevel.twoStarScore = twoStars;
        sLevel.threeStarScore = threeStars;
        sLevel.shots = new List<ProjectileDefinition>(shots);
        sLevel.blocks = new List<LevelDefinition.BlockPlacement>();
        sLevel.enemies = new List<LevelDefinition.EnemyPlacement>();
    }

    // Layouts below are written with the nearest targets at about x = 10; this brings every level
    // a little closer to the launcher so it fills more of the aim view.
    const float kShiftX = -4f;

    static void Block(string id, float x, float y, float z, float yaw = 0f)
    {
        sLevel.blocks.Add(new LevelDefinition.BlockPlacement
        {
            block = BlockLibraryBuilder.Block(id),
            position = new Vector3(x + kShiftX, y, z),
            eulerAngles = new Vector3(0f, yaw, 0f)
        });
    }

    /// <summary>A raccoon whose centre is at y (it is 2 m tall, so it stands on y - 1), facing the launcher.</summary>
    static void Raccoon(float x, float y, float z)
    {
        sLevel.enemies.Add(new LevelDefinition.EnemyPlacement { enemy = sRaccoon, position = new Vector3(x + kShiftX, y, z), yaw = -90f });
    }

    /// <summary>Cubes stacked from baseY. The top is at baseY + 1.5 * count.</summary>
    static void Stack(string material, float x, float baseY, float z, int count)
    {
        for (int i = 0; i < count; i++) Block(material + "-cube", x, baseY + 0.75f + 1.5f * i, z);
    }

    /// <summary>Two pillars side by side (as seen from the launcher) and a plank across them. The top is at baseY + 2.9.</summary>
    static void Table(string legs, string top, float x, float baseY, float z)
    {
        Block(legs + "-pillar", x, baseY + 1.25f, z - 1.4f, 90);
        Block(legs + "-pillar", x, baseY + 1.25f, z + 1.4f, 90);
        Block(top + "-plank", x, baseY + 2.7f, z, 90);
    }

    /// <summary>A wall in front and behind (as seen from the launcher) with a roof of two planks. 2.5 m of headroom.</summary>
    static void Hut(string walls, string roof, float x, float baseY, float z)
    {
        Block(walls + "-panel", x - 1.55f, baseY + 1.25f, z);
        Block(walls + "-panel", x + 1.55f, baseY + 1.25f, z);
        Block(roof + "-plank", x, baseY + 2.7f, z - 0.72f);
        Block(roof + "-plank", x, baseY + 2.7f, z + 0.72f);
    }

    /// <summary>A closed box: four walls and a plank roof. The top is at baseY + 2.9.</summary>
    static void Bunker(string walls, string roof, float x, float baseY, float z)
    {
        Block(walls + "-panel", x - 1.55f, baseY + 1.25f, z);
        Block(walls + "-panel", x + 1.55f, baseY + 1.25f, z);
        Block(walls + "-panel", x, baseY + 1.25f, z - 1.7f, 90);
        Block(walls + "-panel", x, baseY + 1.25f, z + 1.7f, 90);
        Block(roof + "-plank", x, baseY + 2.7f, z - 0.72f);
        Block(roof + "-plank", x, baseY + 2.7f, z + 0.72f);
    }

    /// <summary>Four walls two panels high around a 3.4 m square, optionally roofed. Nothing gets in from the side.</summary>
    static void Courtyard(string walls, float x, float z, string roof)
    {
        for (int level = 0; level < 2; level++)
        {
            float y = 1.25f + 2.5f * level;
            Block(walls + "-panel", x - 1.9f, y, z);
            Block(walls + "-panel", x + 1.9f, y, z);
            Block(walls + "-panel", x, y, z - 1.9f, 90);
            Block(walls + "-panel", x, y, z + 1.9f, 90);
        }
        if (roof == null) return;
        Block(roof + "-plank", x, 5.2f, z - 0.72f);
        Block(roof + "-plank", x, 5.2f, z + 0.72f);
    }

    /// <summary>The original house: four pairs of stacked pillars and four slabs, 6.5 m square and 6 m tall.</summary>
    static void House(string pillars, string slabs, float x, float baseY, float z)
    {
        void Pair(float dx, float dz, bool turned)
        {
            for (int i = 0; i < 2; i++) Block(pillars + "-pillar", x + dx, baseY + 1.25f + 2.5f * i, z + dz, turned ? 90 : 0);
        }
        Pair(-3, -3, false);
        Pair(3, -3, true);
        Pair(3, 3, false);
        Pair(-3, 3, true);
        Block(slabs + "-slab", x - 3, baseY + 5.25f, z, 90);
        Block(slabs + "-slab", x + 3, baseY + 5.25f, z, 90);
        Block(slabs + "-slab", x, baseY + 5.75f, z + 3);
        Block(slabs + "-slab", x, baseY + 5.75f, z - 3);
    }
}
