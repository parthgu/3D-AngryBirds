using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ArmControl : MonoBehaviour
{
    public SceneNode mRootNode = null;
    public SliderWithEcho mSlider = null;
    public Button mLaunchButton = null;

    private bool isLaunched = false;
    private float nodeRotation;
    private float springBackSpeed = 10f;

    // Start is called before the first frame update
    void Start()
    {
        Debug.Assert(mRootNode != null);
        Debug.Assert(mSlider != null);
        Debug.Assert(mLaunchButton != null);

        mSlider.SetSliderListener(updateNodeRotation);

        // Add a listener to the launch button
        mLaunchButton.onClick.AddListener(OnLaunchButtonClick);

        nodeRotation = mSlider.GetSliderValue();
        updateNodeRotation(nodeRotation);
    }

    // Update is called once per frame
    void Update()
    {
        if (isLaunched)
        {
            nodeRotation -= springBackSpeed * Time.deltaTime;
            updateNodeRotation(nodeRotation);
            
            if(nodeRotation <= 0){
                isLaunched = false;
                nodeRotation = 0;
                updateNodeRotation(0);
                mSlider.SetSliderValue(0);
            }
        }
    }

    public void updateNodeRotation(float v)
    {
        updateAllNodeRotation(mRootNode, -v);
        nodeRotation = v;
    }

    private void updateAllNodeRotation(SceneNode node, float v)
    {
        if (node == null)
        {
            return;
        }
        if(node.ChildrenList.Count == 0){
            return;
        }

        // set node transform z rotation to v
        Vector3 r = node.transform.localRotation.eulerAngles;
        r.x = v / 2.5f;
        node.transform.localRotation = Quaternion.Euler(r);

        foreach (SceneNode child in node.ChildrenList)
        {
            updateAllNodeRotation(child, v);
        }
    }

    private void OnLaunchButtonClick()
    {
        isLaunched = true;
        springBackSpeed = mSlider.GetSliderValue() * 7.5f;
    }
}
