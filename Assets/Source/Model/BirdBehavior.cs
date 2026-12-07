using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BirdBehavior : MonoBehaviour
{
    public ArmControl armControl;
    public ParticleSystem ps;

    void Start()
    {
        ps = gameObject.GetComponentInChildren<ParticleSystem>();
        Debug.Assert(armControl != null);
    }

    void OnCollisionEnter(Collision collision)
    {
        armControl.isAirborne = false;
        ps.Stop();
    }

    public void initBird(){
        ps.Play();
        gameObject.GetComponent<Rigidbody>().useGravity = false;
        gameObject.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        gameObject.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
        gameObject.transform.position = new Vector3(-18.25f, 6.6f, 0f);
        gameObject.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
    }
}
