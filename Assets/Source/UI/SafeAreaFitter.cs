using UnityEngine;

/// <summary>Keeps a full-screen RectTransform inside the part of the screen a phone leaves clear.</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    Rect mApplied;
    Vector2Int mScreen;

    void OnEnable()
    {
        Apply(Screen.safeArea);
    }

    void Update()
    {
        if (mApplied != Screen.safeArea || mScreen.x != Screen.width || mScreen.y != Screen.height)
            Apply(Screen.safeArea);
    }

    /// <summary>Fits the rect to <paramref name="area"/>, given in screen pixels.</summary>
    public void Apply(Rect area)
    {
        mApplied = area;
        mScreen = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width <= 0 || Screen.height <= 0) return;

        var rect = (RectTransform)transform;
        Vector2 min = area.position;
        Vector2 max = area.position + area.size;
        min.x /= Screen.width;
        min.y /= Screen.height;
        max.x /= Screen.width;
        max.y /= Screen.height;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
