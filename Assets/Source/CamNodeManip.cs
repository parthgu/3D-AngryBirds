using System.IO.Compression;
// using UnityEditor.UIElements;
using UnityEngine;

// Assume child-0 is a Camera
public class CamNodeManip : MonoBehaviour
{
    public Transform LookAt = null; 
    private float mMouseX = 0f;
    private float mMouseY = 0f;
    private const float kPixelToDegree = 0.2f;
    
    private const float kPixelToDistant = 0.05f;

    float mXRot = 25f, mYRot = 0f;

    float mViewDistance = 45f;

    void Start()
    {
        Debug.Assert(LookAt != null);
        SetLookAtPosition();

        SetViewDistance(mViewDistance);
        TumbleCamera();
    }

    // Update is called once per frame
    void Update()
    {
        SetLookAtPosition();

         if (Input.GetKey(KeyCode.LeftAlt) &&
            (Input.GetMouseButtonDown(0) || (Input.GetMouseButtonDown(1))))
        {
            mMouseX = Input.mousePosition.x;
            mMouseY = Input.mousePosition.y;
            // Debug.Log("MouseButtonDown 0: (" + mMouseX + " " + mMouseY);
        }
        else if (Input.GetKey(KeyCode.LeftAlt) && 
                (Input.GetMouseButton(0) || (Input.GetMouseButton(1))))
        {
            float dx = mMouseX - Input.mousePosition.x;
            float dy = mMouseY - Input.mousePosition.y;

            // annoying bug: 
            //     If MouseClick move AND THEN ALT-key
            //     Encounter jump because mMouseX and mMouseY not initialized

            mMouseX = Input.mousePosition.x;
            mMouseY = Input.mousePosition.y;

            if (Input.GetMouseButton(0)) // Camera Rotation
            { 
                mYRot += -dx * kPixelToDegree;
                mXRot += dy * kPixelToDegree;
                TumbleCamera();
            } else if (Input.GetMouseButton(1)) // Camera tracking
            {
                Vector3 delta = dx * kPixelToDistant * transform.right + dy * kPixelToDistant * transform.up;
                PanCamera(delta);
            } 
        }

        if (Input.GetKey(KeyCode.LeftAlt))  // dolly or zooming
        {
            Vector2 d = Input.mouseScrollDelta;
            // move camera position
            // assume Camera is located along the z-axis
            UpdateViewDistance(-d.y);
        }
    }

    private void SetLookAtPosition() {
        transform.localPosition = LookAt.localPosition;
    }
    private void TumbleCamera() {
        transform.localRotation = Quaternion.AngleAxis(mYRot, Vector3.up) * Quaternion.AngleAxis(mXRot, Vector3.right);
    }

    private void PanCamera(Vector3 delta) {
        transform.localPosition += delta;
        // must Pan the lookat position as well
        LookAt.localPosition += delta;
    }

    private void UpdateViewDistance(float d) {
        Vector3 at = transform.GetChild(0).localPosition;
        at.z += d;
        transform.GetChild(0).localPosition = at;
    }

    private void SetViewDistance(float d) {
        Vector3 at = new Vector3(0, 0, -d);
        transform.GetChild(0).localPosition = at;
    }
}
