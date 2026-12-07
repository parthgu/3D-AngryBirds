using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class HammerHeadControl : MonoBehaviour
{
    public NodePrimitive hammerLocation = null;
    // Start is called before the first frame update
    void Start()
    {
        Debug.Assert(hammerLocation != null);
        updateLocation();
    }

    // Update is called once per frame
    // LateUpdate, so the head follows the pose the launcher and TheWorld set this frame.
    void LateUpdate()
    {
        updateLocation();
    }

    private void updateLocation(){
        Matrix4x4 m = hammerLocation.getMatrix();
        this.transform.localPosition = new Vector3(m[0, 3], m[1, 3], m[2, 3]);
        this.transform.localRotation = hammerLocation.gameObject.transform.rotation;
    }
}
