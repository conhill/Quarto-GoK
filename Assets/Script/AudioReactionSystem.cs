using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

/// <summary>
/// Manages networked audio reactions using character-specific voices.
/// Each player's reactions use their selected character's voice lines.
/// </summary>
public class AudioReactionSystem : NetworkBehaviour
{
    public static AudioReactionSystem Instance { get; private set; }

    [Header("Character Voice Data")]
    [Tooltip("All available character voice data assets (create via Create > Quarto > Character Voice Data)")]
    public List<CharacterVoiceData> characterVoices = new List<CharacterVoiceData>();

    [Header("Audio Settings")]
    [Tooltip("Volume for reaction sounds (0-1)")]
    [Range(0f, 1f)]
    public float reactionVolume = 0.8f;
    
    [Tooltip("Cooldown between reactions in seconds")]
    public float reactionCooldown = 2f;
    
    private AudioSource reactionAudioSource;
    private float lastReactionTime = 0f;
    private Dictionary<string, CharacterVoiceData> voiceDataLookup;

    void Awake()
    {
        // Singleton pattern with DontDestroyOnLoad
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        // Create audio source for playing reactions
        reactionAudioSource = gameObject.AddComponent<AudioSource>();
        reactionAudioSource.playOnAwake = false;
        reactionAudioSource.volume = reactionVolume;
        reactionAudioSource.spatialBlend = 0f; // 2D sound
        
        // Build lookup dictionary for fast character voice retrieval
        voiceDataLookup = new Dictionary<string, CharacterVoiceData>();
        foreach (var voiceData in characterVoices)
        {
            if (voiceData != null && !string.IsNullOrEmpty(voiceData.characterName))
            {
                voiceDataLookup[voiceData.characterName] = voiceData;
                Debug.Log($"[AudioReactionSystem] Loaded voice data for: {voiceData.characterName}");
                
                // Validate the voice data
                if (!voiceData.IsValid())
                {
                    Debug.LogWarning($"[AudioReactionSystem] {voiceData.characterName} has incomplete voice data!");
                }
            }
        }
    }

    /// <summary>
    /// Called when a player clicks a reaction button.
    /// Uses the player's selected character voice and sends to both players.
    /// </summary>
    /// <param name="characterName">The character whose voice to use</param>
    /// <param name="categoryIndex">0, 1, or 2 for the three categories</param>
    public void PlayReaction(string characterName, int categoryIndex)
    {
        // Check cooldown
        if (Time.time - lastReactionTime < reactionCooldown)
        {
            Debug.Log($"[AudioReactionSystem] Cooldown active. Wait {reactionCooldown - (Time.time - lastReactionTime):F1}s");
            return;
        }
        
        // Validate category
        if (categoryIndex < 0 || categoryIndex > 2)
        {
            Debug.LogError($"[AudioReactionSystem] Invalid category index: {categoryIndex}");
            return;
        }
        
        // Get character voice data
        if (!voiceDataLookup.TryGetValue(characterName, out CharacterVoiceData voiceData))
        {
            Debug.LogError($"[AudioReactionSystem] No voice data found for character: {characterName}");
            return;
        }
        
        // Get the appropriate reaction line list for this character
        List<CharacterVoiceData.ReactionLine> reactionList = voiceData.GetReactionListForCategory(categoryIndex);
        if (reactionList == null || reactionList.Count == 0)
        {
            Debug.LogWarning($"[AudioReactionSystem] No reaction lines assigned for {characterName} category {categoryIndex}");
            return;
        }
        // Pick random reaction from category
        int randomIndex = Random.Range(0, reactionList.Count);
        Debug.Log($"[AudioReactionSystem] {characterName} playing reaction - Category: {categoryIndex}, Clip: {randomIndex + 1}/{reactionList.Count}");
        // Check if we're in a networked session
        if (IsClient && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            Debug.Log($"[AudioReactionSystem] Sending reaction via network (IsClient: {IsClient}, IsServer: {IsServer})");
            ulong senderId = NetworkManager.Singleton.LocalClientId;
            PlayReactionServerRpc(characterName, categoryIndex, randomIndex, senderId);
        }
        else
        {
            // Play locally for testing/single-player
            Debug.Log("[AudioReactionSystem] Playing locally (not in networked session)");
            PlayAudioLocally(characterName, categoryIndex, randomIndex);
        }

        lastReactionTime = Time.time;
    }

