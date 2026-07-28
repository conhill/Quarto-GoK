using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Manages computer opponent character selection and data.
/// Randomly selects a character that wasn't chosen by the player.
/// </summary>
public class ComputerOpponentCharacter : MonoBehaviour
{
    public static ComputerOpponentCharacter Instance { get; private set; }
    
    [Header("Computer Opponent Info")]
    private string opponentCharacterName = "";
    private int opponentCharacterIndex = -1;
    private CharacterVoiceData opponentVoiceData = null;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[ComputerOpponentCharacter] Computer opponent character manager initialized");
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// Selects a random character for the computer opponent, excluding the player's choice.
    /// Call this when starting a single-player game.
    /// </summary>
    public void SelectOpponentCharacter()
    {
        if (CharacterDataManager.Instance == null)
        {
            Debug.LogError("[ComputerOpponentCharacter] CharacterDataManager not found!");
            opponentCharacterName = "Unknown Opponent";
            return;
        }
        
        // Get player's selected character
        string playerCharacterName = "";
        
        if (PlayerProfile.Instance != null)
        {
            playerCharacterName = PlayerProfile.Instance.GetSelectedCharacter();
        }
        
        // Get available opponents from CharacterDataManager (excluding player)
        List<string> availableOpponents = CharacterDataManager.Instance.GetCharacterNamesExcluding(playerCharacterName);
        
        if (availableOpponents.Count == 0)
        {
            Debug.LogWarning("[ComputerOpponentCharacter] No available characters! Using fallback.");
            opponentCharacterName = CharacterDataManager.Instance.GetCharacterName(0);
            opponentCharacterIndex = 0;
        }
        else
        {
            // Randomly select from available characters
            int randomIndex = Random.Range(0, availableOpponents.Count);
            opponentCharacterName = availableOpponents[randomIndex];
            opponentCharacterIndex = CharacterDataManager.Instance.GetCharacterIndex(opponentCharacterName);
        }
        
        // Get voice data from CharacterDataManager
        opponentVoiceData = CharacterDataManager.Instance.GetCharacterVoiceData(opponentCharacterName);
        if (opponentVoiceData == null)
        {
            Debug.LogWarning($"[ComputerOpponentCharacter] No voice data for {opponentCharacterName}");
        }
        
        // Save to PlayerPrefs for persistence
        PlayerPrefs.SetString("OpponentCharacterName", opponentCharacterName);
        PlayerPrefs.SetInt("OpponentCharacterIndex", opponentCharacterIndex);
        PlayerPrefs.Save();
        
        Debug.Log($"\n========================================\n" +
                  $"   COMPUTER OPPONENT SELECTED:\n" +
                  $"   {opponentCharacterName}\n" +
                  $"========================================\n");
    }
    
    /// <summary>
    /// Sets a specific opponent character (used for Arcade Mode)
    /// </summary>
    public void SetSpecificOpponent(string characterName)
    {
        if (CharacterDataManager.Instance == null)
        {
            Debug.LogError("[ComputerOpponentCharacter] CharacterDataManager not found!");
            SelectOpponentCharacter(); // Fallback to random
            return;
        }
        
        int characterIndex = CharacterDataManager.Instance.GetCharacterIndex(characterName);
        
        if (characterIndex == -1)
        {
            Debug.LogError($"[ComputerOpponentCharacter] Character '{characterName}' not found!");
            SelectOpponentCharacter(); // Fallback to random
            return;
        }
        
        opponentCharacterIndex = characterIndex;
        opponentCharacterName = characterName;
        
        // Get voice data from CharacterDataManager
        opponentVoiceData = CharacterDataManager.Instance.GetCharacterVoiceData(characterName);
        if (opponentVoiceData == null)
        {
            Debug.LogWarning($"[ComputerOpponentCharacter] No voice data for {opponentCharacterName}");
        }
        
        // Save to PlayerPrefs
        PlayerPrefs.SetString("OpponentCharacterName", opponentCharacterName);
        PlayerPrefs.SetInt("OpponentCharacterIndex", opponentCharacterIndex);
        PlayerPrefs.Save();
        
        Debug.Log($"[ComputerOpponentCharacter] Set specific opponent: {opponentCharacterName}");
    }
    
    /// <summary>
    /// Gets the opponent's character name
    /// </summary>
    public string GetOpponentCharacterName()
    {
        // Try to load from PlayerPrefs if not set
        if (string.IsNullOrEmpty(opponentCharacterName))
        {
            opponentCharacterName = PlayerPrefs.GetString("OpponentCharacterName", "Unknown Opponent");
            opponentCharacterIndex = PlayerPrefs.GetInt("OpponentCharacterIndex", -1);
            
            // Reload voice data from CharacterDataManager
            if (CharacterDataManager.Instance != null && !string.IsNullOrEmpty(opponentCharacterName))
            {
                opponentVoiceData = CharacterDataManager.Instance.GetCharacterVoiceData(opponentCharacterName);
            }
        }
        
        return opponentCharacterName;
    }
    
    /// <summary>
    /// Gets the opponent's character index
    /// </summary>
    public int GetOpponentCharacterIndex()
    {
        // Try to load from PlayerPrefs if not set
        if (opponentCharacterIndex < 0)
        {
            opponentCharacterIndex = PlayerPrefs.GetInt("OpponentCharacterIndex", -1);
        }
        
        return opponentCharacterIndex;
    }
    
    /// <summary>
    /// Gets the opponent's voice data
    /// </summary>
    public CharacterVoiceData GetOpponentVoiceData()
    {
        // Ensure data is loaded
        if (opponentVoiceData == null)
        {
            GetOpponentCharacterName(); // This will trigger loading from PlayerPrefs
        }
        
        return opponentVoiceData;
    }
    
    /// <summary>
    /// Gets a random reaction line (audio + text) for a category, or null if none exist.
    /// </summary>
    public CharacterVoiceData.ReactionLine GetRandomOpponentReactionLine(int categoryIndex)
    {
        if (opponentVoiceData == null)
        {
            Debug.LogWarning("[ComputerOpponentCharacter] No voice data for opponent!");
            return null;
        }
        var list = opponentVoiceData.GetReactionListForCategory(categoryIndex - 1); // categoryIndex: 1=pos, 2=neg, 3=think
        if (list == null || list.Count == 0)
        {
            Debug.LogWarning($"[ComputerOpponentCharacter] No reaction lines in category {categoryIndex} for {opponentCharacterName}");
            return null;
        }
        return list[Random.Range(0, list.Count)];
    }
    
    /// <summary>
    /// Clears the opponent selection (call when returning to menu)
    /// </summary>
    public void ClearOpponentSelection()
    {
        opponentCharacterName = "";
        opponentCharacterIndex = -1;
        opponentVoiceData = null;
        PlayerPrefs.DeleteKey("OpponentCharacterName");
        PlayerPrefs.DeleteKey("OpponentCharacterIndex");
        PlayerPrefs.Save();
    }
}
