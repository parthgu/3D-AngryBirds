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
    }

    void Update()
    {
        if (AtNode != null)
        {
            gameObject.SetActive(true);
            transform.localPosition = AtNode.NodeLocation + kCamPosition * AtNode.NodeForward;
            transform.localRotation = Quaternion.LookRotation(AtNode.NodeForward, AtNode.NodeUp);
        } else
        {
            gameObject.SetActive(false);
        }
    }

    public void SetCameraToNode(SceneNode n) { AtNode = n; }
}