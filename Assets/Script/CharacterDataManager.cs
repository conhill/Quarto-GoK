using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Central manager for all character data loaded from CharacterVoiceData ScriptableObjects.
/// Loads once in Menu scene and persists across scenes via DontDestroyOnLoad.
/// Provides character portraits, names, and prefabs to other systems.
/// </summary>
public class CharacterDataManager : MonoBehaviour
{
    public static CharacterDataManager Instance { get; private set; }

    [Header("Character Data Sources")]
    [Tooltip("Reference to CharacterCarousel to get character prefabs and names")]
    public CharacterCarousel characterCarousel;
    
    [Tooltip("All CharacterVoiceData assets (one per character, same order as CharacterCarousel)")]
    public List<CharacterVoiceData> characterVoiceData = new List<CharacterVoiceData>();

    [Header("Cached Data (Auto-populated at runtime)")]
    private List<string> characterNames = new List<string>();
    private List<GameObject> characterPrefabs = new List<GameObject>();
    private List<Texture> characterPortraits = new List<Texture>();
    private Dictionary<string, int> characterNameToIndex = new Dictionary<string, int>();
    private Dictionary<string, CharacterVoiceData> characterNameToVoiceData = new Dictionary<string, CharacterVoiceData>();

    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadCharacterData();
            Debug.Log("[CharacterDataManager] Character data manager initialized and persisted");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Loads all character data from CharacterCarousel and CharacterVoiceData
    /// </summary>
    private void LoadCharacterData()
    {
        if (characterCarousel == null)
        {
            Debug.LogError("[CharacterDataManager] CharacterCarousel reference not assigned!");
            return;
        }

        if (characterVoiceData.Count == 0)
        {
            Debug.LogError("[CharacterDataManager] No CharacterVoiceData assigned!");
            return;
        }

        // Get character names and prefabs from CharacterCarousel
        characterNames = new List<string>(characterCarousel.characterNames);
        characterPrefabs = new List<GameObject>(characterCarousel.characterPrefabs);

        // Validate counts match
        if (characterNames.Count != characterPrefabs.Count)
        {
            Debug.LogError($"[CharacterDataManager] Character names count ({characterNames.Count}) doesn't match prefabs count ({characterPrefabs.Count})!");
            return;
        }

        if (characterNames.Count != characterVoiceData.Count)
        {
            Debug.LogWarning($"[CharacterDataManager] Character names count ({characterNames.Count}) doesn't match voice data count ({characterVoiceData.Count})!");
        }

        // Build lookup dictionaries and extract portraits
        characterPortraits.Clear();
        characterNameToIndex.Clear();
        characterNameToVoiceData.Clear();

        // Create a dictionary to find voice data by character name (from the voice data's characterName field)
        Dictionary<string, CharacterVoiceData> voiceDataByName = new Dictionary<string, CharacterVoiceData>();
        foreach (CharacterVoiceData voiceData in characterVoiceData)
        {
            if (voiceData != null && !string.IsNullOrEmpty(voiceData.characterName))
            {
                voiceDataByName[voiceData.characterName] = voiceData;
            }
        }

        for (int i = 0; i < characterNames.Count; i++)
        {
            string charName = characterNames[i];
            
            // Build name-to-index lookup
            characterNameToIndex[charName] = i;

            // Find matching voice data by name (NOT by index)
            if (voiceDataByName.TryGetValue(charName, out CharacterVoiceData voiceData))
            {
                // Store voice data lookup
                characterNameToVoiceData[charName] = voiceData;

                // Extract portrait texture from reactionImage sprite
                if (voiceData.reactionImage != null)
                {
                    Texture portraitTexture = voiceData.reactionImage.texture;
                    characterPortraits.Add(portraitTexture);
                    Debug.Log($"[CharacterDataManager] Loaded portrait for {charName}: {portraitTexture.name}");
                }
                else
                {
                    Debug.LogWarning($"[CharacterDataManager] No reactionImage found for {charName}!");
                    characterPortraits.Add(null);
                }
            }
            else
            {
                Debug.LogWarning($"[CharacterDataManager] No voice data found for character '{charName}'");
                characterPortraits.Add(null);
            }
        }

        Debug.Log($"[CharacterDataManager] Loaded {characterNames.Count} characters with portraits and voice data");
    }

    // ==================== PUBLIC ACCESSORS ====================

    /// <summary>
    /// Gets all character names
    /// </summary>
    public List<string> GetCharacterNames()
    {
        return new List<string>(characterNames);
    }

