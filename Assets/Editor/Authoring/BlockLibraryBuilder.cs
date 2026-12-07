using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the block library: every shape in every material. Add a shape or a
/// material to the tables below and run Tools > Game > Rebuild Block Library.
/// Block ids are "material-shape", for example "wood-pillar".
/// </summary>
public static class BlockLibraryBuilder
{
    public const string BlockDir = AuthoringKit.LevelDir + "/Blocks";
    public const string MaterialDir = AuthoringKit.LevelDir + "/Materials";

    struct Shape
    {
        public string id;
        public Vector3 size;
        public Shape(string id, float x, float y, float z) { this.id = id; size = new Vector3(x, y, z); }
    }

    static readonly Shape[] Shapes =
    {
        new Shape("pillar", 0.5f, 2.5f, 1.5f),
        new Shape("post", 0.8f, 2.5f, 0.8f),
        new Shape("slab", 6.5f, 0.5f, 1.625f),
        new Shape("plank", 3.5f, 0.4f, 1.4f),
        new Shape("cube", 1.5f, 1.5f, 1.5f),
        new Shape("brick", 2.5f, 1f, 1.25f),
        new Shape("panel", 0.4f, 2.5f, 3f),
    };

    [MenuItem("Tools/Game/Rebuild Block Library")]
    public static void Build()
    {
        AuthoringKit.EnsureDir(BlockDir);
        AuthoringKit.EnsureDir(MaterialDir);
        AuthoringKit.EnsureDir("Assets/Art/Physics");

        // Light and brittle: snaps when hit and often when it falls.
        BlockMaterialDefinition balsa = Material("balsa", "Balsa", "FBEFCF", SurfaceKind.Brittle, 0.35f, 6f, 2.5f, 0.78f, false, 100, 30, 0.45f, 0.15f,
            new[] { "impact_balsa_1", "impact_balsa_2" }, "break_balsa");
        // Sturdy: takes a couple of good hits.
        BlockMaterialDefinition wood = Material("wood", "Wood", "EE8A68", SurfaceKind.Wood, 0.64f, 45f, 5f, 0.45f, false, 200, 50, 0.6f, 0.1f,
            new[] { "impact_wood_1", "impact_wood_2", "impact_wood_3" }, "break_wood");
        // Heavy and unbreakable: it can only be pushed over or gone around.
        BlockMaterialDefinition stone = Material("stone", "Stone", "5878B4", SurfaceKind.Stone, 2.2f, 1000f, 20f, 0f, true, 0, 80, 0.8f, 0.02f,
            new[] { "impact_stone_1", "impact_stone_2" }, null);

        foreach (Shape shape in Shapes)
        {
            Mesh mesh = AuthoringKit.SaveAsset(AuthoringKit.RoundedBox(shape.size, 0.07f, 3), AuthoringKit.MeshDir + "/Block_" + shape.id + ".asset");
            foreach (BlockMaterialDefinition material in new[] { balsa, wood, stone })
            {
                string id = material.id + "-" + shape.id;
                BlockDefinition block = AuthoringKit.Asset<BlockDefinition>(BlockDir + "/" + id + ".asset");
                block.id = id;
                block.size = shape.size;
                block.mesh = mesh;
                block.material = material;
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Block library rebuilt: " + Shapes.Length + " shapes in 3 materials.");
    }

    static BlockMaterialDefinition Material(string id, string displayName, string hex, SurfaceKind surface, float density, float strength, float threshold,
        float punchThrough, bool unbreakable, int breakScore, int toppleScore, float friction, float bounce, string[] impacts, string breakSound)
    {
        Material look = AuthoringKit.Toon("Block_" + id, hex, id == "stone" ? 0.1f : 0.18f, 0f, 0.05f, id == "stone" ? "7C74C8" : null);
        var physics = new PhysicsMaterial(displayName) { dynamicFriction = friction, staticFriction = friction, bounciness = bounce };
        physics = AuthoringKit.SaveAsset(physics, "Assets/Art/Physics/" + displayName + ".physicMaterial");

        BlockMaterialDefinition material = AuthoringKit.Asset<BlockMaterialDefinition>(MaterialDir + "/" + id + ".asset");
        material.id = id;
        material.displayName = displayName;
        material.material = look;
        material.debrisColor = AuthoringKit.Hex(hex);
        material.surface = surface;
        material.density = density;
        material.physicsMaterial = physics;
        material.unbreakable = unbreakable;
        material.strength = strength;
        material.damageThreshold = threshold;
        material.punchThrough = punchThrough;
        material.breakScore = breakScore;
        material.toppleScore = toppleScore;
        material.impactSounds = System.Array.ConvertAll(impacts, AuthoringKit.Clip);
        material.breakSound = breakSound != null ? AuthoringKit.Clip(breakSound) : null;
        return material;
    }

    public static BlockDefinition Block(string id)
    {
        var block = AssetDatabase.LoadAssetAtPath<BlockDefinition>(BlockDir + "/" + id + ".asset");
        if (block == null) throw new System.Exception("No block '" + id + "'. Run Tools > Game > Rebuild Block Library.");
        return block;
    }
}
