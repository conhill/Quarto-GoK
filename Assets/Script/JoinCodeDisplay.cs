using UnityEngine;
using TMPro;

/// <summary>
/// Displays the Relay join code for the host to share with other players.
/// Attach this to a UI Text element in your scene.
/// </summary>
public class JoinCodeDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI joinCodeText;

    private void Start()
    {
        if (joinCodeText == null)
        {
            joinCodeText = GetComponent<TextMeshProUGUI>();
        }
        
        if (joinCodeText == null)
        {
            Debug.LogError("❌ JoinCodeDisplay: No TextMeshProUGUI component found!");
        }
        else
        {
            Debug.Log("✅ JoinCodeDisplay: TextMeshProUGUI component found and ready");
        }
    }

    /// <summary>
    /// Call this method to display the join code after creating a relay.
    /// </summary>
    public void DisplayJoinCode(string joinCode)
    {
        Debug.Log($"📝 DisplayJoinCode called with: {joinCode}");
        
        if (joinCodeText != null)
        {
            joinCodeText.text = $"Join Code: {joinCode}\n\nShare this code with other players!";
            Debug.Log($"✅ Join code set to TextMeshProUGUI: {joinCodeText.text}");
        }
        else
        {
            Debug.LogError("❌ JoinCodeText is not assigned!");
        }
    }

    /// <summary>
    /// Clear the join code display.
    /// </summary>
    public void ClearJoinCode()
    {
        if (joinCodeText != null)
        {
            joinCodeText.text = "";
        }
    }
}
