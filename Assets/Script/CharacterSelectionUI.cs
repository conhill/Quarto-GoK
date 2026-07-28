using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Handles the character selection UI including character buttons, name input, and confirmation.
/// Attach this to your Character Selection Canvas.
/// </summary>
public class CharacterSelectionUI : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField nameInputField;
    public Button confirmButton;
    public GameObject characterSelectionPanel;
    
    [Header("Character Buttons")]
    public List<Button> characterButtons = new List<Button>();
    
    [Header("Visual Feedback")]
    public Color selectedColor = new Color(0.3f, 0.8f, 0.3f, 1f); // Green tint
    public Color unselectedColor = Color.white;
    public GameObject selectionIndicator; // Optional: a highlight object to show selection
    
    [Header("Audio")]
    public AudioClip characterSelectSound;
    public AudioClip confirmSound;
    
    private int currentlySelectedCharacter = -1;
    private AudioSource audioSource;

    void Start()
    {
        // Get or add audio source
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        
        // Load previously saved data if exists
        if (PlayerProfile.Instance != null)
        {
            string savedName = PlayerProfile.Instance.GetPlayerName();
            int savedCharacter = PlayerProfile.Instance.GetSelectedCharacterId();
            
            if (!string.IsNullOrEmpty(savedName) && nameInputField != null)
            {
                nameInputField.text = savedName;
            }
            
            if (savedCharacter >= 0)
            {
                SelectCharacter(savedCharacter);
            }
        }
        
        // Setup character button listeners
        for (int i = 0; i < characterButtons.Count; i++)
        {
            int characterIndex = i; // Capture index for closure
            if (characterButtons[i] != null)
            {
                characterButtons[i].onClick.AddListener(() => OnCharacterButtonClicked(characterIndex));
            }
        }
        
        // Setup confirm button
        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(OnConfirmButtonClicked);
            confirmButton.interactable = false; // Disabled until valid selection
        }
        
        // Setup name input field listener
        if (nameInputField != null)
        {
            nameInputField.onValueChanged.AddListener(OnNameChanged);
        }
        
        UpdateConfirmButtonState();
    }

    /// <summary>
    /// Called when a character button is clicked
    /// </summary>
    private void OnCharacterButtonClicked(int characterIndex)
    {
        SelectCharacter(characterIndex);
        
        // Play selection sound
        if (characterSelectSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(characterSelectSound);
        }
        
        // Play menu click sound if AudioManager exists
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuClickSound();
        }
        
        UpdateConfirmButtonState();
    }

    /// <summary>
    /// Selects a character and updates visual feedback
    /// </summary>
    private void SelectCharacter(int characterIndex)
    {
        if (characterIndex < 0 || characterIndex >= characterButtons.Count)
        {
            Debug.LogWarning($"[CharacterSelection] Invalid character index: {characterIndex}");
            return;
        }
        
        currentlySelectedCharacter = characterIndex;
        
        // Update visual feedback for all buttons
        for (int i = 0; i < characterButtons.Count; i++)
        {
            if (characterButtons[i] != null)
            {
                Image buttonImage = characterButtons[i].GetComponent<Image>();
                if (buttonImage != null)
                {
                    buttonImage.color = (i == characterIndex) ? selectedColor : unselectedColor;
                }
            }
        }
        
        // Move selection indicator if it exists
        if (selectionIndicator != null && characterButtons[characterIndex] != null)
        {
            selectionIndicator.SetActive(true);
            selectionIndicator.transform.SetParent(characterButtons[characterIndex].transform, false);
            selectionIndicator.transform.localPosition = Vector3.zero;
        }
        
        Debug.Log($"[CharacterSelection] Selected character: {characterIndex}");
    }

    /// <summary>
    /// Called when name input changes
    /// </summary>
    private void OnNameChanged(string newName)
    {
        UpdateConfirmButtonState();
    }

    /// <summary>
    /// Updates the confirm button's interactable state based on valid input
    /// </summary>
    private void UpdateConfirmButtonState()
    {
        if (confirmButton == null) return;
        
        bool hasValidName = nameInputField != null && !string.IsNullOrEmpty(nameInputField.text.Trim());
        bool hasSelectedCharacter = currentlySelectedCharacter >= 0;
        
        confirmButton.interactable = hasValidName && hasSelectedCharacter;
        
        Debug.Log($"[CharacterSelection] Confirm button state: Name={hasValidName}, Character={hasSelectedCharacter}");
    }

    /// <summary>
    /// Called when confirm button is clicked
    /// </summary>
    private void OnConfirmButtonClicked()
    {
        if (currentlySelectedCharacter < 0 || nameInputField == null || string.IsNullOrEmpty(nameInputField.text.Trim()))
        {
            Debug.LogWarning("[CharacterSelection] Cannot confirm - invalid data");
            return;
        }
        
        // Save to PlayerProfile
        if (PlayerProfile.Instance != null)
        {
            string characterName = currentlySelectedCharacter < characterButtons.Count ? characterButtons[currentlySelectedCharacter].GetComponentInChildren<TextMeshProUGUI>().text : "Unknown";
            PlayerProfile.Instance.SetPlayerName(nameInputField.text.Trim());
            PlayerProfile.Instance.SetSelectedCharacter(currentlySelectedCharacter, characterName);
        }
        else
        {
            // Fallback to direct PlayerPrefs if no instance
            PlayerPrefs.SetString("PlayerName", nameInputField.text.Trim());
            PlayerPrefs.SetInt("SelectedCharacter", currentlySelectedCharacter);
            PlayerPrefs.Save();
            Debug.LogWarning("[CharacterSelection] PlayerProfile instance not found - saved to PlayerPrefs directly");
        }
        
        // Play confirm sound
        if (confirmSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(confirmSound);
        }
        
        Debug.Log($"[CharacterSelection] Profile confirmed - Name: {nameInputField.text.Trim()}, Character: {currentlySelectedCharacter}");
        
        // Hide this panel and continue to main menu
        if (characterSelectionPanel != null)
        {
            characterSelectionPanel.SetActive(false);
        }
        
        // Notify GameManager to show main menu
        if (GameManager.Instance != null)
        {
            // You can add a method to GameManager to handle this
            // For now, we'll just log
            Debug.Log("[CharacterSelection] Ready to show main menu");
            // GameManager.Instance.ShowMainMenuAfterSelection();
        }
    }

    /// <summary>
    /// Public method to show/hide the character selection panel
    /// </summary>
    public void ShowPanel(bool show)
    {
        if (characterSelectionPanel != null)
        {
            characterSelectionPanel.SetActive(show);
        }
    }

    /// <summary>
    /// Resets the character selection (for testing or clearing profile)
    /// </summary>
    public void ResetSelection()
    {
        currentlySelectedCharacter = -1;
        
        if (nameInputField != null)
        {
            nameInputField.text = "";
        }
        
        // Reset all button colors
        foreach (var button in characterButtons)
        {
            if (button != null)
            {
                Image buttonImage = button.GetComponent<Image>();
                if (buttonImage != null)
                {
                    buttonImage.color = unselectedColor;
                }
            }
        }
        
        if (selectionIndicator != null)
        {
            selectionIndicator.SetActive(false);
        }
        
        UpdateConfirmButtonState();
    }
}