    /// <summary>
    /// Gets all character prefabs
    /// </summary>
    public List<GameObject> GetCharacterPrefabs()
    {
        return new List<GameObject>(characterPrefabs);
    }

    /// <summary>
    /// Gets all character portraits (as Textures)
    /// </summary>
    public List<Texture> GetCharacterPortraits()
    {
        return new List<Texture>(characterPortraits);
    }

    /// <summary>
    /// Gets character index by name
    /// </summary>
    public int GetCharacterIndex(string characterName)
    {
        if (characterNameToIndex.TryGetValue(characterName, out int index))
        {
            return index;
        }
        Debug.LogWarning($"[CharacterDataManager] Character '{characterName}' not found!");
        return -1;
    }

    /// <summary>
    /// Gets character name by index
    /// </summary>
    public string GetCharacterName(int index)
    {
        if (index >= 0 && index < characterNames.Count)
        {
            return characterNames[index];
        }
        Debug.LogWarning($"[CharacterDataManager] Invalid character index: {index}");
        return "";
    }

    /// <summary>
    /// Gets character prefab by name
    /// </summary>
    public GameObject GetCharacterPrefab(string characterName)
    {
        int index = GetCharacterIndex(characterName);
        if (index >= 0 && index < characterPrefabs.Count)
        {
            return characterPrefabs[index];
        }
        return null;
    }

    /// <summary>
    /// Gets character prefab by index
    /// </summary>
    public GameObject GetCharacterPrefab(int index)
    {
        if (index >= 0 && index < characterPrefabs.Count)
        {
            return characterPrefabs[index];
        }
        return null;
    }

    /// <summary>
    /// Gets character portrait by name
    /// </summary>
    public Texture GetCharacterPortrait(string characterName)
    {
        Debug.Log($"[CharacterDataManager] Looking up portrait for: '{characterName}'");
        Debug.Log($"[CharacterDataManager] Available characters: {string.Join(", ", characterNames)}");
        
        int index = GetCharacterIndex(characterName);
        if (index >= 0 && index < characterPortraits.Count)
        {
            Texture portrait = characterPortraits[index];
            Debug.Log($"[CharacterDataManager] Found portrait at index {index}: {(portrait != null ? portrait.name : "NULL")}");
            return portrait;
        }
        
        Debug.LogError($"[CharacterDataManager] No portrait found for '{characterName}' (index: {index})");
        return null;
    }

    /// <summary>
    /// Gets character portrait by index
    /// </summary>
    public Texture GetCharacterPortrait(int index)
    {
        if (index >= 0 && index < characterPortraits.Count)
        {
            return characterPortraits[index];
        }
        return null;
    }

    /// <summary>
    /// Gets CharacterVoiceData by name
    /// </summary>
    public CharacterVoiceData GetCharacterVoiceData(string characterName)
    {
        if (characterNameToVoiceData.TryGetValue(characterName, out CharacterVoiceData voiceData))
        {
            return voiceData;
        }
        Debug.LogWarning($"[CharacterDataManager] No voice data for character '{characterName}'");
        return null;
    }

    /// <summary>
    /// Gets CharacterVoiceData by index
    /// </summary>
    public CharacterVoiceData GetCharacterVoiceData(int index)
    {
        if (index >= 0 && index < characterVoiceData.Count)
        {
            return characterVoiceData[index];
        }
        return null;
    }

    /// <summary>
    /// Gets total number of characters
    /// </summary>
    public int GetCharacterCount()
    {
        return characterNames.Count;
    }

    /// <summary>
    /// Gets list of all character names except the specified one
    /// (Useful for opponent selection)
    /// </summary>
    public List<string> GetCharacterNamesExcluding(string excludeName)
    {
        return characterNames.Where(name => name != excludeName).ToList();
    }

    /// <summary>
    /// Gets list of all character indices except the specified one
    /// </summary>
    public List<int> GetCharacterIndicesExcluding(int excludeIndex)
    {
        List<int> indices = new List<int>();
        for (int i = 0; i < characterNames.Count; i++)
        {
            if (i != excludeIndex)
            {
                indices.Add(i);
            }
        }
        return indices;
    }

    /// <summary>
    /// Validates that all data is loaded correctly
    /// </summary>
    public bool IsDataValid()
    {
        return characterNames.Count > 0 && 
               characterPrefabs.Count == characterNames.Count &&
               characterPortraits.Count == characterNames.Count &&
               characterVoiceData.Count == characterNames.Count;
    }
}
