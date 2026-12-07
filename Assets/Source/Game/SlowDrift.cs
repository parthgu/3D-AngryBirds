using UnityEngine;

/// <summary>Carries a cloud slowly across the sky and wraps it round, so the backdrop is never frozen.</summary>
public class SlowDrift : MonoBehaviour
{
    [SerializeField] Vector3 velocity = new Vector3(0f, 0f, 0.8f);
    [SerializeField] float wrapDistance = 220f;
    [SerializeField] float bobHeight = 0.6f;

    Vector3 mStart;
    float mPhase;

    void Start()
    {
        mStart = transform.position;
        mPhase = Random.value * 10f;
    }

    void Update()
    {
        Vector3 p = transform.position + velocity * Time.deltaTime;
        Vector3 offset = p - mStart;
        if (offset.magnitude > wrapDistance) p = mStart - offset.normalized * wrapDistance;
        p.y = mStart.y + Mathf.Sin(Time.time * 0.25f + mPhase) * bobHeight;
        transform.position = p;
    }
}
