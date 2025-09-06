using UnityEngine;

[ExecuteAlways]
public class VisualAngleScaler2 : MonoBehaviour
{
    [Tooltip("Angular diameter in degrees (1.0 or 1.5)")]
    public float angleDeg = 1.0f;

    Camera cam;

    void OnEnable()
    {
        cam = Camera.main;
        UpdateScale();
    }

    void Update()
    {
        // In the editor or at runtime, keep scaling
        UpdateScale();
    }

    void UpdateScale()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // distance from camera to this quad
        float d = Vector3.Distance(cam.transform.position, transform.position);

        // convert angle -> world length:   S = 2 D tan(θ/2)
        float rad = angleDeg * Mathf.Deg2Rad * 0.5f;
        float size = 2f * d * Mathf.Tan(rad);

        // apply uniform X/Y size (unit-quad mesh is 1×1)
        transform.localScale = new Vector3(size, size, 1f);
    }
}
