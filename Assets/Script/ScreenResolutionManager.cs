// using UnityEngine;

// /// <summary>
// /// Manages screen resolution and prevents camera zoom issues
// /// Attach to a GameObject in your first scene (e.g., GameManager)
// /// </summary>
// public class ScreenResolutionManager : MonoBehaviour
// {
//     [Header("Target Resolution")]
//     [Tooltip("Target width for the game")]
//     public int targetWidth = 1920;
    
//     [Tooltip("Target height for the game")]
//     public int targetHeight = 1080;
    
//     [Tooltip("Force this resolution on start")]
//     public bool forceResolutionOnStart = true;
    
//     [Tooltip("Allow fullscreen mode")]
//     public bool allowFullscreen = false;
    
//     [Header("Camera Settings")]
//     [Tooltip("Lock camera aspect ratio (prevents zoom on resize)")]
//     public bool lockCameraAspect = true;
    
//     [Tooltip("Target aspect ratio (width / height)")]
//     public float targetAspectRatio = 16f / 9f; // 1.7778 for 16:9
    
//     void Awake()
//     {
//         if (forceResolutionOnStart)
//         {
//             SetResolution();
//         }
        
//         if (lockCameraAspect)
//         {
//             ApplyAspectRatioToCamera();
//         }
//     }
    
//     /// <summary>
//     /// Forces the screen to target resolution
//     /// </summary>
//     public void SetResolution()
//     {
//         Screen.SetResolution(targetWidth, targetHeight, allowFullscreen);
//         Debug.Log($"[ScreenResolutionManager] Resolution set to {targetWidth}x{targetHeight}, Fullscreen: {allowFullscreen}");
//     }
    
//     /// <summary>
//     /// Locks camera aspect ratio to prevent zoom issues
//     /// </summary>
//     private void ApplyAspectRatioToCamera()
//     {
//         Camera mainCamera = Camera.main;
//         if (mainCamera == null)
//         {
//             Debug.LogWarning("[ScreenResolutionManager] No main camera found!");
//             return;
//         }
        
//         // Calculate current aspect ratio
//         float currentAspect = (float)Screen.width / Screen.height;
        
//         // Calculate viewport rect to maintain target aspect
//         if (currentAspect > targetAspectRatio)
//         {
//             // Screen is wider than target - add pillarboxing (black bars on sides)
//             float width = targetAspectRatio / currentAspect;
//             mainCamera.rect = new Rect((1f - width) / 2f, 0f, width, 1f);
//         }
//         else
//         {
//             // Screen is taller than target - add letterboxing (black bars top/bottom)
//             float height = currentAspect / targetAspectRatio;
//             mainCamera.rect = new Rect(0f, (1f - height) / 2f, 1f, height);
//         }
        
//         Debug.Log($"[ScreenResolutionManager] Camera aspect locked to {targetAspectRatio:F3}");
//     }
    
//     /// <summary>
//     /// Call this if screen size changes during gameplay
//     /// </summary>
//     void Update()
//     {
//         if (lockCameraAspect && (Screen.width != targetWidth || Screen.height != targetHeight))
//         {
//             ApplyAspectRatioToCamera();
//         }
//     }
// }
