using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraAtNode : MonoBehaviour {

    // Assume to be attached to a GameObject with a Camera component
    SceneNode AtNode = null;
    LineSegment LineOfSight;
    const float kSightLength = 10f;
    const float kCamPosition = 0.8f;

	// Use this for initialization
	void Start () {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.GetComponent<Renderer>().material.color = Color.green;
        LineOfSight = g.AddComponent<LineSegment>();
        LineOfSight.SetWidth(0.05f);
    }

    void Update()
    {
        if (AtNode != null)
        {
            gameObject.SetActive(true);
            transform.localPosition = AtNode.NodeLocation + kCamPosition * AtNode.NodeForward;
            transform.localRotation = Quaternion.LookRotation(AtNode.NodeForward, AtNode.NodeUp);

            Vector3 p2 = transform.localPosition + kSightLength * AtNode.NodeForward;
            LineOfSight.SetEndPoints(AtNode.NodeLocation, p2);
        } else
        {
            gameObject.SetActive(false);
        }
    }

    public void SetCameraToNode(SceneNode n) { AtNode = n; }
}