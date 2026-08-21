using UnityEngine;

public class Parallax : MonoBehaviour
{
    public Transform cameraTransform;
    [Range(0f, 1f)]
    public float parallaxFactor = 0.2f;

    private Vector3 startPosition;
    private Vector3 startCameraPosition;

    void Start()
    {
        startPosition = transform.position;
        startCameraPosition = cameraTransform.position;
    }

    void LateUpdate()
    {
        Vector3 cameraDelta = cameraTransform.position - startCameraPosition;

        transform.position = startPosition + new Vector3(
            cameraDelta.x * parallaxFactor,
            cameraDelta.y * parallaxFactor,
            0
        );
    }
}
