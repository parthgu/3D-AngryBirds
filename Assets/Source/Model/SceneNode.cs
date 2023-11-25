using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SceneNode : MonoBehaviour {

    protected Matrix4x4 mCombinedParentXform;
    
    public Transform AxisFrame;
    public Vector3 NodeOrigin = Vector3.zero;
    public List<NodePrimitive> PrimitiveList;
    public List<SceneNode> ChildrenList;

    // Frame of the scene node
    public Vector3 NodeLocation = Vector3.zero;
    public Vector3 NodeForward = Vector3.forward;
    public Vector3 NodeUp = Vector3.up;

    const float kAxisFrameSize = 2f;

    void Awake()
    {
        ToggleAxisFrame(false);
    }

	// Use this for initialization
	protected void Start () {
        Debug.Assert(AxisFrame != null);
        InitializeSceneNode();
        // Debug.Log("PrimitiveList:" + PrimitiveList.Count);
	}
	
	// Update is called once per frame
	void Update () {
	}

    public void ToggleAxisFrame(bool toShow) {
         AxisFrame.gameObject.SetActive(toShow);
    }

    private void InitializeSceneNode()
    {
        mCombinedParentXform = Matrix4x4.identity;
    }

    // tipPos: is the origin of this scene node
    // topDir: is the y-direction of this node
    public void CompositeXform(ref Matrix4x4 parentXform)
    {
        Matrix4x4 orgT = Matrix4x4.Translate(NodeOrigin);
        Matrix4x4 trs = Matrix4x4.TRS(transform.localPosition, transform.localRotation, transform.localScale);
        
        mCombinedParentXform = parentXform * orgT * trs;
        
        // let's decompose the combined matrix into R, and S
        Vector3 c0 = mCombinedParentXform.GetColumn(0);
        Vector3 c1 = mCombinedParentXform.GetColumn(1);
        Vector3 c2 = mCombinedParentXform.GetColumn(2);
        Vector3 s = new Vector3(c0.magnitude, c1.magnitude, c2.magnitude);
        Quaternion q = Quaternion.LookRotation(c2, c1); // creates a rotation matrix with c2-Forward, c1-up

        NodeLocation = mCombinedParentXform.GetColumn(3);
        NodeForward = c2;
        NodeUp = c1;

        AxisFrame.transform.localPosition = NodeLocation;  // our location is Pivot 
        AxisFrame.transform.localScale = s * kAxisFrameSize;
        AxisFrame.transform.localRotation = q; 

        // propagate to all children
        foreach (SceneNode child in ChildrenList)
            child.CompositeXform(ref mCombinedParentXform);
        
        // disenminate to primitives
        foreach (NodePrimitive p in PrimitiveList)
            p.LoadShaderMatrix(ref mCombinedParentXform);
    }
}