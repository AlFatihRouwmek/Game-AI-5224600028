using UnityEngine;

/// <summary>
/// Controls the level background to smoothly follow the camera with optional parallax depth.
/// Can be placed on a background GameObject or attached as a child to the Main Camera.
/// </summary>
public class ParallaxBackground : MonoBehaviour
{
    [Header("Target & Camera")]
    [Tooltip("Camera transform to follow. If null, uses Camera.main.")]
    [SerializeField] private Transform cam;

    [Header("Parallax Settings")]
    [Tooltip("Parallax multiplier (0 = static in world, 1 = moves 1:1 with camera, 0.8 = slow distant parallax).")]
    [Range(0f, 1f)]
    [SerializeField] private float parallaxEffectX = 0.85f;
    [Range(0f, 1f)]
    [SerializeField] private float parallaxEffectY = 0.3f;

    [Tooltip("Constant offset relative to camera or world.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, 10f);

    private Vector3 startCamPos;
    private Vector3 startPos;

    private void Awake()
    {
        if (cam == null && Camera.main != null)
        {
            cam = Camera.main.transform;
        }
    }

    private void Start()
    {
        if (cam == null && Camera.main != null)
        {
            cam = Camera.main.transform;
        }

        if (cam != null)
        {
            startCamPos = cam.position;
        }
        startPos = transform.position;
    }

    private void LateUpdate()
    {
        if (cam == null)
        {
            if (Camera.main != null)
            {
                cam = Camera.main.transform;
                startCamPos = cam.position;
            }
            else return;
        }

        Vector3 camDelta = cam.position - startCamPos;
        float newX = startPos.x + (camDelta.x * parallaxEffectX);
        float newY = startPos.y + (camDelta.y * parallaxEffectY);

        transform.position = new Vector3(newX + offset.x, newY + offset.y, offset.z);
    }
}
