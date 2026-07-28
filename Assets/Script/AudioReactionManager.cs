using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages audio reactions during gameplay
/// Plays random voice lines for thinking, placing, reacting, and winning
/// </summary>
public class AudioReactionManager : MonoBehaviour
{
    public static AudioReactionManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource reactionAudioSource;

    [Header("Think Sounds (Opponent selecting piece)")]
    public AudioClip think1;
    public AudioClip think2;
    public AudioClip think3;
    public AudioClip think4;
    public AudioClip think5;

    [Header("Intense Sounds (Opponent placing piece)")]
    public AudioClip intense1;
    public AudioClip intense2;
    public AudioClip intense3;
    public AudioClip intense4;
    public AudioClip intense5;

    [Header("React Sounds (Player places piece)")]
    public AudioClip react1;
    public AudioClip react2;
    public AudioClip react3;
    public AudioClip react4;
    public AudioClip react5;

    [Header("Win Sounds (Victory)")]
    public AudioClip win1;
    public AudioClip win2;
    public AudioClip win3;
    public AudioClip win4;
    public AudioClip win5;

    private List<AudioClip> thinkSounds;
    private List<AudioClip> intenseSounds;
    private List<AudioClip> reactSounds;
    private List<AudioClip> winSounds;

    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Create audio source if not assigned
        if (reactionAudioSource == null)
        {
            reactionAudioSource = gameObject.AddComponent<AudioSource>();
            reactionAudioSource.playOnAwake = false;
            reactionAudioSource.volume = 0.7f;
        }
    }

    private void OnDestroy()
    {
        // Clean up lists
        if (thinkSounds != null)
        {
            thinkSounds.Clear();
            thinkSounds = null;
        }
        if (intenseSounds != null)
        {
            intenseSounds.Clear();
            intenseSounds = null;
        }
        if (reactSounds != null)
        {
            reactSounds.Clear();
            reactSounds = null;
        }
        if (winSounds != null)
        {
            winSounds.Clear();
            winSounds = null;
        }
        
        // Clear singleton reference
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        // Initialize sound lists
        thinkSounds = new List<AudioClip> { think1, think2, think3, think4, think5 };
        intenseSounds = new List<AudioClip> { intense1, intense2, intense3, intense4, intense5 };
        reactSounds = new List<AudioClip> { react1, react2, react3, react4, react5 };
        winSounds = new List<AudioClip> { win1, win2, win3, win4, win5 };

        // Remove null entries
        thinkSounds.RemoveAll(clip => clip == null);
        intenseSounds.RemoveAll(clip => clip == null);
        reactSounds.RemoveAll(clip => clip == null);
        winSounds.RemoveAll(clip => clip == null);
    }

    /// <summary>
    /// Play random "think" sound when opponent is selecting a piece
    /// </summary>
    public void PlayThinkSound()
    {
        PlayRandomSound(thinkSounds, "Think");
    }

    /// <summary>
    /// Play random "intense" sound when opponent is placing a piece
    /// </summary>
    public void PlayIntenseSound()
    {
        PlayRandomSound(intenseSounds, "Intense");
    }

    /// <summary>
    /// Play random "react" sound when player places a piece
    /// </summary>
    public void PlayReactSound()
    {
        PlayRandomSound(reactSounds, "React");
    }

    /// <summary>
    /// Play random "win" sound when someone wins
    /// </summary>
    public void PlayWinSound()
    {
        PlayRandomSound(winSounds, "Win");
    }

    /// <summary>
    /// Helper method to play a random sound from a list
    /// </summary>
    private void PlayRandomSound(List<AudioClip> soundList, string soundType)
    {
        if (soundList == null || soundList.Count == 0)
        {
            Debug.LogWarning($"[AudioReactionManager] No {soundType} sounds available!");
            return;
        }

        // If audio is already playing, skip this sound to avoid overlap
        if (reactionAudioSource != null && reactionAudioSource.isPlaying)
        {
            Debug.Log($"[AudioReactionManager] Skipping {soundType} sound - already playing {reactionAudioSource.clip?.name}");
            return;
        }

        // Pick a random sound
        int randomIndex = Random.Range(0, soundList.Count);
        AudioClip selectedClip = soundList[randomIndex];

        if (selectedClip != null && reactionAudioSource != null)
        {
            reactionAudioSource.PlayOneShot(selectedClip);
            Debug.Log($"[AudioReactionManager] Playing {soundType} sound: {selectedClip.name}");
        }
        else
        {
            Debug.LogWarning($"[AudioReactionManager] Could not play {soundType} sound!");
        }
    }

    /// <summary>
    /// Stop any currently playing reaction sound
    /// </summary>
    public void StopReactionSound()
    {
        if (reactionAudioSource != null && reactionAudioSource.isPlaying)
        {
            reactionAudioSource.Stop();
        }
    }
}
