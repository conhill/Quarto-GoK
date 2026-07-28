using System;
using System.Collections; // Required for Coroutines
using System.Collections.Generic; // Required for List and Queue
using UnityEngine; // Required for MonoBehaviour, GameObject, etc.
using UnityEngine.UI; // Required for RawImage
using TMPro; // Required for TextMeshProUGUI
// No EventSystems yet, as we're focusing on core logic.

public class DialogueManager : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // 1. SINGLETON PATTERN: Ensures only one instance of DialogueManager exists
    // -------------------------------------------------------------------------
    public static DialogueManager Instance { get; private set; }

    // -------------------------------------------------------------------------
    // 2. DIALOGUE STATE & DATA
    // -------------------------------------------------------------------------
    private Queue<string> currentDialogueLines; // Stores lines for the current conversation
    private bool dialogueIsPlaying = false;    // Tracks if dialogue is currently active

    public bool dialogueIsReady = false;

    // Optional: A placeholder for the current speaker's name or other metadata
    private string currentSpeakerName = "Narrator";

    // Speed at which characters appear during typing animation (fixed value, not screen-size dependent)
    [SerializeField] private float typingSpeed = 0.015f;

    [SerializeField] private TextMeshProUGUI dialogueText;

    [SerializeField] private AudioClip[] dialogueTypingSoundClips;
    
    [SerializeField] private bool stopAudioSource;

    private AudioSource audioSource; // AudioSource for playing typing sounds

    // Reference to the Coroutine that displays the line character by character
    private Coroutine displayLineCoroutine;

    [SerializeField] private int typingSoundFrequencyLevel = 2;
    [Range(1, 5)]
    [SerializeField] private float typingSoundMinPitch = 1.3f;
    // [Range(-3, 3)]
    [SerializeField] private float typingSoundMaxPitch = 1.6f;
    // [Range(-3, 3)]
    
    // Reference to the dialog box GameObject and UI images
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private RawImage dialogueImage1; // First raw image
    [SerializeField] private RawImage dialogueImage2; // Second raw image

    // -------------------------------------------------------------------------
    // 3. UNITY LIFECYCLE METHODS
    // -------------------------------------------------------------------------

    // Awake is called when the script instance is being loaded.
    // This is the ideal place to set up the Singleton instance.
    private void Awake()
    {
        // If an instance already exists and it's not THIS instance,
        // destroy this duplicate GameObject.
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("DialogueManager: Duplicate instance found! Destroying this GameObject.");
            Destroy(gameObject);
        }
        else
        {
            // If no instance exists, or if this is the first one, set it as the instance.
            Instance = this;
            // Prevent this GameObject from being destroyed when loading new scenes.
            DontDestroyOnLoad(gameObject);
            Debug.Log("DialogueManager: Singleton initialized. Ready to manage dialogue.");
        }

        // Initialize the dialogue line queue
        currentDialogueLines = new Queue<string>();

        audioSource = this.gameObject.AddComponent<AudioSource>();
    }

    private void OnDestroy()
    {
        // Stop all coroutines
        StopAllCoroutines();
        
        // Destroy dynamically created AudioSource
        if (audioSource != null)
        {
            audioSource.Stop();
            Destroy(audioSource);
            audioSource = null;
        }
        
        // Clear dialogue queue
        if (currentDialogueLines != null)
        {
            currentDialogueLines.Clear();
            currentDialogueLines = null;
        }
        
        // Clear singleton reference
        if (Instance == this)
        {
            Instance = null;
        }
        
        Debug.Log("[DialogueManager] Cleaned up dialogue system");
    }

    // Start is called once before the first frame update.
    private void Start()
    {
        // Initially, dialogue is not playing, and UI is hidden
        dialogueIsPlaying = false;

        // Hide the dialogue panel and images initially
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (dialogueImage1 != null) dialogueImage1.gameObject.SetActive(false);
        if (dialogueImage2 != null) dialogueImage2.gameObject.SetActive(false);
        // if (continueIcon != null) continueIcon.SetActive(false);
        if (dialogueText != null) dialogueText.text = "";
        // if (displayNameText != null) displayNameText.text = "";
    }

    // Update is called once per frame.
    private void Update()
    {
        // If dialogue is not playing, no need to process input or advance lines.
        if (!dialogueIsPlaying)
        {
            return;
        }
        Debug.Log("DialogueManager: Update called while dialogue is playing.");
        Debug.Log(GameManager.Instance != null ? "DialogueManager: GameManager is not null." : "DialogueManager: GameManager is null.");
        Debug.Log(GameManager.Instance.dialogueIsReady ? "DialogueManager: GameManager dialogueIsReady is true." : "DialogueManager: GameManager dialogueIsReady is false.");
        if (GameManager.Instance != null && GameManager.Instance.dialogueIsReady)
        {
            Debug.Log("DialogueManager: GameManager is ready. Processing dialogue input.");
        }
        // GameManager.Instance.SetGameState(GameManager.GameState.Dialogue);
        // --- CONCEPTUAL INPUT FOR CONTINUING DIALOGUE (IMPLEMENTATION LATER) ---
        // For now, we'll just log. Later, replace with actual input checks (e.g., mouse click, key press).
        if (Input.GetMouseButtonDown(0)) // Using a simple left-click for demonstration
        {
            // IMPORTANT: In a real game, you'd check if the mouse is over UI before continuing dialogue.
            // Example: if (EventSystem.current != null && !EventSystem.current.IsPointerOverGameObject())

            Debug.Log("DialogueManager: Input detected. Attempting to continue dialogue.");
            ContinueDialogue();
        }
    }

    // -------------------------------------------------------------------------
    // 4. CORE DIALOGUE FLOW METHODS
    // -------------------------------------------------------------------------

    /// <summary>
    /// Call this method from another script to start a dialogue sequence.
    /// </summary>
    /// <param name="dialogueLines">A List of strings, where each string is a line of dialogue.</param>
    public void StartDialogue(List<string> dialogueLines)
    {
        if (dialogueLines == null || dialogueLines.Count == 0)
        {
            Debug.LogWarning("DialogueManager: Attempted to start dialogue with no lines provided.");
            return;
        }

        // Clear any old dialogue lines and enqueue the new ones.
        currentDialogueLines.Clear();
        foreach (string line in dialogueLines)
        {
            currentDialogueLines.Enqueue(line);
        }

        dialogueIsPlaying = true;
        Debug.Log("DialogueManager: Dialogue mode entered.");

        // DON'T show the dialogue panel yet - wait until user actually starts displaying text
        // The panel will be shown in ContinueDialogue when text starts displaying
        
        // Display the first line of dialogue
        ContinueDialogue();
    }

    // Advances to the next line of dialogue or ends the dialogue.
    private void ContinueDialogue()
    {
        Debug.Log(currentDialogueLines.Count + " lines remaining in current dialogue.");
        if (currentDialogueLines.Count > 0)
        {
            // Show the dialogue panel and images when text is about to display
            if (dialoguePanel != null && !dialoguePanel.activeSelf) 
            {
                dialoguePanel.SetActive(true);
                Debug.Log("DialogueManager: Dialogue panel shown.");
            }
            if (dialogueImage1 != null && !dialogueImage1.gameObject.activeSelf) 
            {
                dialogueImage1.gameObject.SetActive(true);
            }
            if (dialogueImage2 != null && !dialogueImage2.gameObject.activeSelf) 
            {
                dialogueImage2.gameObject.SetActive(true);
            }
            
            // Stop any ongoing typing animation if one is active (e.g., if user clicks to skip current line)
            if (displayLineCoroutine != null)
            {
                StopCoroutine(displayLineCoroutine);
            }

            string nextLine = currentDialogueLines.Dequeue();
            Debug.Log("DialogueManager: Full line for console: " + nextLine); // Log full line immediately to console

            // Start the character-by-character display coroutine
            Debug.Log("next line:" + nextLine);
            displayLineCoroutine = StartCoroutine(TypeLine(nextLine));

            // --- CONCEPTUAL UI UPDATES (IMPLEMENTATION LATER) ---
            // Update speaker name if parsed from tags (HandleTags method needed)
            // Play typing sound (PlayDialogueSound method needed)
            // Show/hide continue icon
        }
        else
        {
            // No more lines, exit dialogue mode.
            EndDialogue();
        }
    }

    // Coroutine to display dialogue text immediately (no typing animation)
    private IEnumerator TypeLine(string line)
    {
        // Display the full text immediately
        if (dialogueText != null)
        {
            dialogueText.text = line;
            dialogueText.maxVisibleCharacters = line.Length; // Show all characters immediately
        }

        // Play a single sound when dialogue starts
        if (dialogueTypingSoundClips != null && dialogueTypingSoundClips.Length > 0 && audioSource != null)
        {
            int randomIndex = UnityEngine.Random.Range(0, dialogueTypingSoundClips.Length);
            AudioClip dialogueTypingSoundClip = dialogueTypingSoundClips[randomIndex];
            audioSource.pitch = UnityEngine.Random.Range(typingSoundMinPitch, typingSoundMaxPitch);
            audioSource.PlayOneShot(dialogueTypingSoundClip);
        }

        Debug.Log("DialogueManager: Full line displayed immediately: " + line);
        
        yield return null; // End coroutine immediately
    }


    // Ends the current dialogue sequence.
    private void EndDialogue()
    {
        dialogueIsPlaying = false;
        Debug.Log("DialogueManager: Dialogue mode exited.");

        // Hide the dialogue panel and images when dialogue ends
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (dialogueImage1 != null) dialogueImage1.gameObject.SetActive(false);
        if (dialogueImage2 != null) dialogueImage2.gameObject.SetActive(false);
        if (dialogueText != null) dialogueText.text = "";
        // if (displayNameText != null) displayNameText.text = "";
    }

    // Public method to force hide the dialogue box (e.g., when Back button is clicked)
    public void HideDialogue()
    {
        // Stop any ongoing typing animation
        if (displayLineCoroutine != null)
        {
            StopCoroutine(displayLineCoroutine);
            displayLineCoroutine = null;
        }

        // Clear the dialogue queue
        if (currentDialogueLines != null)
        {
            currentDialogueLines.Clear();
        }

        // End the dialogue
        EndDialogue();
        
        Debug.Log("DialogueManager: Dialogue forcefully hidden.");
    }

    private void PlayDialogueSound(int currentDisplayedCharacterCount, char currentCharacter)
    {
        if (currentDisplayedCharacterCount % typingSoundFrequencyLevel == 0)
        {
            // Play a typing sound at half volume
            if (stopAudioSource)
            {
                audioSource.Stop();
            }

            int randomIndex = UnityEngine.Random.Range(0, dialogueTypingSoundClips.Length);
            AudioClip dialogueTypingSoundClip = dialogueTypingSoundClips[randomIndex];
            if (audioSource != null && dialogueTypingSoundClip != null)
            {
                audioSource.pitch = UnityEngine.Random.Range(typingSoundMinPitch, typingSoundMaxPitch);
                audioSource.PlayOneShot(dialogueTypingSoundClip);
            }
        }
    }

    // -------------------------------------------------------------------------
    // 5. PLACEHOLDERS FOR FUTURE FUNCTIONALITY (UI, Audio, Choices, Tags)
    // -------------------------------------------------------------------------

    // This section would be uncommented and expanded once UI and audio are added.

    /*
    [Header("UI References (Assign in Inspector)")]
    [SerializeField] private GameObject continueIcon;
    [SerializeField] private TextMeshProUGUI displayNameText;
    [SerializeField] private Animator portraitAnimator;
    private Animator layoutAnimator; // Get this from dialoguePanel in Awake/Start

    [Header("Choice UI References (Assign in Inspector)")]
    [SerializeField] private GameObject[] choices; // UI Buttons for choices
    private TextMeshProUGUI[] choicesText; // Text components for choices

    [Header("Audio References (Assign in Inspector)")]
    [SerializeField] private AudioClip[] typingSoundClips;
    [SerializeField] private int typingSoundFrequencyLevel = 2;
    [SerializeField] private float typingSoundMinPitch = 0.8f;
    [SerializeField] private float typingSoundMaxPitch = 1.2f;
    [SerializeField] private bool makeTypingSoundPredictable = false;
    private AudioSource audioSource;


    // --- Methods that would be uncommented/added later ---

    private void PlayDialogueSound(int currentDisplayedCharacterCount, char currentCharacter) { ... }
    // private void HideChoices() { ... }
    // private void DisplayChoices(List<string> choicesToDisplay) { ... }
    // public void MakeChoice(int choiceIndex) { ... } // Called by UI Buttons
    // private string HandleTags(string line) { ... }
    */
}
