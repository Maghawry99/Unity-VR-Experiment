using UnityEngine;
using Varjo.XR;

[RequireComponent(typeof(Transform))]
public class StopOnSaccadeToward : MonoBehaviour
{
    [Header("Eye‐Saccade Settings")]
    [Tooltip("°/s threshold for eye saccade onset")]
    public float eyeVelocityThreshold = 100f;
    [Tooltip("Max θ (°) between eye saccade vector and region vector")]
    public float eyeAngleThreshold = 10f;

    [Header("Head‐Aim Settings")]
    [Tooltip("Max θ (°) between head forward and region vector")]
    public float headAngleThreshold = 15f;

    [Header("Modulation")]
    [Range(0, 1)] public float initialIntensity = 0.095f;
    [Tooltip("Renderer of the flashing cue quad")]
    public Renderer cueRenderer;

    private Material _cueMat;
    private Vector3 _prevFixation;  // last eye fixation point F_prev
    private float _prevTime;
    private bool _modulating;

    void Awake()
    {
        if (cueRenderer == null)
            Debug.LogError("Assign cueRenderer in inspector!");
        _cueMat = cueRenderer.material;
        VarjoEyeTracking.RequestGazeCalibration();
    }

    void OnEnable() => TrialFlow.OnTrialStarted += OnTrialStarted;
    void OnDisable() => TrialFlow.OnTrialStarted -= OnTrialStarted;

    void OnTrialStarted()
    {
        if (TrialFlow.CurrentTechnique != TrialFlow.Technique.Bailey)
            return;
        // Reset modulation
        _modulating = true;
        cueRenderer.enabled = true;
        _cueMat.SetFloat("_Intensity", initialIntensity);

        // Seed eye fixation F_prev
        var g = VarjoEyeTracking.GetGaze();
        Vector3 eyePos = Camera.main.transform.position;
        Vector3 gazeWS = Camera.main.transform.TransformDirection(g.gaze.forward);
        float dist = (g.status == VarjoEyeTracking.GazeStatus.Valid)
                        ? g.focusDistance
                        : 1f;
        _prevFixation = eyePos + gazeWS * dist;

        _prevTime = Time.time;
    }

    void Update()
    {
        if (!_modulating) return;

        float now = Time.time;
        float dt = now - _prevTime;
        if (dt <= 0f) return;

        Vector3 eyePos = Camera.main.transform.position;

        // ——— 1) Eye-based saccade stop ———
        var g = VarjoEyeTracking.GetGaze();
        if (g.status == VarjoEyeTracking.GazeStatus.Valid)
        {
            // current fixation
            Vector3 gazeWS = Camera.main.transform.TransformDirection(g.gaze.forward);
            Vector3 currFix = eyePos + gazeWS * g.focusDistance;

            // v = F_curr – F_prev, w = A – F_prev
            Vector3 v = currFix - _prevFixation;
            Vector3 w = cueRenderer.transform.position - _prevFixation;

            // θ = arccos((v·w)/(|v||w|))
            float denom = v.magnitude * w.magnitude;
            float thetaE = denom > 0f
                ? Mathf.Acos(Mathf.Clamp(Vector3.Dot(v, w) / denom, -1f, 1f)) * Mathf.Rad2Deg
                : 180f;

            // velocity = Δangle(F)/Δt
            float deltaAng = Vector3.Angle(_prevFixation, currFix);
            float velE = deltaAng / dt;

            if (velE >= eyeVelocityThreshold && thetaE <= eyeAngleThreshold)
            {
                StopModulation("eye saccade");
                return;
            }

            _prevFixation = currFix;
        }

        // ——— 2) Head-aim stop by angular distance ———
        Vector3 headFwd = Camera.main.transform.forward;
        Vector3 wHead = (cueRenderer.transform.position - eyePos).normalized;
        float thetaH = Vector3.Angle(headFwd, wHead);

        if (thetaH <= headAngleThreshold)
        {
            StopModulation("head aimed");
            return;
        }

        _prevTime = now;
    }

    void StopModulation(string reason)
    {
        _modulating = false;
        _cueMat.SetFloat("_Intensity", 0f);
        cueRenderer.enabled = false;
        Debug.Log($"Stopped on {reason} toward cue");
    }
}
