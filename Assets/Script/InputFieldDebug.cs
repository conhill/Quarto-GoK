using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Temporary diagnostic script to debug input field issues.
/// Attach to your PlayerName InputField to see what's blocking it.
/// </summary>
public class InputFieldDebug : MonoBehaviour
{
    private TMP_InputField inputField;
    private bool hasLogged = false;

    void Start()
    {
        inputField = GetComponent<TMP_InputField>();
        
        if (inputField == null)
        {
            Debug.LogError("[InputFieldDebug] No TMP_InputField component found on this GameObject!");
            return;
        }

        // Log initial state
        LogInputFieldState();
    }

    void Update()
    {
        if (!hasLogged && Input.GetMouseButtonDown(0))
        {
            LogInputFieldState();
            CheckBlockingElements();
            hasLogged = true;
        }
    }

    void LogInputFieldState()
    {
        if (inputField == null) return;

        Debug.Log("=== INPUT FIELD DEBUG ===");
        Debug.Log($"GameObject: {gameObject.name}");
        Debug.Log($"Layer: {LayerMask.LayerToName(gameObject.layer)}");
        Debug.Log($"Active: {gameObject.activeInHierarchy}");
        Debug.Log($"Enabled: {enabled}");
        
        Debug.Log($"\n--- TMP_InputField Component ---");
        Debug.Log($"Interactable: {inputField.interactable}");
        Debug.Log($"ReadOnly: {inputField.readOnly}");
        Debug.Log($"Text: '{inputField.text}'");
        Debug.Log($"IsFocused: {inputField.isFocused}");
        
        // Check for blocking Canvas Groups
        CanvasGroup[] canvasGroups = GetComponentsInParent<CanvasGroup>();
        if (canvasGroups.Length > 0)
        {
            Debug.Log($"\n--- Canvas Groups (checking for blockers) ---");
            foreach (var cg in canvasGroups)
            {
                Debug.Log($"Canvas Group on '{cg.gameObject.name}': " +
                         $"Alpha={cg.alpha}, " +
                         $"Interactable={cg.interactable}, " +
                         $"BlocksRaycasts={cg.blocksRaycasts}, " +
                         $"IgnoreParentGroups={cg.ignoreParentGroups}");
                
                if (!cg.interactable)
                {
                    Debug.LogWarning($"⚠️ Canvas Group on '{cg.gameObject.name}' is NOT INTERACTABLE - this blocks input!");
                }
                if (!cg.blocksRaycasts)
                {
                    Debug.LogWarning($"⚠️ Canvas Group on '{cg.gameObject.name}' does NOT block raycasts - clicks pass through!");
                }
            }
        }
        
        // Check Image components (raycast targets)
        Image[] images = GetComponentsInChildren<Image>();
        Debug.Log($"\n--- Image Components (Raycast Targets) ---");
        foreach (var img in images)
        {
            Debug.Log($"Image on '{img.gameObject.name}': RaycastTarget={img.raycastTarget}");
        }
        
        Debug.Log("========================\n");
    }

    void CheckBlockingElements()
    {
        Debug.Log("\n=== CHECKING FOR UI BLOCKERS ===");
        
        // Check if there's a panel or image covering the input
        GraphicRaycaster raycaster = GetComponentInParent<GraphicRaycaster>();
        if (raycaster == null)
        {
            Debug.LogError("❌ No GraphicRaycaster found in parent Canvas!");
        }
        else
        {
            Debug.Log($"✓ GraphicRaycaster found on: {raycaster.gameObject.name}");
        }
        
        // Check Canvas
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("❌ No Canvas found!");
        }
        else
        {
            Debug.Log($"✓ Canvas found: {canvas.gameObject.name}, RenderMode={canvas.renderMode}");
        }
        
        Debug.Log("================================\n");
    }
}
