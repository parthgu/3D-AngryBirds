using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class ArmControl : MonoBehaviour
{
    public SceneNode mRootNode = null;
    public SliderWithEcho mPowerSlider = null;
    public SliderWithEcho mYRotationSlider = null;
    public SliderWithEcho mZRotationSlider = null;
    public Button mLaunchButton = null;
    public GameObject Bird;

    private bool isLaunching = false;
    private bool hasLaunched = false;
    public bool isAirborne = false;
    private float nodeRotation;
    private float springBackSpeed = 10f;
    private Vector3 launchDirection;
    private float launchForce;

    private LineRenderer birdPathRenderer;
    public int pathResolution = 30;  // Number of points on the trajectory path

    // Start is called before the first frame update
    void Start()
    {
        birdPathRenderer = Bird.GetComponent<LineRenderer>();

        Debug.Assert(mRootNode != null);
        Debug.Assert(mPowerSlider != null);
        Debug.Assert(mLaunchButton != null);
        Debug.Assert(mYRotationSlider != null);
        Debug.Assert(mZRotationSlider != null);
        Debug.Assert(Bird != null);
        Debug.Assert(birdPathRenderer != null);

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

        ConfigureLineRenderer();        
    }

    // Update is called once per frame
    void Update()
    {
        if (isLaunching)
        {
            nodeRotation -= springBackSpeed * Time.deltaTime;
            updateNodeRotation(nodeRotation);
            
            if(nodeRotation <= 0){
                // Apply force to launch the Bird in the specified direction
                Bird.GetComponent<Rigidbody>().useGravity = true;
                Bird.GetComponent<Rigidbody>().AddForce(launchDirection * launchForce, ForceMode.Impulse);
                isAirborne = true;

                nodeRotation = 0;

                isLaunching = false;
            }
        }
        if(isAirborne){
            updateBirdRotation();
        }
    }

    public void updateNodeRotation(float v)
    {
        updateAllNodeRotation(mRootNode, -v);
        nodeRotation = v;
        launchForce = mPowerSlider.GetSliderValue() / 3f;
        if(!hasLaunched){
            updateBirdPath();
        }
    }

    void updateBirdRotation(){
        Vector3 v = Bird.GetComponent<Rigidbody>().velocity;
        float z = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        updateBirdZRotation(z);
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
        launchDirection = Bird.transform.right;
        if(!hasLaunched){
            updateBirdPath();
        }
    }

    void updateBirdYRotation(float v)
    {
        // set bird transform y rotation to v
        Vector3 r = Bird.transform.localRotation.eulerAngles;
        r.y = v;
        Bird.transform.localRotation = Quaternion.Euler(r);
        launchDirection = Bird.transform.right; 
        if(!hasLaunched){
            updateBirdPath();
        }
    }

    private void OnLaunchButtonClick()
    {
        isLaunching = true;
        hasLaunched = true;
        springBackSpeed = mPowerSlider.GetSliderValue() * 7.5f;
        Bird.transform.GetChild(0).gameObject.SetActive(false);
        launchDirection = Bird.transform.right;
        launchForce = mPowerSlider.GetSliderValue() / 3f;
        birdPathRenderer.positionCount = 0;
    }

    void updateBirdPath()
    {
        // Calculate the trajectory path points
        Vector3[] pathPoints = CalculateTrajectoryPath();

        // Update the Line Renderer positions
        birdPathRenderer.positionCount = pathPoints.Length;
        birdPathRenderer.SetPositions(pathPoints);
    }

    Vector3[] CalculateTrajectoryPath()
    {
        
        // Calculate the trajectory path based on current slider values
        List<Vector3> pathPoints = new List<Vector3>();
        float timeStep = 0.25f; // Time interval for simulation
        float currentTime = 0f;

        Vector3 currentPosition = Bird.transform.position;
        Vector3 currentVelocity = launchDirection * launchForce;

        // Simulate the projectile motion and record positions
        for (int i = 0; i < pathResolution; i++)
        {
            pathPoints.Add(currentPosition);

            // Update position and velocity using projectile motion equations
            currentPosition += currentVelocity * timeStep;
            currentVelocity += Physics.gravity * timeStep;
            currentTime += timeStep;
        }

        return pathPoints.ToArray();   
    }

    void ConfigureLineRenderer()
    {
        if (birdPathRenderer != null)
        {
            // Set the width
            birdPathRenderer.startWidth = 0.3f; // Adjust the width as needed
            birdPathRenderer.endWidth = 0.3f;   // Adjust the width as needed
        }
    }

    public void initBird(){
        Bird.transform.GetChild(0).gameObject.SetActive(true);
        Bird.GetComponent<Rigidbody>().useGravity = false;
        Bird.GetComponent<Rigidbody>().velocity = Vector3.zero;
        Bird.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
        Bird.transform.position = new Vector3(-18.25f, 6.6f, 0f);
        Bird.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        Bird.transform.GetChild(0).localRotation = Quaternion.Euler(0f, 0f, 0f);
        hasLaunched = false;
        isLaunching = false;
        isAirborne = false;
        nodeRotation = 0;
        mPowerSlider.SetSliderValue(0);
        mYRotationSlider.SetSliderValue(0);
        mZRotationSlider.SetSliderValue(0);
        updateNodeRotation(0);
        updateBirdYRotation(0);
        updateBirdZRotation(0);
    }

    
}
