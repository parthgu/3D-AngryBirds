using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public partial class TheWorld : MonoBehaviour
{

    // public SceneNode RootNode;
    // public CameraAtNode NodeCam;
    // public SceneNode TipNode;

    // Use this for initialization
    void Start()
    {
        // Debug.Assert(RootNode != null);
        // Debug.Assert(NodeCam != null);

        // NodeCam.SetCameraToNode(TipNode);
    }

    void Update()
    {
        Matrix4x4 m = Matrix4x4.identity;
        // RootNode.CompositeXform(ref m);
    }

    // public SceneNode GetRootNode() { return RootNode; }

    public void SetSelectedSceneNode(SceneNode n)
    {
        // NodeCam.SetCameraToNode(n);
    }

}
