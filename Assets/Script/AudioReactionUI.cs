using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UI controller for the audio reaction buttons.
/// Attach to a UI panel that contains the 3 reaction buttons.
/// Uses the player's selected character voice from PlayerProfile.
/// </summary>
public class AudioReactionUI : MonoBehaviour
{
    [Header("Reaction Buttons")]
    public Button category1Button;
    public Button category2Button;
    public Button category3Button;
    
    [Header("Button Labels (Optional)")]
    public TextMeshProUGUI category1Label;
    public TextMeshProUGUI category2Label;
    public TextMeshProUGUI category3Label;
    
    [Header("Visual Feedback")]
    public Color normalColor = Color.white;
    public Color pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    public Color cooldownColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
    public float flashDuration = 0.2f;
    
    private AudioReactionSystem reactionSystem;
    private bool isFlashing = false;
    private float flashTimer = 0f;
    private Button lastPressedButton;
    private string playerCharacterName;

    void Start()
    {
        // Find the reaction system
        reactionSystem = AudioReactionSystem.Instance;
        
        if (reactionSystem == null)
        {
            Debug.LogError("[AudioReactionUI] AudioReactionSystem not found! Add it to the scene.");
            return;
        }
        
        // Get the player's selected character from PlayerProfile
        if (PlayerProfile.Instance != null)
        {
            playerCharacterName = PlayerProfile.Instance.GetSelectedCharacter();
            Debug.Log($"[AudioReactionUI] Loaded player character: {playerCharacterName}");
            
            if (string.IsNullOrEmpty(playerCharacterName))
            {
                Debug.LogWarning("[AudioReactionUI] No character selected! Reactions may not work.");
            }
        }
        else
        {
            Debug.LogError("[AudioReactionUI] PlayerProfile not found! Cannot load character selection.");
        }
        
        // Setup button listeners
        if (category1Button != null)
        {
            category1Button.onClick.AddListener(() => OnReactionButtonClicked(0, category1Button));
        }
        
        if (category2Button != null)
        {
            category2Button.onClick.AddListener(() => OnReactionButtonClicked(1, category2Button));
        }
        
        if (category3Button != null)
        {
            category3Button.onClick.AddListener(() => OnReactionButtonClicked(2, category3Button));
        }
        
        // Set button labels if available
        // UpdateButtonLabels();
        
        Debug.Log("[AudioReactionUI] Initialized with 3 reaction buttons");
    }

    void Update()
    {
        // Update button states based on cooldown
        UpdateButtonStates();
        
        // Handle visual flash effect
        if (isFlashing)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                isFlashing = false;
                if (lastPressedButton != null)
                {
                    SetButtonColor(lastPressedButton, normalColor);
                }
            }
        }
    }

    /// <summary>
    /// Called when any reaction button is clicked
    /// </summary>
    private void OnReactionButtonClicked(int categoryIndex, Button button)
    {
        if (reactionSystem == null) return;
        
        // Validate we have a character selected
        if (string.IsNullOrEmpty(playerCharacterName))
        {
            Debug.LogError("[AudioReactionUI] No character selected! Cannot play reaction.");
            return;
        }
        
        // Check if we can play a reaction
        if (!reactionSystem.CanPlayReaction())
        {
            Debug.Log($"[AudioReactionUI] Cooldown active: {reactionSystem.GetRemainingCooldown():F1}s remaining");
            return;
        }
        
        // Play menu click sound if available
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuClickSound();
        }
        
        // Visual feedback
        StartButtonFlash(button);
        
        // Play the reaction using the player's character voice
        reactionSystem.PlayReaction(playerCharacterName, categoryIndex);
        
        Debug.Log($"[AudioReactionUI] {playerCharacterName} reaction button {categoryIndex} clicked");
    }

    /// <summary>
    /// Updates button interactability based on cooldown
    /// </summary>
    private void UpdateButtonStates()
    {
        if (reactionSystem == null) return;
        
        bool canReact = reactionSystem.CanPlayReaction();
        
        // Update all buttons
        UpdateButtonState(category1Button, canReact);
        UpdateButtonState(category2Button, canReact);
        UpdateButtonState(category3Button, canReact);
    }

    /// <summary>
    /// Updates a single button's state
    /// </summary>
    private void UpdateButtonState(Button button, bool canReact)
    {
        if (button == null) return;
        
        button.interactable = canReact;
        
        // Visual feedback for cooldown
        if (!canReact && !isFlashing)
        {
            SetButtonColor(button, cooldownColor);
        }
        else if (canReact && !isFlashing)
        {
            SetButtonColor(button, normalColor);
        }
    }

    /// <summary>
    /// Starts a visual flash effect on a button
    /// </summary>
    private void StartButtonFlash(Button button)
    {
        lastPressedButton = button;
        isFlashing = true;
        flashTimer = flashDuration;
        SetButtonColor(button, pressedColor);
    }

    /// <summary>
    /// Sets the color of a button's image
    /// </summary>
    private void SetButtonColor(Button button, Color color)
    {
        if (button == null) return;
        
        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage != null)
        {
            buttonImage.color = color;
        }
    }

    /// <summary>
    /// Updates button labels with default category names
    /// </summary>
    private void UpdateButtonLabels()
    {
        if (category1Label != null)
        {
            category1Label.text = "Positive";
        }
        
        if (category2Label != null)
        {
            category2Label.text = "Negative";
        }
        
        if (category3Label != null)
        {
            category3Label.text = "Thinking";
        }
    }
}
