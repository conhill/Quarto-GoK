using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Attach this to a button to debug click events
/// </summary>
public class ButtonClickDebug : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    private Button button;
    
    void Start()
    {
        button = GetComponent<Button>();
        if (button != null)
        {
            Debug.Log($"[ButtonClickDebug] Button found on {gameObject.name}, Interactable: {button.interactable}");
        }
        else
        {
            Debug.LogError($"[ButtonClickDebug] No Button component found on {gameObject.name}!");
        }
    }
    
    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log($"=== [ButtonClickDebug] POINTER CLICK on {gameObject.name} ===");
        Debug.Log($"[ButtonClickDebug] Button interactable: {(button != null ? button.interactable.ToString() : "No Button")}");
        Debug.Log($"[ButtonClickDebug] Click position: {eventData.position}");
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log($"[ButtonClickDebug] Mouse ENTERED {gameObject.name}");
    }
    
    public void OnPointerExit(PointerEventData eventData)
    {
        Debug.Log($"[ButtonClickDebug] Mouse EXITED {gameObject.name}");
    }
}