    /// <summary>
    /// Server receives reaction request and broadcasts to all clients
    /// </summary>
    [ServerRpc(RequireOwnership = false)]
    private void PlayReactionServerRpc(string characterName, int categoryIndex, int clipIndex, ulong senderId, ServerRpcParams rpcParams = default)
    {
        Debug.Log($"[AudioReactionSystem] Server received reaction: {characterName}, Category {categoryIndex}, Clip {clipIndex}, SenderId: {senderId}");
        // Broadcast to all clients with character info and senderId
        PlayReactionClientRpc(characterName, categoryIndex, clipIndex, senderId);
    }

    /// <summary>
    /// All clients receive and play the reaction audio using the specified character's voice
    /// </summary>
    [ClientRpc]
    private void PlayReactionClientRpc(string characterName, int categoryIndex, int clipIndex, ulong senderId)
    {
        Debug.Log($"[AudioReactionSystem] ClientRpc received - Character: {characterName}, Category: {categoryIndex}, Clip: {clipIndex + 1}, SenderId: {senderId}");
        // Only play/show if this is NOT the local player
        if (NetworkManager.Singleton != null && senderId == NetworkManager.Singleton.LocalClientId)
        {
            Debug.Log("[AudioReactionSystem] Skipping local reaction (not showing own reaction in multiplayer)");
            return;
        }
        PlayAudioLocally(characterName, categoryIndex, clipIndex);
    }

    /// <summary>
    /// Plays audio locally (used by both networked and non-networked playback)
    /// </summary>
    private void PlayAudioLocally(string characterName, int categoryIndex, int clipIndex)
    {
        // Get character voice data
        if (!voiceDataLookup.TryGetValue(characterName, out CharacterVoiceData voiceData))
        {
            Debug.LogError($"[AudioReactionSystem] No voice data found for character: {characterName}");
            return;
        }
        
        List<CharacterVoiceData.ReactionLine> reactionList = voiceData.GetReactionListForCategory(categoryIndex);
        if (reactionList == null || clipIndex < 0 || clipIndex >= reactionList.Count)
        {
            Debug.LogError($"[AudioReactionSystem] Invalid reaction index {clipIndex} for {characterName} category {categoryIndex} (list has {reactionList?.Count ?? 0} reactions)");
            return;
        }
        var reaction = reactionList[clipIndex];
        if (reaction == null || reaction.audioClip == null)
        {
            Debug.LogError($"[AudioReactionSystem] Reaction or audioClip at index {clipIndex} is null for {characterName} category {categoryIndex}");
            return;
        }
        if (reactionAudioSource == null)
        {
            Debug.LogError("[AudioReactionSystem] AudioSource is null! Cannot play audio.");
            return;
        }
        // Temporarily reduce battle music volume during reaction
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.TemporarilyReduceMusicVolume(0.4f, reaction.audioClip.length);
        }
        Debug.Log($"[AudioReactionSystem] Playing {characterName}'s clip: {reaction.audioClip.name} (Volume: 1.5x, Clip Length: {reaction.audioClip.length}s)");
        reactionAudioSource.PlayOneShot(reaction.audioClip, 1.5f); // Play at 150% volume to overcome battle music
    }

    /// <summary>
    /// Gets the voice data for a specific character
    /// </summary>
    public CharacterVoiceData GetVoiceDataForCharacter(string characterName)
    {
        if (voiceDataLookup.TryGetValue(characterName, out CharacterVoiceData voiceData))
        {
            return voiceData;
        }
        
        Debug.LogWarning($"[AudioReactionSystem] No voice data found for: {characterName}");
        return null;
    }

    /// <summary>
    /// Checks if a reaction can be played (cooldown check)
    /// </summary>
    public bool CanPlayReaction()
    {
        return Time.time - lastReactionTime >= reactionCooldown;
    }

    /// <summary>
    /// Gets remaining cooldown time
    /// </summary>
    public float GetRemainingCooldown()
    {
        float remaining = reactionCooldown - (Time.time - lastReactionTime);
        return Mathf.Max(0f, remaining);
    }
}
