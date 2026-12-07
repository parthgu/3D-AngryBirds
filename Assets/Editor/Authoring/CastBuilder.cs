using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static AuthoringKit;

/// <summary>
/// Builds the cast: the three birds the launcher throws and the raccoon they are
/// thrown at, each from primitives, plus their definition assets and HUD icons
/// (rendered from the models, so an icon always matches its character).
///
/// A character's look is only the "Visual" child of its prefab. Behaviour lives in
/// Projectile / Enemy and the definition assets, so swapping the cast means
/// changing this file and running Tools > Game > Rebuild Cast.
/// </summary>
public static class CastBuilder
{
    const string IconDir = "Assets/UI/Sprites/Cast";

    [MenuItem("Tools/Game/Rebuild Cast")]
    public static void Build()
    {
        EnsureDir(PrefabDir);
        EnsureDir(IconDir);
        EnsureDir(LevelDir + "/Cast");
        Materials();

        var bounce = new PhysicsMaterial("Bird") { bounciness = 0.3f, dynamicFriction = 0.5f, staticFriction = 0.5f };
        bounce = SaveAsset(bounce, "Assets/Art/Physics/Bird.physicMaterial");

        // Wren: small and round with a cocked tail. One hard wing-beat hops it upward.
        ProjectileDefinition wren = Bird("wren", "Wren", 0.6f, 1.9f, bounce, BuildWren, "FFE9A8", "E8A25C", "C8824A");
        wren.ability = AbilityKind.Flap;
        wren.abilityLabel = "FLAP";
        wren.impactDamage = 1f;
        wren.launchSound = Clip("chirp_wren");
        wren.abilitySound = Clip("ability_flap");

        // Woodpecker: long chisel beak and a red cap. It drills straight through wood.
        ProjectileDefinition woodpecker = Bird("woodpecker", "Woodpecker", 0.7f, 2.5f, bounce, BuildWoodpecker, "FFFFFF", "F26D6D", "E84545");
        woodpecker.ability = AbilityKind.Drill;
        woodpecker.abilityLabel = "DRILL";
        woodpecker.impactDamage = 1.1f;
        woodpecker.launchSound = Clip("chirp_woodpecker");
        woodpecker.abilitySound = Clip("ability_drill");

        // Kingfisher: big head, dagger beak, teal over orange. It stops and plunges.
        ProjectileDefinition kingfisher = Bird("kingfisher", "Kingfisher", 0.7f, 2.6f, bounce, BuildKingfisher, "D8FBFF", "39C6D8", "FF9A4D");
        kingfisher.ability = AbilityKind.Dive;
        kingfisher.abilityLabel = "DIVE";
        kingfisher.impactDamage = 1.2f;
        kingfisher.diveForwardKeep = 0.05f;
        kingfisher.launchSound = Clip("chirp_kingfisher");
        kingfisher.abilitySound = Clip("ability_dive");

        EnemyDefinition raccoon = Raccoon();
        AssetDatabase.SaveAssets();

        // Icons last, once the prefabs exist on disk.
        wren.icon = RenderIcon(wren.prefab.gameObject, "wren", 0.95f, new Vector3(1f, 0.22f, 0.6f));
        woodpecker.icon = RenderIcon(woodpecker.prefab.gameObject, "woodpecker", 1.2f, new Vector3(1f, 0.22f, 0.6f));
        kingfisher.icon = RenderIcon(kingfisher.prefab.gameObject, "kingfisher", 1.25f, new Vector3(1f, 0.22f, 0.6f));
        raccoon.icon = RenderIcon(raccoon.prefab.gameObject, "raccoon", 1.3f, new Vector3(0.45f, 0.15f, 1f));
        foreach (Object o in new Object[] { wren, woodpecker, kingfisher, raccoon }) EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssets();
        Debug.Log("Cast rebuilt: wren, woodpecker, kingfisher, raccoon.");
    }

