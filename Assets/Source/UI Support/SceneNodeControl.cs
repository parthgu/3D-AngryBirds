using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SceneNodeControl : MonoBehaviour {
    public TMP_Dropdown TheMenu = null;
    public SceneNode TheRoot = null;
    public XfromControl XformControl = null;
    public Toggle ShowAxis = null;

    const string kChildSpace = ".";
    List<TMP_Dropdown.OptionData> mSelectMenuOptions = null;
    List<Transform> mSelectedTransform = new List<Transform>();

    public delegate void SelectChangeCallbackDelegate(Transform t);      // defined a new data type
    private SelectChangeCallbackDelegate mCallBack = null;           // private instance of the data type

    //
    int PreIndex = 0;

    // Use this for initialization
    void Start () {
        Debug.Assert(TheMenu != null);
        Debug.Assert(TheRoot != null);
        Debug.Assert(XformControl != null);
        Debug.Assert(ShowAxis != null);

        ShowAxis.onValueChanged.AddListener(ToggleAxisFrame);

        mSelectMenuOptions = new List<TMP_Dropdown.OptionData>();
        mSelectMenuOptions.Add(new TMP_Dropdown.OptionData(TheRoot.transform.name));
        mSelectedTransform.Add(TheRoot.transform);
        GetChildrenNames("", TheRoot);
        TheMenu.AddOptions(mSelectMenuOptions);
        TheMenu.onValueChanged.AddListener(SelectionChange);

        XformControl.SetSelectedObject(TheRoot.transform);
        PreIndex = 0;  // set current menu index to the root
        ToggleAxisFrame(ShowAxis.isOn);
    }

    public void SetSelectionChangeCallback(SelectChangeCallbackDelegate s)
    {
        mCallBack = s;
    }

    void GetChildrenNames(string blanks, SceneNode node)
    {
        string space = blanks + kChildSpace;
        List<SceneNode> children = node.ChildrenList;
        for (int i = children.Count-1; i >= 0; i--)
        {
            SceneNode cn = children[i];
            TMP_Dropdown.OptionData d = new TMP_Dropdown.OptionData(space + children[i].transform.name);
            // Debug.Log("Add: " + space + child.name);
            mSelectMenuOptions.Add(d);
            mSelectedTransform.Add(children[i].transform);
            GetChildrenNames(space, children[i]);
        }
    }

    void SelectionChange(int index)
    {
        XformControl.SetSelectedObject(mSelectedTransform[index]);

        // handle axis frame
        ToggleAxisFrame(false);  // make sure pre-selected axis frame is off
        PreIndex = index;  // this is the currently selected
        ToggleAxisFrame(ShowAxis.isOn);

        if (mCallBack != null)
            mCallBack(mSelectedTransform[index]);
    }

    void ToggleAxisFrame(bool toShow) {
        mSelectedTransform[PreIndex].gameObject.GetComponent<SceneNode>().ToggleAxisFrame(toShow);
    }
}
