using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Displays opponent announcement at the start of a computer battle.
/// Shows "[Character Name] challenges you!" with fade in/out effect.
/// </summary>
public class OpponentAnnouncement : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Text to display the opponent's name and challenge message")]
    public TextMeshProUGUI announcementText;
    
    [Tooltip("Canvas group for fading effect")]
    public CanvasGroup canvasGroup;
    
    [Header("Timing")]
    [Tooltip("How long the announcement stays on screen")]
    public float displayDuration = 3f;
    
    [Tooltip("Fade in duration")]
    public float fadeInDuration = 0.5f;
    
    [Tooltip("Fade out duration")]
    public float fadeOutDuration = 0.5f;
    
    [Header("Audio")]
    [Tooltip("Sound effect when announcement appears")]
    public AudioClip announcementSound;
    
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
        
        // Delay announcement to ensure opponent is properly set
        StartCoroutine(DelayedAnnouncement());
    }
    
    /// <summary>
    /// Waits a frame to ensure opponent is set before showing announcement
    /// </summary>
    private IEnumerator DelayedAnnouncement()
    {
        // Wait for end of frame to ensure all Start() methods have run
        yield return new WaitForEndOfFrame();
        
        // Check if we're in single-player mode
        bool isSinglePlayer = PlayerPrefs.GetInt("IsSinglePlayer", 0) == 1;
        
        if (isSinglePlayer && ComputerOpponentCharacter.Instance != null)
        {
            string opponentName = ComputerOpponentCharacter.Instance.GetOpponentCharacterName();
            Debug.Log($"[OpponentAnnouncement] Got opponent name: '{opponentName}'");
            
            if (!string.IsNullOrEmpty(opponentName))
            {
                ShowAnnouncement(opponentName);
            }
            else
            {
                Debug.LogWarning("[OpponentAnnouncement] Opponent name is empty!");
                gameObject.SetActive(false);
            }
        }
        else
        {
            // Not single-player or opponent not set, hide announcement
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
            gameObject.SetActive(false);
        }
    }
    
    /// <summary>
    /// Shows the opponent announcement with fade effect
    /// </summary>
    public void ShowAnnouncement(string opponentName)
    {
        if (announcementText != null)
        {
            announcementText.text = $"{opponentName} challenges you!";
        }
        
        // Play announcement sound
        if (announcementSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(announcementSound);
        }
        
        // Start fade sequence
        StartCoroutine(FadeSequence());
        
        Debug.Log($"[OpponentAnnouncement] Showing: {opponentName} challenges you!");
    }
    
    /// <summary>
    /// Fades in, waits, then fades out the announcement
    /// </summary>
    private IEnumerator FadeSequence()
    {
        if (canvasGroup == null)
        {
            Debug.LogWarning("[OpponentAnnouncement] CanvasGroup not assigned!");
            yield break;
        }
        
        // Start fully transparent
        canvasGroup.alpha = 0f;
        
        // Fade in
        float elapsedTime = 0f;
        while (elapsedTime < fadeInDuration)
        {
            elapsedTime += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(elapsedTime / fadeInDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
        
        // Wait
        yield return new WaitForSeconds(displayDuration);
        
        // Fade out
        elapsedTime = 0f;
        while (elapsedTime < fadeOutDuration)
        {
            elapsedTime += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(1f - (elapsedTime / fadeOutDuration));
            yield return null;
        }
        canvasGroup.alpha = 0f;
        
        // Disable the announcement after fading out
        gameObject.SetActive(false);
        
        Debug.Log("[OpponentAnnouncement] Announcement complete");
    }
}
