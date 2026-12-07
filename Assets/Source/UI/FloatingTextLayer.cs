using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Score numbers that pop out of the world where the points were earned, rise and fade.
/// Labels are pooled; the layer follows the world point with the camera each frame.
/// </summary>
public class FloatingTextLayer : MonoBehaviour
{
    [SerializeField] GameFlow flow;
    [SerializeField] Camera mainCamera;
    [SerializeField] TextMeshProUGUI template;
    [SerializeField] int poolSize = 16;
    [Tooltip("Small block scores closer together than this are dropped.")]
    [SerializeField] float minorInterval = 0.12f;

    class Entry
    {
        public TextMeshProUGUI label;
        public RectTransform rect;
        public Vector3 world;
        public float age;
        public float life;
        public float size;
        public bool active;
    }

    readonly List<Entry> mEntries = new List<Entry>();
    RectTransform mRoot;
    float mNextMinor;

    void Awake()
    {
        mRoot = (RectTransform)transform;
        template.gameObject.SetActive(false);
        for (int i = 0; i < poolSize; i++)
        {
            TextMeshProUGUI label = Instantiate(template, transform);
            mEntries.Add(new Entry { label = label, rect = label.rectTransform });
        }
    }

    void OnEnable() { flow.ScoreAdded += OnScoreAdded; }
    void OnDisable() { flow.ScoreAdded -= OnScoreAdded; }

    void OnScoreAdded(int total, int points, Vector3 world, bool major)
    {
        if (!major)
        {
            if (Time.unscaledTime < mNextMinor) return;
            mNextMinor = Time.unscaledTime + minorInterval;
        }
        Spawn("+" + points, world + Vector3.up * (major ? 1.2f : 0.4f), major ? Palette.Accent : Palette.Text, major ? 1f : 0.5f, major ? 1.3f : 0.8f);
    }

    public void Spawn(string text, Vector3 world, Color color, float size, float life)
    {
        Entry entry = null;
        for (int i = 0; i < mEntries.Count; i++)
        {
            if (!mEntries[i].active) { entry = mEntries[i]; break; }
        }
        if (entry == null) return;

        entry.active = true;
        entry.world = world;
        entry.age = 0f;
        entry.life = life;
        entry.size = size;
        entry.label.text = text;
        entry.label.color = color;
        entry.label.gameObject.SetActive(true);
        entry.rect.SetAsLastSibling();
        Place(entry);
    }

    void LateUpdate()
    {
        for (int i = 0; i < mEntries.Count; i++)
        {
            Entry entry = mEntries[i];
            if (!entry.active) continue;
            entry.age += Time.unscaledDeltaTime;
            if (entry.age >= entry.life)
            {
                entry.active = false;
                entry.label.gameObject.SetActive(false);
                continue;
            }
            Place(entry);
        }
    }

    void Place(Entry entry)
    {
        float t = entry.age / entry.life;
        Vector3 world = entry.world + Vector3.up * (Ease.OutCubic(t) * 1.6f);
        Vector3 screen = mainCamera.WorldToScreenPoint(world);
        bool visible = screen.z > 0f;
        entry.label.enabled = visible;
        if (!visible) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(mRoot, screen, null, out Vector2 local);
        entry.rect.anchoredPosition = local;
        float pop = Ease.OutBack(Mathf.Clamp01(t * 5f));
        entry.rect.localScale = Vector3.one * (entry.size * pop);
        Color c = entry.label.color;
        c.a = 1f - Mathf.Clamp01((t - 0.65f) / 0.35f);
        entry.label.color = c;
    }
}
