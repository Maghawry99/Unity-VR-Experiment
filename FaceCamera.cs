using UnityEngine;

public class FaceCamera : MonoBehaviour
{
    private Camera mainCam;

    void Start()
    {
        mainCam = Camera.main;
    }

    void Update()
    {
        if (mainCam != null)
        {
            // Make the quad face the camera directly
            transform.LookAt(mainCam.transform);
            transform.rotation = Quaternion.LookRotation(mainCam.transform.forward);
        }
    }
}
