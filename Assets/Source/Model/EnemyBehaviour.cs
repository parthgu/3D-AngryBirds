using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBehaviour : MonoBehaviour
{
    private Rigidbody enemyRigidbody;

    // Start is called before the first frame update
    void Start()
    {
        // Get the Rigidbody component
        enemyRigidbody = GetComponent<Rigidbody>();

        // Set isKinematic to true initially
        // enemyRigidbody.isKinematic = true;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnCollisionEnter(Collision collision)
    {
        // Check if the collision involves the object you want to detect
        if (collision.gameObject.CompareTag("BirdTag"))
        {
            // Handle the collision with the enemy here
            Debug.Log("Enemy hit by bird!");
        }
    }
}
