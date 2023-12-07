using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ArmControl : MonoBehaviour
{
    public SceneNode mRootNode = null;
    public SliderWithEcho mSlider = null;
    public SliderWithEcho mAngleSlider = null;
    public Button mLaunchButton = null;
    public GameObject Bird;

    private bool isLaunched = false;
    private float nodeRotation;
    private float springBackSpeed = 10f;

    // Start is called before the first frame update
    void Start()
    {
        Debug.Assert(mRootNode != null);
        Debug.Assert(mSlider != null);
        Debug.Assert(mLaunchButton != null);
        Debug.Assert(mAngleSlider != null);
        Debug.Assert(Bird != null);

        mSlider.SetSliderListener(updateNodeRotation);
        mAngleSlider.SetSliderListener(updateBirdAngle);

        // Add a listener to the launch button
        mLaunchButton.onClick.AddListener(OnLaunchButtonClick);

        nodeRotation = mSlider.GetSliderValue();
        updateNodeRotation(nodeRotation);

        Bird.GetComponent<Rigidbody>().useGravity = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (isLaunched)
        {
            nodeRotation -= springBackSpeed * Time.deltaTime;
            updateNodeRotation(nodeRotation);

            if (nodeRotation <= 0)
            {
                isLaunched = false;
                nodeRotation = 0;
                mSlider.SetSliderValue(0);
                mAngleSlider.SetSliderValue(0);
            }
        }
    }

    public void updateNodeRotation(float v)
    {
        updateAllNodeRotation(mRootNode, -v);
        nodeRotation = v;
        updateBirdRotation((v * 1.5f) - 90f);
    }

    private void updateAllNodeRotation(SceneNode node, float v)
    {
        if (node == null)
        {
            return;
        }
        if (node.ChildrenList.Count == 0)
        {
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

    public void updateBirdRotation(float v)
    {
        // set bird transform z rotation to v
        Vector3 r = Bird.transform.localRotation.eulerAngles;
        r.z = v;
        Bird.transform.localRotation = Quaternion.Euler(r);
    }

    void updateBirdAngle(float v)
    {
        // set bird transform y rotation to v
        Vector3 r = Bird.transform.localRotation.eulerAngles;
        // r.y = v;
        // r.x = v;
        r.z = v;
        Bird.transform.localRotation = Quaternion.Euler(r);
    }

    private void OnLaunchButtonClick()
    {
        isLaunched = true;
        springBackSpeed = mSlider.GetSliderValue() * 7.5f;
    }
}
