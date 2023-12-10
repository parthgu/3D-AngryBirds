using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RetryButtonSupport : MonoBehaviour
{
    public Button retryButtom;
    public ArmControl armControl;

    // Start is called before the first frame update
    void Start()
    {
        Debug.Assert(retryButtom != null, "retryButtom is null");
        Debug.Assert(armControl != null, "armControl is null");

        retryButtom.onClick.AddListener(OnRetryButtonClick);
    }

    void OnRetryButtonClick()
    {
        armControl.initBird();
    }
}
