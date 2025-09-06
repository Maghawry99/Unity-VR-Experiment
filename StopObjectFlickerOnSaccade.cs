using UnityEngine;
using Varjo.XR;

[RequireComponent(typeof(Renderer))]
public class StopObjectFlickerOnSaccade : MonoBehaviour
{
    [Header("Eye-Saccade Settings")]
    [Tooltip("°/s threshold for eye saccade onset")]
    public float eyeVelocityThreshold = 100f;
    [Tooltip("Max θ (°) between eye saccade vector and object vector")]
    public float eyeAngleThreshold = 10f;

    [Header("Head-Aim Settings")]
    [Tooltip("Max θ (°) between head forward and object vector")]
    public float headAngleThreshold = 15f;

    [Header("Modulation")]
    [Range(0, 1)] public float initialIntensity = 0.095f;
    [Tooltip("Name of the Intensity property in your flicker shader")]
    public string intensityProperty = "_Intensity";

    private Material _mat;
    private Vector3 _prevFixation;  // F_prev
    private float _prevTime;
    private bool _modulating;

    void Awake()
    {
        VarjoEyeTracking.RequestGazeCalibration();
    }

    void OnEnable()
    {
        // Grab the *fresh* flicker material instance:
        _mat = GetComponent<Renderer>().material;

        // Begin modulation:
        _modulating = true;
        if (_mat.HasProperty(intensityProperty))
            _mat.SetFloat(intensityProperty, initialIntensity);

        // Seed previous fixation F_prev
        var g = VarjoEyeTracking.GetGaze();
        Vector3 eyePos = Camera.main.transform.position;
        Vector3 gazeDir = Camera.main.transform.TransformDirection(g.gaze.forward);
        float dist = (g.status == VarjoEyeTracking.GazeStatus.Valid)
                         ? g.focusDistance
                         : 1f;
        _prevFixation = eyePos + gazeDir * dist;
        _prevTime = Time.time;
    }

    void Update()
    {
        if (!_modulating)
            return;

        float now = Time.time;
        float dt = now - _prevTime;
        if (dt <= 0f)
            return;

        Vector3 eyePos = Camera.main.transform.position;

        // ——— 1) Eye-saccade stop ———
        var g = VarjoEyeTracking.GetGaze();
        if (g.status == VarjoEyeTracking.GazeStatus.Valid)
        {
            Vector3 gazeDir = Camera.main.transform.TransformDirection(g.gaze.forward);
            Vector3 currFix = eyePos + gazeDir * g.focusDistance;

            Vector3 v = currFix - _prevFixation;
            Vector3 w = transform.position - _prevFixation;

            float denom = v.magnitude * w.magnitude;
            float thetaE = (denom > 0f)
                ? Mathf.Acos(Mathf.Clamp(Vector3.Dot(v, w) / denom, -1f, 1f))
                  * Mathf.Rad2Deg
                : 180f;

            float deltaAng = Vector3.Angle(_prevFixation, currFix);
            float velE = deltaAng / dt;

            if (velE >= eyeVelocityThreshold && thetaE <= eyeAngleThreshold)
            {
                StopFlicker("eye saccade");
                return;
            }

            _prevFixation = currFix;
        }

        // ——— 2) Head-aim stop ———
        Vector3 headFwd = Camera.main.transform.forward;
        Vector3 toObj = (transform.position - eyePos).normalized;
        float thetaH = Vector3.Angle(headFwd, toObj);

        if (thetaH <= headAngleThreshold)
        {
            StopFlicker("head aimed");
            return;
        }

        _prevTime = now;
    }

    void StopFlicker(string reason)
    {
        _modulating = false;

        // zero out the flicker amplitude
        if (_mat.HasProperty(intensityProperty))
            _mat.SetFloat(intensityProperty, 0f);

        Debug.Log($"[StopObjectFlickerOnSaccade] Stopped on {reason}");
    }
}
