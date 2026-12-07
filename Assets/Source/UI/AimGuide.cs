using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The rubber band drawn under the finger while aiming: a ring where the pull
/// started, a band to the finger, and a power gauge that fills and warms up.
/// </summary>
public class AimGuide : MonoBehaviour
{
    [SerializeField] RectTransform root;
    [SerializeField] RectTransform anchorRing;
    [SerializeField] Image powerFill;
    [SerializeField] RectTransform band;
    [SerializeField] Image bandImage;
    [SerializeField] RectTransform knob;
    [SerializeField] Image knobImage;
    [SerializeField] CanvasGroup group;

    float mTarget;

    void Awake()
    {
        group.alpha = 0f;
    }

    public void Show(Vector2 startScreen, Vector2 pointerScreen, float power, bool willFire)
    {
        mTarget = 1f;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, startScreen, null, out Vector2 start);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pointerScreen, null, out Vector2 end);

        anchorRing.anchoredPosition = start;
        knob.anchoredPosition = end;

        Vector2 delta = end - start;
        band.anchoredPosition = start;
        band.sizeDelta = new Vector2(delta.magnitude, band.sizeDelta.y);
        band.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

        Color tint = willFire ? Color.Lerp(Palette.Text, Palette.Accent, Mathf.InverseLerp(0.1f, 0.6f, power)) : Palette.TextDim;
        if (power > 0.9f) tint = Color.Lerp(tint, Palette.Bad, Mathf.InverseLerp(0.9f, 1f, power) * 0.6f);
        powerFill.fillAmount = power;
        powerFill.color = tint;
        bandImage.color = Palette.WithAlpha(tint, willFire ? 0.85f : 0.4f);
        knobImage.color = tint;
        knob.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.15f, power);
    }

    public void Hide()
    {
        mTarget = 0f;
    }

    void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, mTarget, Time.unscaledDeltaTime * 10f);
    }
}
