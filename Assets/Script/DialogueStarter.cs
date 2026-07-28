using System.Collections;
using System.Collections.Generic; // Required for List
using UnityEngine;
using UnityEngine.EventSystems;

public class DialogueStarter : MonoBehaviour
{
    // The dialogue lines you want to display
    public Camera mainCamera;
    
    [Header("Blocking UI")]
    [Tooltip("Reference to CharacterSelectCanvas - disables tutorial clicks while active")]
    public GameObject characterSelectCanvas;
    
    [Header("Tutorial Audio")]
    public AudioClip turnAudio;
    public AudioClip piecesAudio;
    public AudioClip rulesAudio;
    
    private AudioSource tutorialAudioSource;
    public List<string> rules = new List<string>()
    {
        "The goal is to align four pieces in a row (horizontal, vertical, or diagonal) or a 2x2 box that share at least one common attribute.",
        "The game ends in a draw if all 16 pieces are placed on the board without anyone achieving a four-in-a-row or box."
    };

    public List<string> pieces = new List<string>()
    {
        "There are 16 unique pieces, each defined by four attributes: Color (Light/Dark), Height (Tall/Short), Shape (Round/Square), and Top (Hollow/Solid).",
        "A win is triggered by any shared feature—for example, four pieces that are all 'Short' or all 'Hollow' in a valid formation."
    };

    public List<string> turn = new List<string>()
    {
        "Players alternate turns. On your turn, you must choose one of the remaining unplayed pieces and give it to your opponent.",
        "Your opponent then places that specific piece onto any empty square on the board.",
        "The roles then reverse: your opponent chooses a piece for you to place."
    };

    void Awake()
    {
        // Get or add AudioSource component for tutorial audio
        tutorialAudioSource = GetComponent<AudioSource>();
        if (tutorialAudioSource == null)
        {
            tutorialAudioSource = gameObject.AddComponent<AudioSource>();
        }
        tutorialAudioSource.playOnAwake = false;
        tutorialAudioSource.loop = false;
    }
    
    /// <summary>
    /// Stops any currently playing tutorial audio and plays the new clip
    /// </summary>
    private void PlayTutorialAudio(AudioClip clip)
    {
        if (tutorialAudioSource == null) return;
        
        // Stop any currently playing audio
        if (tutorialAudioSource.isPlaying)
        {
            tutorialAudioSource.Stop();
        }
        
        // Play new clip if provided
        if (clip != null)
        {
            tutorialAudioSource.clip = clip;
            tutorialAudioSource.Play();
            Debug.Log($"[DialogueStarter] Playing tutorial audio: {clip.name}");
        }
    }
    
    /// <summary>
    /// Stops any currently playing tutorial audio
    /// </summary>
    private void StopTutorialAudio()
    {
        if (tutorialAudioSource != null && tutorialAudioSource.isPlaying)
        {
            tutorialAudioSource.Stop();
            Debug.Log("[DialogueStarter] Stopped tutorial audio");
        }
    }

    void Update()
    {
        // Press the 'Space'  key to start the dialogue
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (GameManager.Instance != null && GameManager.Instance.dialogueIsReady)
            {
                Debug.Log("DialogueManager: GameManager is ready. Processing dialogue input.");
            }
            if (DialogueManager.Instance != null)
            {
                // Start the dialogue with the provided conversation
                //// DialogueManager.Instance.StartDialogue(conversation);
                /////
            }
            else
            {
                Debug.LogError("DialogueManager instance not found! Is the _DialogueManager GameObject in the scene?");
            }
        }
        if (Input.GetMouseButtonDown(0)){
            // First priority: Let UI handle UI clicks
            bool isOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool charSelectActive = characterSelectCanvas != null && characterSelectCanvas.activeSelf;
            
            // Log what UI element is being detected
            GameObject clickedUIObject = null;
            string uiPath = null;
            if (EventSystem.current != null)
            {
                var pointerData = new PointerEventData(EventSystem.current)
                {
                    position = Input.mousePosition
                };
                var results = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointerData, results);
                
                if (results.Count > 0)
                {
                    clickedUIObject = results[0].gameObject;
                    Debug.Log($"[DialogueStarter] UI Raycast hit: {clickedUIObject.name} (Layer: {LayerMask.LayerToName(clickedUIObject.layer)})");
                    
                    // Log full hierarchy path
                    uiPath = clickedUIObject.name;
                    Transform parent = clickedUIObject.transform.parent;
                    while (parent != null)
                    {
                        uiPath = parent.name + "/" + uiPath;
                        parent = parent.parent;
                    }
                    Debug.Log($"[DialogueStarter] Full UI path: {uiPath}");
                }
            }
            
