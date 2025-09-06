using UnityEngine;
using Varjo.XR;

[RequireComponent(typeof(Renderer))]
public class StereoInverseBrightnessModulation : MonoBehaviour
{
    public float angleThreshold = 15f;

    private Renderer rend;
    private MaterialPropertyBlock block;
    private float originalSIBM;
    private bool initialized = false;

    void Start()
    {
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        rend.GetPropertyBlock(block);

        // Cache the original value from the material (fallback to 1 if missing)
        originalSIBM = rend.sharedMaterial.HasProperty("_SIBM")
            ? rend.sharedMaterial.GetFloat("_SIBM")
            : 1f;

        initialized = true;
    }

    void Update()
    {
        if (!initialized || !VarjoEyeTracking.IsGazeAllowed() || !VarjoEyeTracking.IsGazeAvailable())
            return;

        var gaze = VarjoEyeTracking.GetGaze();
        if (gaze.status != VarjoEyeTracking.GazeStatus.Valid)
            return;

        Vector3 worldOrigin = Camera.main.transform.TransformPoint(gaze.gaze.origin);
        Vector3 worldDirection = Camera.main.transform.TransformDirection(gaze.gaze.forward).normalized;
        Vector3 toTarget = (transform.position - worldOrigin).normalized;
        float angle = Vector3.Angle(worldDirection, toTarget);

        // Update the modulation based on fixation
        rend.GetPropertyBlock(block);

        if (angle <= angleThreshold)
        {
            // Suppress modulation when looked at
            block.SetFloat("_SIBM", 0.5f);
        }
        else
        {
            // Restore original SIBM when not fixated
            block.SetFloat("_SIBM", originalSIBM);
        }

        rend.SetPropertyBlock(block);
    }
}
