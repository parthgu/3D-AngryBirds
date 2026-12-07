using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Gives a button weight: it grows on hover, dips when pressed, and clicks.</summary>
[RequireComponent(typeof(Selectable))]
public class UIButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    [SerializeField] float hoverScale = 1.06f;
    [SerializeField] float pressScale = 0.93f;
    [SerializeField] bool backSound;

    Selectable mSelectable;
    bool mHover;
    bool mPressed;
    float mScale = 1f;

    void Awake()
    {
        mSelectable = GetComponent<Selectable>();
    }

    void OnEnable()
    {
        mHover = mPressed = false;
        mScale = 1f;
        transform.localScale = Vector3.one;
    }

    public void OnPointerEnter(PointerEventData eventData) { mHover = true; }
    public void OnPointerExit(PointerEventData eventData) { mHover = false; mPressed = false; }
    public void OnPointerDown(PointerEventData eventData) { mPressed = true; }
    public void OnPointerUp(PointerEventData eventData) { mPressed = false; }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!mSelectable.IsInteractable() || AudioDirector.Instance == null) return;
        if (backSound) AudioDirector.Instance.PlayBack();
        else AudioDirector.Instance.PlayClick();
    }

    void Update()
    {
        float target = 1f;
        if (mSelectable.IsInteractable())
        {
            if (mPressed) target = pressScale;
            else if (mHover) target = hoverScale;
        }
        mScale = Ease.Damp(mScale, target, 22f, Time.unscaledDeltaTime);
        transform.localScale = Vector3.one * mScale;
    }
}
