using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // for TextMeshProUGUI

public class EnemyCountSupport : MonoBehaviour
{
    public TextMeshProUGUI enemyCountText = null; // the label for display count
    private int enemyCount = 0; // the count of enemies
    // Start is called before the first frame update
    void Start()
    {
        Debug.Assert(enemyCountText != null);
        updateEnemyCount();
    }

    // Update is called once per frame
    void Update()
    {

    }

    // increment the enemy count
    public void incrementEnemyCount()
    {
        enemyCount++; // increase the count of enemy
        enemyCountText.text = "Enemies: " + enemyCount.ToString();
    }

    // decrement the enemy count
    public void decrementEnemyCount()
    {
        enemyCount--; // decrease the count of enemy
        if (enemyCount > 0)
            enemyCountText.text = "Enemies: " + enemyCount.ToString();
        else
            enemyCountText.text = "You Win!";
    }

    /*
    Call this function to update the enemy count at Start()
    In order to save some computation, we call decrementEnemyCount() and incrementEnemyCount() to update the enemy count
    but you can certainly use this function to update the enemy count in the Update function.
    */
    public void updateEnemyCount()
    {
        enemyCount = 0;
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy"); // find all the enemies by tag
        foreach (GameObject enemy in enemies)
        {
            enemyCount++;
        }
        if (enemyCount > 0)
            enemyCountText.text = "Enemies: " + enemyCount.ToString();
        else
            enemyCountText.text = "You Win!";
    }
}
