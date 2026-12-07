using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The whole-screen drag surface behind the HUD. Press anywhere, pull back, release
/// to fire. It reads pointer events from the EventSystem, so a mouse and a finger are
/// the same thing, and buttons drawn above it take their own presses first.
///
/// Pulling works like a slingshot: down the screen winds the arm up, and sideways
/// swings the aim the opposite way. While a shot is flying, a tap uses its ability.
/// </summary>
public class AimPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] GameFlow flow;
    [SerializeField] Launcher launcher;
    [SerializeField] AimGuide guide;

    [Tooltip("Pull length for full power, as a fraction of the screen's shorter side.")]
    [SerializeField] float fullPull = 0.36f;
    [Tooltip("Sideways pull for full turn, as a fraction of the screen's shorter side.")]
    [SerializeField] float fullTurn = 0.42f;

    const int kNoPointer = int.MinValue;
    int mPointerId = kNoPointer;
    Vector2 mStart;

    public bool Dragging { get { return mPointerId != kNoPointer; } }

    bool CanAim { get { return flow.Phase == GamePhase.Aiming && !flow.Paused && launcher.CanAim; } }

    public void OnPointerDown(PointerEventData eventData)
    {
        // With a shot in the air, a tap anywhere uses its ability.
        if (flow.Phase == GamePhase.Flying)
        {
            flow.TriggerAbility();
            return;
        }
        if (Dragging || !CanAim) return;
        mPointerId = eventData.pointerId;
        mStart = eventData.position;
        launcher.BeginAim();
        Apply(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != mPointerId) return;
        Apply(eventData.position);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != mPointerId) return;
        mPointerId = kNoPointer;
        // Take the release position too: a fast flick can arrive with no drag event in between.
        Apply(eventData.position);
        launcher.Release();
        if (guide != null) guide.Hide();
    }

    void Update()
    {
        // Pausing or losing focus mid-pull must not leave the arm wound up.
        if (Dragging && (flow.Paused || flow.Phase != GamePhase.Aiming))
        {
            mPointerId = kNoPointer;
            launcher.CancelAim();
            if (guide != null) guide.Hide();
        }
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && Dragging)
        {
            mPointerId = kNoPointer;
            launcher.CancelAim();
            if (guide != null) guide.Hide();
        }
    }

    void Apply(Vector2 pointer)
    {
        float unit = Mathf.Min(Screen.width, Screen.height);
        Vector2 pull = (pointer - mStart) / unit;
        float power = Mathf.Clamp01(-pull.y / fullPull);
        float turn = Mathf.Clamp(-pull.x / fullTurn, -1f, 1f);
        launcher.SetAim(turn, power);
        if (guide != null) guide.Show(mStart, pointer, power, power >= launcher.MinPowerToFire);
    }
}
