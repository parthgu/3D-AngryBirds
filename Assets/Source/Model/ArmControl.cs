using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ArmControl : MonoBehaviour
{
    public SceneNode mRootNode = null;
    public SliderWithEcho mPowerSlider = null;
    public SliderWithEcho mYRotationSlider = null;
    public SliderWithEcho mZRotationSlider = null;
    public Button mLaunchButton = null;
    public GameObject Bird;

    private bool isLaunched = false;
    private float nodeRotation;
    private float springBackSpeed = 10f;
    private Vector3 launchDirection;
    private float launchForce;

    // public LineRenderer birdPathRenderer;
    public int pathResolution = 30;  // Number of points on the trajectory path

    // Start is called before the first frame update
    void Start()
    {
        Debug.Assert(mRootNode != null);
        Debug.Assert(mPowerSlider != null);
        Debug.Assert(mLaunchButton != null);
        Debug.Assert(mYRotationSlider != null);
        Debug.Assert(mZRotationSlider != null);
        Debug.Assert(Bird != null);
        // Debug.Assert(birdPathRenderer != null);

        mPowerSlider.SetSliderListener(updateNodeRotation);
        mYRotationSlider.SetSliderListener(updateBirdYRotation);
        mZRotationSlider.SetSliderListener(updateBirdZRotation);

        // Add a listener to the launch button
        mLaunchButton.onClick.AddListener(OnLaunchButtonClick);

        nodeRotation = mPowerSlider.GetSliderValue();
        updateNodeRotation(nodeRotation);

        Bird.GetComponent<Rigidbody>().useGravity = false;
        launchDirection = Bird.transform.right;
        launchForce = 0f;
    }

    // Update is called once per frame
    void Update()
    {
        if (isLaunched)
        {
            nodeRotation -= springBackSpeed * Time.deltaTime;
            updateNodeRotation(nodeRotation);
            
            if(nodeRotation <= 0){
                // Apply force to launch the Bird in the specified direction
                Bird.GetComponent<Rigidbody>().useGravity = true;
                Bird.GetComponent<Rigidbody>().AddForce(launchDirection * launchForce, ForceMode.Impulse);

                nodeRotation = 0;
                mPowerSlider.SetSliderValue(0);
                mYRotationSlider.SetSliderValue(0);
                mZRotationSlider.SetSliderValue(0);

                isLaunched = false;
            }
        }
        else{
            updateBirdPath();
        }

    }

    public void updateNodeRotation(float v)
    {
        updateAllNodeRotation(mRootNode, -v);
        nodeRotation = v;
        if(!isLaunched)
            updateBirdPath();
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

    public void updateBirdZRotation(float v)
    {
        // set bird transform z rotation to v
        Vector3 r = Bird.transform.localRotation.eulerAngles;
        r.z = v;
        Bird.transform.localRotation = Quaternion.Euler(r);
        if(!isLaunched)
            updateBirdPath();
    }

    void updateBirdYRotation(float v)
    {
        // set bird transform y rotation to v
        Vector3 r = Bird.transform.localRotation.eulerAngles;
        r.y = v;
        Bird.transform.localRotation = Quaternion.Euler(r);
        if(!isLaunched)
            updateBirdPath();
    }

    private void OnLaunchButtonClick()
    {
        isLaunched = true;
        springBackSpeed = mPowerSlider.GetSliderValue() * 7.5f;
        Bird.transform.GetChild(0).gameObject.SetActive(false);
        launchDirection = Bird.transform.right;
        launchForce = mPowerSlider.GetSliderValue() / 3f;
    }

    void updateBirdPath()
    {
        // // Calculate the trajectory path points
        // Vector3[] pathPoints = CalculateTrajectoryPath();

        // // Update the Line Renderer positions
        // birdPathRenderer.positionCount = pathPoints.Length;
        // birdPathRenderer.SetPositions(pathPoints);
    }

    // Vector3[] CalculateTrajectoryPath()
    // {
    //     // Calculate the trajectory path based on current slider values
    //     Vector3[] pathPoints = new Vector3[pathResolution + 1];
    //     float timeInterval = springBackSpeed / pathResolution;

    //     for (int i = 0; i <= pathResolution; i++)
    //     {
    //         float t = i * timeInterval;
    //         float y = launchForce * t - 0.5f * Physics.gravity.y * t * t;
    //         float x = launchDirection.x * t;
    //         float z = launchDirection.z * t;

    //         pathPoints[i] = new Vector3(x, y, z) + Bird.transform.position;
    //     }

    //     return pathPoints;
    // }
}
