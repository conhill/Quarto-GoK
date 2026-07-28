using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject that holds all voice lines for a specific character.
/// Create one asset per character in Unity (Right-click > Create > Character Voice Data)
/// </summary>
[CreateAssetMenu(fileName = "CharacterVoice_", menuName = "Quarto/Character Voice Data", order = 1)]
public class CharacterVoiceData : ScriptableObject
{
    [Header("Character Info")]
    [Tooltip("Must match the character name used in CharacterCarousel")]
    public string characterName;

    [Header("Reaction Image")]
    [Tooltip("Sprite or PNG to display in the reaction panel when this character speaks.")]
    public Sprite reactionImage;
    
    [System.Serializable]
    public class ReactionLine
    {
        public AudioClip audioClip;
        [TextArea]
        public string text;
    }

    [Header("Reaction Voice Lines (Any number per category)")]

    [Tooltip("Category 1: Positive reactions (Nice!, Good move!, etc.) - Add as many as you want")]
    public List<ReactionLine> category1Reactions = new List<ReactionLine>();

    [Tooltip("Category 2: Negative reactions (Oh no!, Oops!, etc.) - Add as many as you want")]
    public List<ReactionLine> category2Reactions = new List<ReactionLine>();

    [Tooltip("Category 3: Thinking reactions (Hmm..., Let me think..., etc.) - Add as many as you want")]
    public List<ReactionLine> category3Reactions = new List<ReactionLine>();
    
    /// <summary>
    /// Gets the reaction line list for a specific category index (0-2)
    /// </summary>
    public List<ReactionLine> GetReactionListForCategory(int categoryIndex)
    {
        switch (categoryIndex)
        {
            case 0: return category1Reactions;
            case 1: return category2Reactions;
            case 2: return category3Reactions;
            default:
                Debug.LogError($"[CharacterVoiceData] Invalid category index: {categoryIndex}");
                return new List<ReactionLine>();
        }
    }

    /// <summary>
    /// Gets a random reaction line (audio + text) for a category, or null if none exist.
    /// </summary>
    public ReactionLine GetRandomReactionLine(int categoryIndex)
    {
        var list = GetReactionListForCategory(categoryIndex);
        if (list.Count == 0) return null;
        return list[Random.Range(0, list.Count)];
    }
    
    /// <summary>
    /// Validates that all categories have at least 1 reaction line (any number is okay)
    /// </summary>
    public bool IsValid()
    {
        bool valid = category1Reactions.Count > 0 && 
                     category2Reactions.Count > 0 && 
                     category3Reactions.Count > 0;
        
        if (!valid)
        {
            Debug.LogWarning($"[CharacterVoiceData] {characterName} needs at least 1 reaction line per category! " +
                           $"Cat1: {category1Reactions.Count}, Cat2: {category2Reactions.Count}, Cat3: {category3Reactions.Count}");
        }
        else
        {
            Debug.Log($"[CharacterVoiceData] {characterName} voice data valid - " +
                     $"Cat1: {category1Reactions.Count} lines, Cat2: {category2Reactions.Count} lines, Cat3: {category3Reactions.Count} lines");
        }
        
        return valid;
    }
}
