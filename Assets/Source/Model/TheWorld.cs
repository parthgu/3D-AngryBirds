using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// [ExecuteInEditMode]
public partial class TheWorld : MonoBehaviour
{
    public SceneNode RootNode;
    public SceneNode TipNode;

    // Use this for initialization
    void Start()
    {
        Debug.Assert(RootNode != null);
    }

    void Update()
    {
        Matrix4x4 m = Matrix4x4.identity;
        RootNode.CompositeXform(ref m);
    }

    public SceneNode GetRootNode() { return RootNode; }

}
