using UnityEngine;

[DefaultExecutionOrder(10000)]
public sealed class ParallaxLayer : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)]
    private float parallaxFactor = 0.1f;

    private Transform cameraTransform;
    private Vector3 previousCameraPosition;

    private void Awake()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("ParallaxLayer requires an active camera tagged MainCamera.", this);
            enabled = false;
            return;
        }

        cameraTransform = mainCamera.transform;
        previousCameraPosition = cameraTransform.position;
    }

    private void LateUpdate()
    {
        if (cameraTransform == null)
            return;

        Vector3 cameraPosition = cameraTransform.position;
        Vector3 cameraDelta = cameraPosition - previousCameraPosition;
        transform.position += new Vector3(cameraDelta.x, cameraDelta.y, 0f) * parallaxFactor;
        previousCameraPosition = cameraPosition;
    }
}