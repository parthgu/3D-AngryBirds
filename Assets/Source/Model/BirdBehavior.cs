using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BirdBehavior : MonoBehaviour
{
    public ArmControl armControl;

    void Start()
    {
        Debug.Assert(armControl != null);
    }

    void OnCollisionEnter(Collision collision)
    {
        armControl.isAirborne = false;
        Debug.Log("Collision detected");
    }
}
