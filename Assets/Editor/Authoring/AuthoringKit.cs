using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Shared helpers for the authoring tools under Tools > Game: generated meshes, toon
/// materials, asset saving that keeps GUIDs stable, and building models from parts.
/// </summary>
public static class AuthoringKit
{
    public const string MeshDir = "Assets/Art/Meshes";
    public const string MatDir = "Assets/Art/Materials";
    public const string PrefabDir = "Assets/Prefabs";
    public const string LevelDir = "Assets/Levels";

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }

    public static void EnsureDir(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureDir(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static readonly Dictionary<PrimitiveType, Mesh> sPrimitives = new Dictionary<PrimitiveType, Mesh>();

    /// <summary>The mesh Unity's own primitive uses.</summary>
    public static Mesh Primitive(PrimitiveType type)
    {
        if (sPrimitives.TryGetValue(type, out Mesh cached) && cached != null) return cached;
        GameObject go = GameObject.CreatePrimitive(type);
        Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(go);
        sPrimitives[type] = mesh;
        return mesh;
    }

    public static Mesh Sphere { get { return Primitive(PrimitiveType.Sphere); } }
    public static Mesh Cylinder { get { return Primitive(PrimitiveType.Cylinder); } }
    public static Mesh Quad { get { return Primitive(PrimitiveType.Quad); } }
    public static Mesh Cone { get { return AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Cone.asset"); } }
    public static Mesh RoundedCube { get { return AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/RoundedCube.asset"); } }

    /// <summary>Creates the asset, or overwrites the one already at the path so references to it survive.</summary>
    public static T SaveAsset<T>(T asset, string path) where T : Object
    {
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
        if (asset is Mesh mesh && existing is Mesh target)
        {
            target.Clear();
            target.vertices = mesh.vertices;
            target.normals = mesh.normals;
            target.uv = mesh.uv;
            target.triangles = mesh.triangles;
            target.RecalculateBounds();
        }
        else
        {
            EditorUtility.CopySerialized(asset, existing);
        }
        EditorUtility.SetDirty(existing);
        return existing;
    }

    /// <summary>Loads the ScriptableObject at the path, creating it if it is not there yet.</summary>
    public static T Asset<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        EditorUtility.SetDirty(asset);
        return asset;
    }

    public static Material Mat(string name) { return AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat"); }

    /// <summary>A Game/Toon material in the given colour.</summary>
    public static Material Toon(string name, string hex, float rim = 0.22f, float highlight = 0f, float highlightSize = 0.05f, string shade = null)
    {
        var mat = new Material(Shader.Find("Game/Toon"));
        mat.SetColor("_BaseColor", Hex(hex));
        mat.SetColor("_ShadeTint", shade != null ? Hex(shade) : new Color(0.56f, 0.53f, 0.86f, 1f));
        mat.SetColor("_RimColor", new Color(1f, 0.93f, 0.8f, rim));
        mat.SetColor("_SpecColor", new Color(1f, 1f, 1f, highlight));
        mat.SetFloat("_SpecSize", highlightSize);
        mat.enableInstancing = true;
        return SaveAsset(mat, MatDir + "/" + name + ".mat");
    }

    /// <summary>A box with rounded edges, built to the exact size so the bevel is not stretched.</summary>
    public static Mesh RoundedBox(Vector3 size, float radius, int segments)
    {
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();
        Vector3 h = size * 0.5f;
        radius = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
        Vector3 inner = h - Vector3.one * radius;
        int[][] faces = { new[] { 2, 1, 0, 1 }, new[] { 2, 1, 0, -1 }, new[] { 0, 2, 1, 1 }, new[] { 0, 2, 1, -1 }, new[] { 0, 1, 2, 1 }, new[] { 0, 1, 2, -1 } };
        foreach (int[] face in faces)
        {
            int ua = face[0], va = face[1], wa = face[2];
            float sign = face[3];
            List<float> us = EdgeCoords(h[ua], radius, segments);
            List<float> vs = EdgeCoords(h[va], radius, segments);
            int start = verts.Count;
            for (int j = 0; j < vs.Count; j++)
            {
                for (int i = 0; i < us.Count; i++)
                {
                    Vector3 p = Vector3.zero;
                    p[ua] = us[i];
                    p[va] = vs[j];
                    p[wa] = sign * h[wa];
                    var c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                    Vector3 n = (p - c).normalized;
                    verts.Add(c + n * radius);
                    norms.Add(n);
                }
            }
            Vector3 uDir = Vector3.zero, vDir = Vector3.zero, wDir = Vector3.zero;
            uDir[ua] = 1f;
            vDir[va] = 1f;
            wDir[wa] = sign;
            bool flip = Vector3.Dot(Vector3.Cross(uDir, vDir), wDir) > 0f;
            for (int j = 0; j < vs.Count - 1; j++)
            {
                for (int i = 0; i < us.Count - 1; i++)
                {
                    int i0 = start + j * us.Count + i, i1 = i0 + 1, i2 = i0 + us.Count, i3 = i2 + 1;
                    if (flip) { tris.Add(i0); tris.Add(i1); tris.Add(i2); tris.Add(i1); tris.Add(i3); tris.Add(i2); }
                    else { tris.Add(i0); tris.Add(i2); tris.Add(i1); tris.Add(i1); tris.Add(i2); tris.Add(i3); }
                }
            }
        }
        var mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, new Vector2[verts.Count]);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static List<float> EdgeCoords(float half, float radius, int segments)
    {
        var list = new List<float>();
        for (int i = 0; i <= segments; i++) list.Add(-half + radius - radius * Mathf.Tan((1f - i / (float)segments) * Mathf.PI / 4f));
        for (int i = 0; i <= segments; i++) list.Add(half - radius + radius * Mathf.Tan((i / (float)segments) * Mathf.PI / 4f));
        return list;
    }

    /// <summary>Adds one mesh part to a model.</summary>
    public static GameObject Part(string name, Mesh mesh, Material material, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, bool shadows = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    public static Transform Group(string name, Transform parent, Vector3 position, Vector3 euler)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localEulerAngles = euler;
        return go.transform;
    }

    /// <summary>Sets a serialised object reference (or an array of them) on a component.</summary>
    public static void SetRef(Object target, string field, params Object[] values)
    {
        var so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) throw new System.Exception("No field '" + field + "' on " + target);
        if (property.isArray)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        else
        {
            property.objectReferenceValue = values.Length > 0 ? values[0] : null;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static AudioClip Clip(string name)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + name + ".wav");
    }
}
