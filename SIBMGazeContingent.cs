using UnityEngine;
using Varjo.XR;  // make sure you have “Varjo.XR” in your Scripting Define Symbols

public class SIBMGazeContingent : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The world-space object you want to guide the gaze to")]
    public Transform target;

    [Tooltip("Your left-eye additive quad GameObject")]
    public GameObject brightQuad;

    [Tooltip("Your right-eye darkening quad GameObject")]
    public GameObject darkQuad;
    [Header("Fade Controller")]
    public StimulusFader fader;

    [Header("Gaze Settings")]
    [Tooltip("Degrees off-center to consider as 'looking at'")]
    [Range(1f, 30f)]
    public float gazeThresholdAngle = 10f;

    void OnEnable() => TrialFlow.OnTrialStarted += ResetSIBM;
    void OnDisable() => TrialFlow.OnTrialStarted -= ResetSIBM;

    void ResetSIBM()
    {
        if (TrialFlow.CurrentTechnique != TrialFlow.Technique.SIBM)
            return;
        brightQuad.SetActive(true);
        darkQuad.SetActive(true);
        fader.ResetStimulus(); // resets material strength
        enabled = true;        // re-arm Update()
    }
    void Start()
    {
        // kick off calibration if needed
        if (!VarjoEyeTracking.IsGazeCalibrated())
            VarjoEyeTracking.RequestGazeCalibration();
    }

    void Update()
    {
        // 1) must be calibrated
        if (!VarjoEyeTracking.IsGazeCalibrated())
            return;

        // 2) get the latest combined-gaze sample
        var gazeData = VarjoEyeTracking.GetGaze();
        if (gazeData.status != VarjoEyeTracking.GazeStatus.Valid)
            return;

        // 3) convert the SDK's head-relative ray into world-space
        var head = Camera.main.transform;
        Vector3 gazeOrigin = head.TransformPoint(gazeData.gaze.origin);
        Vector3 gazeDirection = head.TransformDirection(gazeData.gaze.forward);

        // 4) debug: draw the ray and log the angle so you can verify in-scene
        Debug.DrawRay(gazeOrigin, gazeDirection * 5f, Color.cyan);
        float angle = Vector3.Angle(
            gazeDirection,
            (target.position - gazeOrigin).normalized
        );
        

        // 5) once you’re actually looking (angle ≤ threshold) → remove stimulus
        if (angle <= gazeThresholdAngle)
        {
            fader.FadeOutStimulus();
            enabled = false;  // stop running
        }
    }
}
