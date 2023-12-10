using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class resetButtomSupport : MonoBehaviour
{
    public Button resetButtom;

    // Start is called before the first frame update
    void Start()
    {
        Debug.Assert(resetButtom != null, "resetButtom is null");
        resetButtom.onClick.AddListener(OnResetButtonClick);
    }

    void OnResetButtonClick()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }


}