            Debug.Log($"[DialogueStarter] Click detected - OverUI: {isOverUI}, CharSelectActive: {charSelectActive}, ClickedObject: {(clickedUIObject != null ? clickedUIObject.name : "None")}");
            
            if (isOverUI)
            {
                // If the UI element clicked is actually part of a MenuObject (e.g. QuickPlay text moved into MenuObject),
                // treat it as a menu object click and forward to GameManager's quickplay handling.
                string clickedLayerName = clickedUIObject != null ? LayerMask.LayerToName(clickedUIObject.layer) : "";
                bool isMenuObjectUI = clickedLayerName == "MenuObject" || (uiPath != null && uiPath.Contains("QuickPlay"));
                if (isMenuObjectUI)
                {
                    Debug.Log("[DialogueStarter] UI click on MenuObject detected - forwarding to GameManager QuickJoin");
                    if (GameManager.Instance != null)
                    {
                        if (GameManager.Instance.quickPlaySignText != null)
                            GameManager.Instance.quickPlaySignText.text = "Searching";
                        GameManager.Instance.QuickJoinButton();
                    }
                    return;
                }

                Debug.Log("[DialogueStarter] Mouse over UI - letting UI system handle it");
                return; // Let UI handle this click
            }
            
            // Now check if we should block 3D raycasts
            if (charSelectActive)
            {
                Debug.Log("[DialogueStarter] Character selection active - blocking 3D raycasts");
                return; // Block 3D menu interaction
            }
            
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 1000f);
            foreach (var h in hits)
            {
                Debug.Log("Hit object: " + h.collider.gameObject.name + " on layer " + LayerMask.LayerToName(h.collider.gameObject.layer));
            }
                        // --- Increased Debug Draw Ray Length ---
            float debugRayLength = 1000f; // Significantly increased length
            RaycastHit hit;

            // --- Increased Raycast Distance and Added Layer Mask ---
            float raycastDistance = Mathf.Infinity; // Casts infinitely, or use a very large number like 1000f
            if (Physics.Raycast(ray, out hit, raycastDistance, LayerMask.GetMask("MenuHelp"))) // USE THE LAYER MASK!
            {
                Debug.Log("Hit: " + hit.collider.gameObject.name + " on layer " + LayerMask.LayerToName(hit.collider.gameObject.layer));

                // Play menu click sound for any MenuHelp click
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayMenuClickSound();
                }

                string objName = hit.collider.gameObject.name;
                if (objName == "turn")
                {
                    PlayTutorialAudio(turnAudio);
                    DialogueManager.Instance.StartDialogue(turn);
                }
                else if (objName == "pieces")
                {
                    PlayTutorialAudio(piecesAudio);
                    // ConnectButton();
                    DialogueManager.Instance.StartDialogue(pieces);
                    // cameraAnimator.SetBool("CameraZoom", true);
                }
                else if (objName == "rules")
                {
                    PlayTutorialAudio(rulesAudio);
                    DialogueManager.Instance.StartDialogue(rules);
                }
                else if (objName == "back")
                {
                    // Stop tutorial audio when exiting
                    StopTutorialAudio();
                    
                    // Hide dialogue box first
                    if (DialogueManager.Instance != null)
                    {
                        DialogueManager.Instance.HideDialogue();
                    }
                    
                    // Go back to starting menu
                    if (GameManager.Instance != null)
                    {
                        Debug.Log("[DialogueStarter] Back button clicked - returning to main menu");
                        GameManager.Instance.BackButton();
                    }
                    else
                    {
                        Debug.LogError("[DialogueStarter] GameManager instance not found!");
                    }
                }
            }
            else
            {
                Debug.Log("Raycast did not hit any object in the 'MenuObject' layer.");
            }
            // Check if the DialogueManager instance exists before trying to use it

        }
    }
}