using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// [ExecuteInEditMode]
public partial class TheWorld : MonoBehaviour
{
    /*
    Commented out the NodeCam stuff because I don't see we are using it for now.
    By Ka Hin.
    */
    public SceneNode RootNode;
    // public CameraAtNode NodeCam;

    // Use this for initialization
    void Start()
    {
        // Debug.Assert(RootNode != null); // TODO: this one shouldn't be commented out
        // Debug.Assert(NodeCam != null);

        // NodeCam.SetCameraToNode(RootNode);
    }

    void Update()
    {
        Matrix4x4 m = Matrix4x4.identity;
        // RootNode.CompositeXform(ref m); // TODO: this one shouldn't be commented out
    }

    public SceneNode GetRootNode() { return RootNode; }

    // public void SetSelectedSceneNode(SceneNode n)
    // {
    //     NodeCam.SetCameraToNode(n);
    // }

}