    static void Materials()
    {
        Toon("Ink", "1B2040", 0.15f, 0.6f, 0.03f, "8A86C8");
        Toon("Cream", "FFF4DC", 0.2f, 0f, 0.05f, "C9B6D8");
        Toon("White", "FFFFFF", 0.2f, 0f, 0.05f, "BFC0EE");
        Toon("Beak", "F2A93B", 0.3f, 0.6f, 0.06f, "B8707A");
        Toon("WrenBrown", "C8824A", 0.3f, 0.3f, 0.05f, "A07090");
        Toon("WrenDark", "8A5A3A", 0.25f, 0f, 0.05f, "8A6FA0");
        Toon("PeckerRed", "E84545", 0.3f, 0.5f, 0.05f, "B0507A");
        Toon("PeckerBeak", "D9D6EA", 0.25f, 0.5f, 0.05f, "9A96D0");
        Toon("FisherTeal", "19B6C9", 0.35f, 0.7f, 0.05f, "5E7FD0");
        Toon("FisherDeep", "0E8FA6", 0.3f, 0.3f, 0.05f, "5570C0");
        Toon("FisherOrange", "FF8A3D", 0.3f, 0.3f, 0.05f, "C06A80");
        Toon("RaccoonFur", "9C93D6", 0.35f, 0.3f, 0.05f);
        Toon("RaccoonDark", "2E2A5E", 0.25f, 0.4f, 0.04f, "7A76C0");
    }

    // ---- Birds (forward is +Z) --------------------------------------------------

    delegate Transform[] BirdModel(Transform visual);

    static ProjectileDefinition Bird(string id, string displayName, float radius, float mass, PhysicsMaterial physics, BirdModel model,
        string trailStart, string trailMid, string trailEnd)
    {
        var root = new GameObject(displayName);
        var body = root.AddComponent<Rigidbody>();
        body.mass = mass;
        body.angularDamping = 0.4f;
        var sphere = root.AddComponent<SphereCollider>();
        sphere.radius = radius;
        sphere.sharedMaterial = physics;
        var projectile = root.AddComponent<Projectile>();

        Transform visual = Group("Visual", root.transform, Vector3.zero, Vector3.zero);
        Transform[] wings = model(visual);

        var trailGo = new GameObject("Trail");
        trailGo.transform.SetParent(root.transform, false);
        var trail = trailGo.AddComponent<TrailRenderer>();
        trail.sharedMaterial = Mat("Trail");
        trail.time = 0.5f;
        trail.minVertexDistance = 0.25f;
        trail.numCapVertices = 4;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.widthCurve = new AnimationCurve(new Keyframe(0, radius * 1.35f), new Keyframe(0.35f, radius * 0.8f), new Keyframe(1, 0f));
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Hex(trailStart), 0f), new GradientColorKey(Hex(trailMid), 0.3f), new GradientColorKey(Hex(trailEnd), 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
        trail.emitting = false;

        var sparksGo = new GameObject("FlightSparks");
        sparksGo.transform.SetParent(root.transform, false);
        var sparks = sparksGo.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = sparks.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.26f);
        main.startColor = new ParticleSystem.MinMaxGradient(Hex(trailStart), Hex(trailMid));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;
        ParticleSystem.EmissionModule emission = sparks.emission;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 2f;
        ParticleSystem.ShapeModule shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius * 0.6f;
        ParticleSystem.SizeOverLifetimeModule size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
        var sparksRenderer = sparksGo.GetComponent<ParticleSystemRenderer>();
        sparksRenderer.sharedMaterial = Mat("ParticleDisc");
        sparksRenderer.shadowCastingMode = ShadowCastingMode.Off;

        SetRef(projectile, "visual", visual);
        SetRef(projectile, "wings", wings);
        SetRef(projectile, "trail", trail);
        SetRef(projectile, "flightSparks", sparks);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/" + displayName + ".prefab");
        Object.DestroyImmediate(root);

