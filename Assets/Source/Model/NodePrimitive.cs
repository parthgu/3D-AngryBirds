using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NodePrimitive: MonoBehaviour {
    public Color MyColor = new Color(0.1f, 0.1f, 0.2f, 1.0f);
    public Vector3 Pivot;

    // Rotate
    public Vector3 RotateAxis = Vector3.up;
    public float RotateRange = 120f;
    public float AngularSpeed = 20f;  // Degree per second
    public bool Rotate = false;

    private int mRotateDirection = 1;
    private float mCurrentAngle = 0f;
    private Matrix4x4 mMatrix;

	// Use this for initialization
	void Start () {
        // AngularSpeed = 40f;
        // RotateRange = 120f;
    }

    void Update()
    {
        if (!Rotate)
            return;

        if (Mathf.Abs(mCurrentAngle) > RotateRange)
        {
            mRotateDirection *= -1;
        }
        float delta = AngularSpeed * Time.fixedDeltaTime * mRotateDirection;
        mCurrentAngle += delta;
        Quaternion q = Quaternion.AngleAxis(delta, RotateAxis);
        transform.localRotation = q * transform.localRotation;
    }
	
    static readonly int kMatrixId = Shader.PropertyToID("MyTRSMatrix");
    static readonly int kColorId = Shader.PropertyToID("MyColor");
    private Renderer mRenderer;
    private MaterialPropertyBlock mBlock;

    // Hands the composed matrix to NodeShader through a property block, so every
    // primitive keeps sharing one material asset instead of instancing its own.
    public void LoadShaderMatrix(ref Matrix4x4 nodeMatrix)
    {
        Matrix4x4 p = Matrix4x4.TRS(Pivot, Quaternion.identity, Vector3.one);
        Matrix4x4 invP = Matrix4x4.TRS(-Pivot, Quaternion.identity, Vector3.one);
        Matrix4x4 trs = Matrix4x4.TRS(transform.localPosition, transform.localRotation, transform.localScale);
        Matrix4x4 m = nodeMatrix * p * trs * invP;
        mMatrix = m;

        // Checked separately: after a script reload in Play mode Unity restores the
        // renderer reference but not the property block.
        if (mRenderer == null) mRenderer = GetComponent<Renderer>();
        if (mBlock == null) mBlock = new MaterialPropertyBlock();
        // The mesh is drawn where the matrix puts it, not where this Transform is, so
        // tell the renderer where that is or culling and shadows use the wrong place.
        Vector3 centre = m.MultiplyPoint3x4(Vector3.zero);
        float reach = Mathf.Max(m.GetColumn(0).magnitude, m.GetColumn(1).magnitude, m.GetColumn(2).magnitude);
        mRenderer.bounds = new Bounds(centre, Vector3.one * (reach * 2.5f));

        mBlock.SetMatrix(kMatrixId, m);
        mBlock.SetColor(kColorId, MyColor);
        mRenderer.SetPropertyBlock(mBlock);
    }

    public Matrix4x4 getMatrix()
    {
        return mMatrix;
    }
}