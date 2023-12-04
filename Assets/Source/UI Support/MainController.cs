using System; // for assert
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // for GUI elements: Button, Toggle

public partial class MainController : MonoBehaviour
{

    // reference to all UI elements in the Canvas
    public TheWorld mModel = null;
    public SceneNodeControl SNControl = null;
    public PositionControl LookAtControl = null;
    public Transform LookAt = null;


    // Use this for initialization
    void Start()
    {
        Debug.Assert(mModel != null);
        Debug.Assert(SNControl != null);
        Debug.Assert(LookAtControl != null);
        Debug.Assert(LookAt != null);


        LookAt.localPosition = new Vector3(0f, 0f, 0f);
        LookAtControl.SetControlPosition(LookAt);

        SNControl.SetSelectionChangeCallback(NewSelectedSceneNode);
    }

    void NewSelectedSceneNode(Transform t)
    {
        /*
        Commented out for the error message popping up when commented out the 
        NodeCam in TheWorld.cs.
        By Ka Hin.
        */
        // mModel.SetSelectedSceneNode(t.gameObject.GetComponent<SceneNode>());
        Debug.Log("This function is not implemented yet.\nPlease see comment in MainController.cs");
    }
}
