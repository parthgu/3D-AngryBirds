using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBehaviour : MonoBehaviour
{
    private Rigidbody enemyRigidbody;
    public float destructionSpeedThreshold = 5f;


    // Start is called before the first frame update
    void Start()
    {
        // Get the Rigidbody component
        enemyRigidbody = GetComponent<Rigidbody>();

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
            GameObject.Find("Enemy Count").GetComponent<EnemyCountSupport>().decrementEnemyCount(); // decrement the enemy count Label
            // Handle the collision with the enemy here
            Destroy(gameObject);
        }
        else
        {
            float relativeSpeed = collision.relativeVelocity.magnitude;

            // Check if the relative speed is greater than the threshold
            if (relativeSpeed > destructionSpeedThreshold)
            {
                // Handle the collision with the ground here (destroy the enemy)
                Debug.Log(relativeSpeed);
                GameObject.Find("Enemy Count").GetComponent<EnemyCountSupport>().decrementEnemyCount(); // decrement the enemy count Label
                Destroy(gameObject);
            }
        }
    }
}
