using UnityEngine;
using UnityEngine.EventSystems; // Required for checking UI interaction

public class OrbitCameraWithResistance : MonoBehaviour
{
    [Header("Target & Distance")]
    public Transform targetTransform; // Assign the GameObject you want to orbit around (e.g., your Quarto board)
    public float initialOrbitDistance = 10f; // Initial distance from the target

    [Header("Rotation Settings")]
    public float horizontalOrbitSpeed = 0.5f; // Sensitivity for horizontal mouse drag (yaw)

    [Header("Vertical Movement Settings")]
    public float verticalPanSpeed = 0.1f; // Sensitivity for vertical mouse drag (direct Y movement)
    public float minCameraHeight = 1.0f;  // Minimum Y position for the camera (world Y)
    public float maxCameraHeight = 20.0f; // Maximum Y position for the camera (world Y)
    [Range(0.1f, 5.0f)]
    public float verticalResistanceFactor = 2.0f; // Higher values mean stronger resistance near limits

    // private Vector3 _lastMousePosition;
    // private bool _isDragging = false;

    // Current angles for tracking orbit
    private float _currentYaw;              // Horizontal angle (around Y-axis of target)
    private float _currentHeightOffset;     // Camera's Y offset from targetTransform.position.y

    void Start()
    {
        if (targetTransform == null)
        {
            Debug.LogError("OrbitCameraWithResistance: targetTransform is not assigned! Please assign the object to orbit around.");
            enabled = false; // Disable script if no target
            return;
        }

        // Initialize yaw based on current camera position relative to target on the XZ plane
        Vector3 flatDirectionToCamera = new Vector3(transform.position.x - targetTransform.position.x, 0, transform.position.z - targetTransform.position.z);
        _currentYaw = Mathf.Atan2(flatDirectionToCamera.x, flatDirectionToCamera.z) * Mathf.Rad2Deg;

        // Initialize height offset based on current camera Y relative to target Y
        _currentHeightOffset = transform.position.y - targetTransform.position.y;

        // Clamp the initial height offset to ensure it's within bounds
        _currentHeightOffset = Mathf.Clamp(
            _currentHeightOffset,
            minCameraHeight - targetTransform.position.y,
            maxCameraHeight - targetTransform.position.y
        );

        // Position the camera correctly at start
        UpdateCameraPosition();
    }

    void Update()
    {
       // Horizontal Orbit (Left/Right Arrow)
        float horizontalInput = 0f;
        if (Input.GetKey(KeyCode.RightArrow))
            horizontalInput -= 1f;
        if (Input.GetKey(KeyCode.LeftArrow))
            horizontalInput += 1f;
        _currentYaw += horizontalInput * horizontalOrbitSpeed;

        // Vertical Pan (Up/Down Arrow)
        float verticalInput = 0f;
        if (Input.GetKey(KeyCode.UpArrow))
            verticalInput += 1f;
        if (Input.GetKey(KeyCode.DownArrow))
            verticalInput -= 1f;

        // Calculate current normalized height offset (0 at min, 1 at max allowed offset from target.y)
        float minOffsetFromTarget = minCameraHeight - targetTransform.position.y;
        float maxOffsetFromTarget = maxCameraHeight - targetTransform.position.y;
        float normalizedOffset = Mathf.InverseLerp(minOffsetFromTarget, maxOffsetFromTarget, _currentHeightOffset);

        // Calculate resistance: increases as normalizedOffset approaches 0 or 1
        float resistanceValue = 1f - (Mathf.Abs(normalizedOffset - 0.5f) * 2f);
        resistanceValue = Mathf.Pow(resistanceValue, verticalResistanceFactor);

        // Apply vertical input with resistance to the height offset
        _currentHeightOffset += verticalInput * verticalPanSpeed * resistanceValue;
        _currentHeightOffset = Mathf.Clamp(_currentHeightOffset, minOffsetFromTarget, maxOffsetFromTarget);

        // Update camera position based on calculated values
        if (horizontalInput != 0f || verticalInput != 0f)
            UpdateCameraPosition();
    }

    void UpdateCameraPosition()
    {
        if (targetTransform == null) return;

        // 1. Calculate the camera's horizontal position (X and Z) on the orbit circle
        // The angle (_currentYaw) determines the position around the target.
        Vector3 flatOffsetFromTarget = new Vector3(
            Mathf.Sin(_currentYaw * Mathf.Deg2Rad) * initialOrbitDistance,
            0, // Y is 0 for the flat calculation
            Mathf.Cos(_currentYaw * Mathf.Deg2Rad) * initialOrbitDistance
        );

        // 2. Combine with target's position and the vertical height offset
        Vector3 newCameraPosition = targetTransform.position + flatOffsetFromTarget;
        newCameraPosition.y = targetTransform.position.y + _currentHeightOffset; // Set camera's Y directly

        // Apply the calculated position to the camera
        transform.position = newCameraPosition;

        // 3. Make the camera always look at the target
        transform.LookAt(targetTransform.position);
    }

    // Optional: Call this from GameManager to set the initial camera position,
    // or if the target changes during gameplay.
    public void SetTargetAndReset(Transform newTarget, float newDistance = 10f)
    {
        targetTransform = newTarget;
        initialOrbitDistance = newDistance;
        Start(); // Re-run start logic to re-initialize angles and position
    }
}