        ProjectileDefinition definition = Asset<ProjectileDefinition>(LevelDir + "/Cast/" + displayName + ".asset");
        definition.id = id;
        definition.displayName = displayName;
        definition.prefab = prefab.GetComponent<Projectile>();
        definition.mass = mass;
        definition.radius = radius;
        definition.speedScale = 1f;
        return definition;
    }

    // A wing: a pivot at the shoulder with a flattened sphere reaching outward. Returns right then left.
    static Transform[] Wings(Transform visual, Material material, float x, float y, float z, Vector3 size, float sweep)
    {
        var wings = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1f : -1f;
            Transform pivot = Group(i == 0 ? "WingRight" : "WingLeft", visual, new Vector3(side * x, y, z), Vector3.zero);
            Part("Feathers", Sphere, material, pivot, new Vector3(side * size.x * 0.42f, 0f, -size.z * 0.12f), new Vector3(0f, -side * sweep, 0f), size);
            wings[i] = pivot;
        }
        return wings;
    }

    static void Eyes(Transform visual, float x, float y, float z, float size, bool whites)
    {
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1f : -1f;
            if (whites) Part("EyeWhite", Sphere, Mat("White"), visual, new Vector3(side * x, y, z), new Vector3(0, side * 16f, 0), new Vector3(size * 1.7f, size * 1.9f, size * 0.7f), false);
            Part("Eye", Sphere, Mat("Ink"), visual, new Vector3(side * x, y, z + (whites ? size * 0.3f : 0f)), new Vector3(-6f, side * 16f, 0), new Vector3(size, size * 1.3f, size * 0.7f), false);
            Part("Glint", Sphere, Mat("White"), visual, new Vector3(side * x + size * 0.18f, y + size * 0.45f, z + size * (whites ? 0.62f : 0.36f)), Vector3.zero, Vector3.one * size * 0.36f, false);
        }
    }

    static Transform[] BuildWren(Transform v)
    {
        Part("Body", Sphere, Mat("WrenBrown"), v, new Vector3(0, -0.02f, -0.03f), Vector3.zero, new Vector3(1.1f, 1.04f, 1.18f));
        Part("Belly", Sphere, Mat("Cream"), v, new Vector3(0, -0.16f, 0.12f), Vector3.zero, new Vector3(0.92f, 0.8f, 0.96f));
        Part("Head", Sphere, Mat("WrenBrown"), v, new Vector3(0, 0.2f, 0.3f), Vector3.zero, new Vector3(0.8f, 0.72f, 0.76f));
        // The wren's pale eye stripe, sweeping back from the beak.
        Part("StripeL", Sphere, Mat("Cream"), v, new Vector3(-0.27f, 0.36f, 0.38f), new Vector3(-14f, -22f, 0), new Vector3(0.1f, 0.09f, 0.46f), false);
        Part("StripeR", Sphere, Mat("Cream"), v, new Vector3(0.27f, 0.36f, 0.38f), new Vector3(-14f, 22f, 0), new Vector3(0.1f, 0.09f, 0.46f), false);
        Eyes(v, 0.25f, 0.24f, 0.58f, 0.13f, false);
        Part("Beak", Cone, Mat("Beak"), v, new Vector3(0, 0.16f, 0.6f), new Vector3(84f, 0, 0), new Vector3(0.17f, 0.4f, 0.15f));
        // The cocked tail that makes a wren a wren.
        Transform tail = Group("Tail", v, new Vector3(0, 0.16f, -0.46f), new Vector3(58f, 0, 0));
        Part("Feathers", RoundedCube, Mat("WrenDark"), tail, new Vector3(0, 0, -0.3f), Vector3.zero, new Vector3(0.36f, 0.1f, 0.62f));
        Part("Bar1", RoundedCube, Mat("Cream"), tail, new Vector3(0, 0.005f, -0.26f), Vector3.zero, new Vector3(0.38f, 0.11f, 0.06f), false);
        Part("Bar2", RoundedCube, Mat("Cream"), tail, new Vector3(0, 0.005f, -0.44f), Vector3.zero, new Vector3(0.38f, 0.11f, 0.06f), false);
        return Wings(v, Mat("WrenDark"), 0.4f, 0.04f, -0.02f, new Vector3(0.62f, 0.12f, 0.58f), 20f);
    }

    static Transform[] BuildWoodpecker(Transform v)
    {
        Part("Body", Sphere, Mat("Ink"), v, new Vector3(0, -0.04f, -0.08f), Vector3.zero, new Vector3(1.2f, 1.22f, 1.36f));
        Part("Belly", Sphere, Mat("White"), v, new Vector3(0, -0.2f, 0.1f), Vector3.zero, new Vector3(1.0f, 0.96f, 1.08f));
        Part("Head", Sphere, Mat("Ink"), v, new Vector3(0, 0.3f, 0.34f), Vector3.zero, new Vector3(0.84f, 0.8f, 0.84f));
        Part("CheekL", Sphere, Mat("White"), v, new Vector3(-0.26f, 0.2f, 0.46f), Vector3.zero, new Vector3(0.4f, 0.4f, 0.5f), false);
        Part("CheekR", Sphere, Mat("White"), v, new Vector3(0.26f, 0.2f, 0.46f), Vector3.zero, new Vector3(0.4f, 0.4f, 0.5f), false);
        // Red cap running into a crest at the back of the head.
        Part("Cap", Sphere, Mat("PeckerRed"), v, new Vector3(0, 0.56f, 0.3f), new Vector3(-12f, 0, 0), new Vector3(0.6f, 0.34f, 0.74f));
        Part("Crest", Cone, Mat("PeckerRed"), v, new Vector3(0, 0.56f, 0.06f), new Vector3(-55f, 0, 0), new Vector3(0.36f, 0.5f, 0.3f));
        Eyes(v, 0.27f, 0.36f, 0.64f, 0.12f, true);
        // The chisel.
        Part("Beak", Cone, Mat("PeckerBeak"), v, new Vector3(0, 0.22f, 0.66f), new Vector3(88f, 0, 0), new Vector3(0.22f, 0.92f, 0.2f));
        Transform tail = Group("Tail", v, new Vector3(0, -0.12f, -0.68f), new Vector3(-18f, 0, 0));
        Part("Feathers", RoundedCube, Mat("Ink"), tail, new Vector3(0, 0, -0.22f), Vector3.zero, new Vector3(0.34f, 0.1f, 0.6f));
        Transform[] wings = Wings(v, Mat("Ink"), 0.46f, 0.02f, -0.06f, new Vector3(0.74f, 0.13f, 0.7f), 22f);
        foreach (Transform wing in wings)
        {
            float side = wing.localPosition.x > 0 ? 1f : -1f;
            Part("Spot1", Sphere, Mat("White"), wing, new Vector3(side * 0.24f, 0.05f, 0.02f), Vector3.zero, new Vector3(0.2f, 0.06f, 0.16f), false);
            Part("Spot2", Sphere, Mat("White"), wing, new Vector3(side * 0.44f, 0.04f, -0.12f), Vector3.zero, new Vector3(0.16f, 0.06f, 0.13f), false);
        }
        return wings;
    }

    static Transform[] BuildKingfisher(Transform v)
    {
        Part("Body", Sphere, Mat("FisherTeal"), v, new Vector3(0, -0.06f, -0.12f), Vector3.zero, new Vector3(1.16f, 1.1f, 1.26f));
        Part("Belly", Sphere, Mat("FisherOrange"), v, new Vector3(0, -0.22f, 0.02f), Vector3.zero, new Vector3(1.0f, 0.9f, 1.08f));
        // A head almost as big as the body.
        Part("Head", Sphere, Mat("FisherTeal"), v, new Vector3(0, 0.26f, 0.34f), Vector3.zero, new Vector3(0.98f, 0.86f, 0.92f));
        Part("Throat", Sphere, Mat("White"), v, new Vector3(0, 0.02f, 0.6f), Vector3.zero, new Vector3(0.5f, 0.34f, 0.34f), false);
        Part("CheekL", Sphere, Mat("FisherOrange"), v, new Vector3(-0.36f, 0.2f, 0.52f), Vector3.zero, new Vector3(0.26f, 0.22f, 0.3f), false);
        Part("CheekR", Sphere, Mat("FisherOrange"), v, new Vector3(0.36f, 0.2f, 0.52f), Vector3.zero, new Vector3(0.26f, 0.22f, 0.3f), false);
        Eyes(v, 0.3f, 0.38f, 0.68f, 0.13f, false);
        // The dagger.
        Part("Beak", Cone, Mat("Ink"), v, new Vector3(0, 0.22f, 0.74f), new Vector3(90f, 0, 0), new Vector3(0.24f, 1.05f, 0.2f));
        Transform tail = Group("Tail", v, new Vector3(0, -0.08f, -0.66f), new Vector3(-8f, 0, 0));
        Part("Feathers", RoundedCube, Mat("FisherDeep"), tail, new Vector3(0, 0, -0.14f), Vector3.zero, new Vector3(0.38f, 0.1f, 0.4f));
        return Wings(v, Mat("FisherDeep"), 0.46f, 0.0f, -0.08f, new Vector3(0.72f, 0.13f, 0.66f), 22f);
    }

    // ---- Raccoon (forward is +Z; fits the 1 m sphere collider) ---------------------

    static EnemyDefinition Raccoon()
    {
        var root = new GameObject("Raccoon");
        var body = root.AddComponent<Rigidbody>();
        body.mass = 0.8f;
        body.angularDamping = 0.3f;
        root.AddComponent<SphereCollider>().radius = 1f;
        // A small flat foot so it stands still on a slope until something knocks it.
        var stand = root.AddComponent<BoxCollider>();
        stand.center = new Vector3(0, -0.99f, 0);
        stand.size = new Vector3(0.5f, 0.02f, 0.5f);
        var enemy = root.AddComponent<Enemy>();

        Transform v = Group("Visual", root.transform, Vector3.zero, Vector3.zero);
        Material fur = Mat("RaccoonFur"), dark = Mat("RaccoonDark"), cream = Mat("Cream");
        Part("Body", Sphere, fur, v, new Vector3(0, -0.36f, -0.02f), Vector3.zero, new Vector3(1.42f, 1.26f, 1.3f));
        Part("Belly", Sphere, cream, v, new Vector3(0, -0.4f, 0.24f), Vector3.zero, new Vector3(1.0f, 0.94f, 0.9f));
        Part("Head", Sphere, fur, v, new Vector3(0, 0.4f, 0.06f), Vector3.zero, new Vector3(1.26f, 1.02f, 1.06f));
        // The mask: a dark band across the eyes, with pale brows above and a pale muzzle below.
        Part("Mask", Sphere, dark, v, new Vector3(0, 0.44f, 0.2f), Vector3.zero, new Vector3(1.2f, 0.42f, 0.9f));
        Part("Brow", Sphere, cream, v, new Vector3(0, 0.64f, 0.26f), Vector3.zero, new Vector3(0.96f, 0.2f, 0.7f), false);
        Part("Muzzle", Sphere, cream, v, new Vector3(0, 0.26f, 0.46f), Vector3.zero, new Vector3(0.56f, 0.4f, 0.5f));
        Part("Nose", Sphere, Mat("Ink"), v, new Vector3(0, 0.33f, 0.7f), Vector3.zero, new Vector3(0.18f, 0.13f, 0.13f), false);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1f : -1f;
            Part("EyeWhite", Sphere, Mat("White"), v, new Vector3(side * 0.28f, 0.47f, 0.56f), new Vector3(0, side * 14f, 0), new Vector3(0.22f, 0.24f, 0.12f), false);
            Part("Pupil", Sphere, Mat("Ink"), v, new Vector3(side * 0.28f, 0.46f, 0.61f), new Vector3(0, side * 14f, 0), new Vector3(0.11f, 0.13f, 0.08f), false);
            Part("Ear", Sphere, fur, v, new Vector3(side * 0.46f, 0.86f, 0.0f), new Vector3(0, 0, -side * 18f), new Vector3(0.44f, 0.46f, 0.2f));
            Part("EarInner", Sphere, dark, v, new Vector3(side * 0.46f, 0.86f, 0.07f), new Vector3(0, 0, -side * 18f), new Vector3(0.26f, 0.28f, 0.12f), false);
            Part("Arm", Sphere, fur, v, new Vector3(side * 0.64f, -0.26f, 0.2f), new Vector3(0, 0, side * 22f), new Vector3(0.32f, 0.5f, 0.32f));
            Part("Paw", Sphere, dark, v, new Vector3(side * 0.7f, -0.48f, 0.26f), Vector3.zero, new Vector3(0.26f, 0.22f, 0.26f), false);
            Part("Foot", Sphere, dark, v, new Vector3(side * 0.36f, -0.88f, 0.22f), Vector3.zero, new Vector3(0.48f, 0.24f, 0.62f));
        }
        // The ringed tail, curling up behind.
        Transform tail = Group("Tail", v, new Vector3(0, -0.6f, -0.5f), Vector3.zero);
        Vector3[] rings = { new Vector3(0, 0.02f, -0.2f), new Vector3(0, 0.2f, -0.4f), new Vector3(0, 0.44f, -0.52f), new Vector3(0, 0.7f, -0.54f), new Vector3(0, 0.94f, -0.46f) };
        float[] sizes = { 0.46f, 0.44f, 0.4f, 0.36f, 0.28f };
        for (int i = 0; i < rings.Length; i++)
            Part("Ring" + i, Sphere, i % 2 == 0 ? fur : dark, tail, rings[i], Vector3.zero, Vector3.one * sizes[i]);

        SetRef(enemy, "visual", v);
        SetRef(enemy, "sway", tail);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Raccoon.prefab");
        Object.DestroyImmediate(root);

        EnemyDefinition definition = Asset<EnemyDefinition>(LevelDir + "/Cast/Raccoon.asset");
        definition.id = "raccoon";
        definition.prefab = prefab.GetComponent<Enemy>();
        definition.score = 500;
        definition.knockoutSpeed = 5f;
        definition.projectileKnockoutSpeed = 2f;
        definition.knockoutSound = Clip("knockout_squeak");
        return definition;
    }

    // ---- Icons ----------------------------------------------------------------------

    // Renders the model on a transparent background from the given direction and saves it as a sprite.
    static Sprite RenderIcon(GameObject prefab, string name, float halfHeight, Vector3 from)
    {
        const int size = 256;
        Vector3 spot = new Vector3(0f, 500f, 0f);
        // Turned half round so the side the camera sees is the one the sun lights.
        GameObject model = Object.Instantiate(prefab, spot, Quaternion.Euler(0f, 180f, 0f));
        from = new Vector3(-from.x, from.y, -from.z);
        foreach (var body in model.GetComponentsInChildren<Rigidbody>()) body.isKinematic = true;
        foreach (var trail in model.GetComponentsInChildren<TrailRenderer>()) trail.enabled = false;

        var camGo = new GameObject("IconCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = halfHeight;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 30f;
        cam.allowHDR = false;
        cam.allowMSAA = true;
        camGo.transform.position = spot + from.normalized * 10f;
        camGo.transform.LookAt(spot, Vector3.up);
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = false;
        data.renderShadows = false;

        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;
        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        cam.targetTexture = rt;
        cam.Render();
        RenderSettings.fog = fog;

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;

        string path = IconDir + "/" + name + ".png";
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(texture);
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(model);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
