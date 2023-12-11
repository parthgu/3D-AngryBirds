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
        updateEnemyCount();
    }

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
