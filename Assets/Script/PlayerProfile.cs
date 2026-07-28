using UnityEngine;

/// <summary>
/// Manages player profile data including selected character and player name.
/// Data is stored in PlayerPrefs for persistence across sessions.
/// </summary>
public class PlayerProfile : MonoBehaviour
{
    public static PlayerProfile Instance { get; private set; }

    [Header("Player Data")]
    private string playerName = "";
    private int selectedCharacterId = 0; // Index of selected character/person
    private string selectedCharacterName = ""; // Name of selected character

    // PlayerPrefs keys
    private const string PLAYER_NAME_KEY = "PlayerName";
    private const string SELECTED_CHARACTER_KEY = "SelectedCharacter";
    private const string SELECTED_CHARACTER_NAME_KEY = "SelectedCharacterName";

    void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadPlayerData();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Loads player data from PlayerPrefs
    /// </summary>
    private void LoadPlayerData()
    {
        playerName = PlayerPrefs.GetString(PLAYER_NAME_KEY, "");
        selectedCharacterId = PlayerPrefs.GetInt(SELECTED_CHARACTER_KEY, 0);
        selectedCharacterName = PlayerPrefs.GetString(SELECTED_CHARACTER_NAME_KEY, "");
        
        Debug.Log($"[PlayerProfile] Loaded data - Name: {playerName}, Character: {selectedCharacterName} (ID: {selectedCharacterId})");
    }

    /// <summary>
    /// Sets the player's name and saves it
    /// </summary>
    public void SetPlayerName(string name)
    {
        playerName = name;
        PlayerPrefs.SetString(PLAYER_NAME_KEY, name);
        PlayerPrefs.Save();
        Debug.Log($"[PlayerProfile] Saved player name: {name}");
    }

    /// <summary>
    /// Gets the player's name
    /// </summary>
    public string GetPlayerName()
    {
        return playerName;
    }

    /// <summary>
    /// Sets the selected character ID and name, and saves them
    /// </summary>
    public void SetSelectedCharacter(int characterId, string characterName)
    {
        selectedCharacterId = characterId;
        selectedCharacterName = characterName;
        PlayerPrefs.SetInt(SELECTED_CHARACTER_KEY, characterId);
        PlayerPrefs.SetString(SELECTED_CHARACTER_NAME_KEY, characterName);
        PlayerPrefs.Save();
        Debug.Log($"[PlayerProfile] Saved selected character: {characterName} (ID: {characterId})");
    }

    /// <summary>
    /// Gets the selected character ID
    /// </summary>
    public int GetSelectedCharacterId()
    {
        return selectedCharacterId;
    }

    /// <summary>
    /// Gets the selected character name
    /// </summary>
    public string GetSelectedCharacter()
    {
        return selectedCharacterName;
    }

    /// <summary>
    /// Checks if the player has completed their profile setup
    /// </summary>
    public bool IsProfileComplete()
    {
        bool hasName = !string.IsNullOrEmpty(playerName);
        bool hasCharacter = selectedCharacterId >= 0;
        return hasName && hasCharacter;
    }

    /// <summary>
    /// Clears all player profile data
    /// </summary>
    public void ClearProfile()
    {
        playerName = "";
        selectedCharacterId = 0;
        selectedCharacterName = "";
        PlayerPrefs.DeleteKey(PLAYER_NAME_KEY);
        PlayerPrefs.DeleteKey(SELECTED_CHARACTER_NAME_KEY);
        PlayerPrefs.DeleteKey(SELECTED_CHARACTER_KEY);
        PlayerPrefs.Save();
        Debug.Log("[PlayerProfile] Profile data cleared");
    }
}
