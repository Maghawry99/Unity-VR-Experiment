using UnityEngine;
using Varjo.XR;

[RequireComponent(typeof(Renderer))]
public class EqualizeBrightnessOnGaze : MonoBehaviour
{
    [Header("Gaze Settings")]
    public float gazeThresholdAngle = 15f;
    [Header("Shader Properties")]
    public string leftBrightnessProp = "_BrightnessLeft";
    public string rightBrightnessProp = "_BrightnessRight";

    private Material _mat;
    private bool _equalized = false;

    void Awake()
    {
        VarjoEyeTracking.RequestGazeCalibration();
    }

    void OnEnable()
    {
        _equalized = false;
        _mat = GetComponent<Renderer>().material;
    }

    void Update()
    {
        if (_equalized) return;

        var gaze = VarjoEyeTracking.GetGaze();
        if (gaze.status != VarjoEyeTracking.GazeStatus.Valid)
            return;

        Vector3 eyePos = Camera.main.transform.position;
        Vector3 gazeDir = Camera.main.transform.TransformDirection(gaze.gaze.forward);
        Vector3 toObject = (transform.position - eyePos).normalized;
        float angle = Vector3.Angle(gazeDir, toObject);

        if (angle <= gazeThresholdAngle)
        {
            if (_mat.HasProperty(leftBrightnessProp))
                _mat.SetFloat(leftBrightnessProp, 1f);
            if (_mat.HasProperty(rightBrightnessProp))
                _mat.SetFloat(rightBrightnessProp, 1f);

            _equalized = true;
        }
    }
}
