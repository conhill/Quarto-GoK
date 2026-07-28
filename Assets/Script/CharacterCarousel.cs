using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages a carousel-style character selection where characters are displayed one at a time.
/// Players can navigate left/right through character prefabs and lock in their choice.
/// </summary>
public class CharacterCarousel : MonoBehaviour
{
    [Header("Character Data")]
    [Tooltip("List of character prefabs to display in the carousel")]
    public List<GameObject> characterPrefabs = new List<GameObject>();
    
    [Tooltip("Names corresponding to each character prefab (same order)")]
    public List<string> characterNames = new List<string>();
    
    [Tooltip("Position offsets (X,Y,Z) for each character (same order as characterPrefabs). X=left/right, Y=up/down, Z=forward/back.")]
    public List<Vector3> characterPositionOffsets = new List<Vector3>();
    
    [Tooltip("Full rotation (X,Y,Z) for each character (same order as characterPrefabs). Leave empty to use default rotation.")]
    public List<Vector3> characterRotations = new List<Vector3>();
    
    [Tooltip("Pivot corrections (X,Y,Z) for characters with off-center pivots. Offsets the visual model relative to the carousel position.")]
    public List<Vector3> characterPivotCorrections = new List<Vector3>();
    
    [Header("Objects to Hide During Selection")]
    [Tooltip("Game objects to hide during character selection (e.g., terrain, environment objects)")]
    public List<GameObject> objectsToHideDuringSelection = new List<GameObject>();
    
    [Header("Spawn Settings")]
    [Tooltip("Transform where the character prefab will be instantiated")]
    public Transform characterSpawnPoint;
    
    [Tooltip("Rotation to apply to spawned character")]
    public Vector3 characterRotation = new Vector3(0, 180, 0);
    
    [Tooltip("Scale to apply to spawned character")]
    public Vector3 characterScale = new Vector3(60, 60, 60); // Increased default scale
    
    [Tooltip("Layer to render characters on (set to a layer above UI)")]
    public string characterLayer = "Default";
    
    [Tooltip("Radius of the circular carousel")]
    public float carouselRadius = 200f;
    
    [Tooltip("Speed of carousel rotation")]
    public float rotationSpeed = 3f;
    
    [Tooltip("Brightness multiplier for inactive characters (0-1, where 1 is full brightness)")]
    [Range(0.1f, 1f)]
    public float inactiveCharacterBrightness = 0.4f;
    
    private int currentCharacterIndex = 0;
    private GameObject carouselContainer;
    private List<GameObject> characterInstances = new List<GameObject>();
    private Dictionary<Renderer, Dictionary<Material, Color>> originalColors = new Dictionary<Renderer, Dictionary<Material, Color>>();
    private float targetRotation = 0f;
    private bool isRotating = false;
    private AudioSource audioSource;
    // Input buffering for carousel navigation while rotating
    private Queue<int> inputQueue = new Queue<int>();
    public int maxQueuedInputs = 3;
    
    [Header("UI References")]
    public TMP_InputField playerNameInput;
    public TextMeshProUGUI characterNameText;
    public Button leftButton;
    public Button rightButton;
    public Button lockInButton;
    public GameObject carouselPanel;
    
    [Header("Lock-In Fade Effect")]
    [Tooltip("Duration of fade effect when character is locked in")]
    public float lockInFadeDuration = 0.5f;
    [Tooltip("UI elements to fade out during lock-in (buttons, text, etc.)")]
    public List<CanvasGroup> uiElementsToFade = new List<CanvasGroup>();
    
    [Header("Visual Feedback")]
    [Tooltip("Optional: Animator to play when switching characters")]
    public Animator transitionAnimator;
    public string switchAnimationTrigger = "Switch";
    
    [Header("Audio")]
    public AudioClip characterSwitchSound;
    
    [Tooltip("Lock-in sounds for each character (same order as characterPrefabs)")]
    public List<AudioClip> characterLockInSounds = new List<AudioClip>();

    void Start()
    {
        // Hide objects during character selection
        foreach (GameObject obj in objectsToHideDuringSelection)
        {
            if (obj != null)
            {
                obj.SetActive(false);
                Debug.Log($"[CharacterCarousel] Hidden {obj.name} during character selection");
            }
        }
        
        // Get or add audio source
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.volume = 1.0f; // Maximum volume for lock-in sounds
        
        // Validate setup
        if (characterPrefabs.Count == 0)
        {
            Debug.LogError("[CharacterCarousel] No character prefabs assigned!");
            return;
        }
        
        if (characterNames.Count != characterPrefabs.Count)
        {
            Debug.LogWarning($"[CharacterCarousel] Character names count ({characterNames.Count}) doesn't match prefabs count ({characterPrefabs.Count})");
        }
        
        if (characterSpawnPoint == null)
        {
            Debug.LogError("[CharacterCarousel] Character spawn point not assigned!");
            return;
        }
        
        // Setup button listeners
        if (leftButton != null)
        {
            leftButton.onClick.AddListener(OnLeftButtonClicked);
        }
        
        if (rightButton != null)
        {
            rightButton.onClick.AddListener(OnRightButtonClicked);
        }
        
        if (lockInButton != null)
        {
            lockInButton.onClick.AddListener(OnLockInButtonClicked);
            UpdateLockInButton();
        }
        
        // Setup name input listener
        if (playerNameInput != null)
        {
            playerNameInput.onValueChanged.AddListener(OnPlayerNameChanged);
            
            // Load saved name if exists
            if (PlayerProfile.Instance != null)
            {
                string savedName = PlayerProfile.Instance.GetPlayerName();
                if (!string.IsNullOrEmpty(savedName))
                {
                    playerNameInput.text = savedName;
                }
            }
            
            Debug.Log($"[CharacterCarousel] Name input listener added. Current text: '{playerNameInput.text}'");
        }
        else
        {
            Debug.LogWarning("[CharacterCarousel] Player name input not assigned!");
        }
        
        // Display initial character
        InitializeCarousel();
    }
    
    /// <summary>
    /// Initializes all characters in circular formation
    /// </summary>
    private void InitializeCarousel()
    {
        // Create container for all characters
        carouselContainer = new GameObject("CarouselContainer");
        carouselContainer.transform.SetParent(characterSpawnPoint, false);
        carouselContainer.transform.localPosition = Vector3.zero;
        
        // Calculate angle between each character
        float angleStep = 360f / characterPrefabs.Count;
        
        // Instantiate all characters in circular formation
        for (int i = 0; i < characterPrefabs.Count; i++)
        {
            GameObject prefab = characterPrefabs[i];
            if (prefab != null)
            {
                // Calculate position on circle (start at 180° so index 0 is in front)
                float angle = (i * angleStep) + 180f;
                float radians = angle * Mathf.Deg2Rad;
                
                // Get character-specific position offset (X,Y,Z)
                Vector3 positionOffset = i < characterPositionOffsets.Count ? characterPositionOffsets[i] : Vector3.zero;
                
                Vector3 localPosition = new Vector3(
                    (Mathf.Sin(radians) * carouselRadius) + positionOffset.x,
                    positionOffset.y,
                    (Mathf.Cos(radians) * carouselRadius) + positionOffset.z
                );
                
                // Check if this character needs pivot correction
                bool needsPivotCorrection = i < characterPivotCorrections.Count && characterPivotCorrections[i] != Vector3.zero;
                GameObject instance;
                
                if (needsPivotCorrection)
                {
                    // Create a wrapper/pivot object at the carousel position
                    GameObject pivotWrapper = new GameObject($"PivotWrapper_{prefab.name}");
                    pivotWrapper.transform.SetParent(carouselContainer.transform);
                    pivotWrapper.transform.localPosition = localPosition;
                    
                    // Instantiate the character as a child of the wrapper
                    instance = Instantiate(prefab, pivotWrapper.transform);
                    
                    // Apply pivot correction to offset the visual model
                    instance.transform.localPosition = characterPivotCorrections[i];
                    
                    // Apply rotation to the wrapper (so it rotates around the correct pivot)
                    if (i < characterRotations.Count && characterRotations[i] != Vector3.zero)
                    {
                        pivotWrapper.transform.localRotation = Quaternion.Euler(characterRotations[i]);
                    }
                    else
                    {
                        pivotWrapper.transform.localRotation = Quaternion.Euler(
                            characterRotation.x, 
                            angle, 
                            characterRotation.z
                        );
                    }
                    
                    // Use the wrapper as the instance for the rest of the setup
                    characterInstances.Add(pivotWrapper);
                    
                    Debug.Log($"[CharacterCarousel] Created pivot wrapper for {prefab.name} with correction {characterPivotCorrections[i]}");
                }
                else
                {
                    // Normal instantiation without pivot correction
                    instance = Instantiate(prefab, carouselContainer.transform);
                    instance.transform.localPosition = localPosition;
                    
                    // Apply character-specific rotation if provided, otherwise use default rotation
                    if (i < characterRotations.Count && characterRotations[i] != Vector3.zero)
                    {
                        // Use custom rotation from list
                        instance.transform.localRotation = Quaternion.Euler(characterRotations[i]);
                    }
                    else
                    {
                        // Use default rotation facing center
                        instance.transform.localRotation = Quaternion.Euler(
                            characterRotation.x, 
                            angle, 
                            characterRotation.z
                        );
                    }
                    
                    characterInstances.Add(instance);
                }
                
                if(i != 4){
                    instance.transform.localScale = characterScale;
                }
                
                // Set layer (use the actual character instance, not wrapper)
                GameObject characterObject = needsPivotCorrection ? instance : instance;
                SetLayerRecursively(characterObject, LayerMask.NameToLayer(characterLayer));
                
                // Force material refresh to fix black material issue
                RefreshMaterials(characterObject, i);
                
                // Store original colors for brightness control
                StoreOriginalColors(characterObject);
                
                Debug.Log($"[CharacterCarousel] Spawned {prefab.name} at angle {angle}° position {localPosition}");
            }
        }
        
        // Load saved character or start at first
        if (PlayerProfile.Instance != null)
        {
            int savedCharacter = PlayerProfile.Instance.GetSelectedCharacterId();
            if (savedCharacter >= 0 && savedCharacter < characterPrefabs.Count)
            {
                currentCharacterIndex = savedCharacter;
            }
        }
        
        // Rotate to current character instantly
        targetRotation = -currentCharacterIndex * (360f / characterPrefabs.Count);
        carouselContainer.transform.localRotation = Quaternion.Euler(0, targetRotation, 0);
        
        UpdateCharacterDisplay();
        UpdateCharacterShading();
    }
    
    void Update()
    {
        // Smoothly rotate carousel to target rotation
        if (isRotating)
        {
            float currentY = carouselContainer.transform.localEulerAngles.y;
            // Normalize angles to -180 to 180 range for smooth rotation
            if (currentY > 180f) currentY -= 360f;
            float targetY = targetRotation;
            if (targetY > 180f) targetY -= 360f;
            
            float newY = Mathf.LerpAngle(currentY, targetY, Time.deltaTime * rotationSpeed);
            carouselContainer.transform.localRotation = Quaternion.Euler(0, newY, 0);
            
            // Check if rotation is complete
            if (Mathf.Abs(Mathf.DeltaAngle(newY, targetY)) < 0.5f)
            {
                carouselContainer.transform.localRotation = Quaternion.Euler(0, targetRotation, 0);
                isRotating = false;
                Debug.Log("[CharacterCarousel] Rotation complete");
            }
            
            // Update shading during rotation
            UpdateCharacterShading();
        }
    }
    
    /// <summary>
    /// Updates character shading based on their position (active vs inactive)
    /// </summary>
    private void UpdateCharacterShading()
    {
        if (carouselContainer == null || characterInstances.Count == 0) return;
        
        float angleStep = 360f / characterPrefabs.Count;
        float currentRotationY = carouselContainer.transform.localEulerAngles.y;
        
        for (int i = 0; i < characterInstances.Count; i++)
        {
            GameObject character = characterInstances[i];
            if (character == null) continue;
            
            // Calculate the character's angle relative to front (0 degrees = front/active)
            float characterAngle = (i * angleStep) + currentRotationY;
            
            // Normalize to 0-360
            while (characterAngle < 0) characterAngle += 360f;
            while (characterAngle >= 360f) characterAngle -= 360f;
            
            // Calculate distance from front (0 or 360 degrees)
            float distanceFromFront = Mathf.Min(characterAngle, 360f - characterAngle);
            
            // Characters within a small threshold of front are "active"
            bool isActive = distanceFromFront < angleStep * 0.5f;
            
            // Set brightness (1.0 for active, dimmed for inactive)
            float targetBrightness = isActive ? 1.0f : inactiveCharacterBrightness;
            
            // Apply brightness to all renderers in the character
            ApplyBrightnessToCharacter(character, targetBrightness);
        }
    }
    
    /// <summary>
    /// Stores original colors from all renderers in a character
    /// </summary>
    private void StoreOriginalColors(GameObject character)
    {
        Renderer[] renderers = character.GetComponentsInChildren<Renderer>();
        Debug.Log($"[CharacterCarousel] Storing colors for {character.name} - found {renderers.Length} renderers");
        
        foreach (Renderer renderer in renderers)
        {
            Dictionary<Material, Color> materialColors = new Dictionary<Material, Color>();
            
            foreach (Material mat in renderer.materials)
            {
                if (mat == null)
                {
                    Debug.LogWarning($"[CharacterCarousel] Null material found on {renderer.gameObject.name}");
                    continue;
                }
                
                Color colorToStore = Color.white; // Default to white
                bool foundColor = false;
                
                // Check multiple possible color properties
                if (mat.HasProperty("_BaseColor"))
                {
                    colorToStore = mat.GetColor("_BaseColor");
                    foundColor = true;
                    Debug.Log($"[CharacterCarousel] {character.name}/{renderer.name}/{mat.name}: Found _BaseColor = {colorToStore}");
                    
                    // Fix: If color is pure black (0,0,0), replace with white - likely an unset material
                    if (colorToStore.r == 0 && colorToStore.g == 0 && colorToStore.b == 0)
                    {
                        Debug.LogWarning($"[CharacterCarousel] Material has black _BaseColor - replacing with white");
                        colorToStore = Color.white;
                        mat.SetColor("_BaseColor", Color.white);
                    }
                }
                else if (mat.HasProperty("_Color"))
                {
                    colorToStore = mat.color;
                    foundColor = true;
                    Debug.Log($"[CharacterCarousel] {character.name}/{renderer.name}/{mat.name}: Found _Color = {colorToStore}");
                }
                else if (mat.HasProperty("_EmissionColor"))
                {
                    colorToStore = mat.GetColor("_EmissionColor");
                    foundColor = true;
                    Debug.Log($"[CharacterCarousel] {character.name}/{renderer.name}/{mat.name}: Found _EmissionColor = {colorToStore}");
                }
                else
                {
                    // Material doesn't have standard color properties - store white and warn
                    Debug.LogWarning($"[CharacterCarousel] {character.name}/{renderer.name}/{mat.name}: No standard color property found! Shader: {mat.shader.name}");
                    foundColor = true; // Still store it so brightness can be applied
                }
                
                if (foundColor)
                {
                    materialColors[mat] = colorToStore;
                }
            }
            
            if (materialColors.Count > 0)
            {
                originalColors[renderer] = materialColors;
                Debug.Log($"[CharacterCarousel] Stored {materialColors.Count} materials for {renderer.name}");
            }
            else
            {
                Debug.LogWarning($"[CharacterCarousel] No materials with color properties found on {renderer.name}");
            }
        }
    }
    
    /// <summary>
    /// Applies brightness multiplier to all renderers in a character
    /// </summary>
    private void ApplyBrightnessToCharacter(GameObject character, float brightness)
    {
        Renderer[] renderers = character.GetComponentsInChildren<Renderer>();
        
        foreach (Renderer renderer in renderers)
        {
            // Skip if we don't have original colors stored
            if (!originalColors.ContainsKey(renderer)) continue;
            
            foreach (Material mat in renderer.materials)
            {
                // Get original color and apply brightness
                if (originalColors[renderer].ContainsKey(mat))
                {
                    Color originalColor = originalColors[renderer][mat];
                    Color adjustedColor = new Color(
                        originalColor.r * brightness,
                        originalColor.g * brightness,
                        originalColor.b * brightness,
                        originalColor.a
                    );
                    
                    // Apply to all possible color properties
                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", adjustedColor);
                    }
                    if (mat.HasProperty("_Color"))
                    {
                        mat.color = adjustedColor;
                    }
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.SetColor("_EmissionColor", adjustedColor);
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// Updates character name display
    /// </summary>
    private void UpdateCharacterDisplay()
    {
        if (characterNameText != null)
        {
            string characterName = currentCharacterIndex < characterNames.Count ? 
                characterNames[currentCharacterIndex] : $"Character {currentCharacterIndex + 1}";
            characterNameText.text = characterName;
            Debug.Log($"[CharacterCarousel] Displaying character: {characterName}");
        }
        
        UpdateLockInButton();
    }

    /// <summary>
    /// Called when left button is clicked
    /// </summary>
    private void OnLeftButtonClicked()
    {
        // If currently rotating, buffer input (as -1). Otherwise apply immediately.
        if (isRotating)
        {
            if (inputQueue.Count < maxQueuedInputs)
            {
                inputQueue.Enqueue(-1);
                Debug.Log($"[CharacterCarousel] Rotation in progress - queued LEFT (queue size: {inputQueue.Count})");
            }
            else
            {
                Debug.Log("[CharacterCarousel] Input queue full - ignoring LEFT click");
            }
            return;
        }

        currentCharacterIndex--;
        if (currentCharacterIndex < 0)
        {
            currentCharacterIndex = characterPrefabs.Count - 1; // Wrap to last
        }

        RotateToCharacter(currentCharacterIndex);
        Debug.Log($"[CharacterCarousel] Navigated left to index {currentCharacterIndex}");
    }

    /// <summary>
    /// Called when right button is clicked
    /// </summary>
    private void OnRightButtonClicked()
    {
        // If currently rotating, buffer input (as +1). Otherwise apply immediately.
        if (isRotating)
        {
            if (inputQueue.Count < maxQueuedInputs)
            {
                inputQueue.Enqueue(1);
                Debug.Log($"[CharacterCarousel] Rotation in progress - queued RIGHT (queue size: {inputQueue.Count})");
            }
            else
            {
                Debug.Log("[CharacterCarousel] Input queue full - ignoring RIGHT click");
            }
            return;
        }

        currentCharacterIndex++;
        if (currentCharacterIndex >= characterPrefabs.Count)
        {
            currentCharacterIndex = 0; // Wrap to first
        }

        RotateToCharacter(currentCharacterIndex);
        Debug.Log($"[CharacterCarousel] Navigated right to index {currentCharacterIndex}");
    }
    
    /// <summary>
    /// Rotates carousel to show specified character
    /// </summary>
    private void RotateToCharacter(int index)
    {
        float angleStep = 360f / characterPrefabs.Count;
        targetRotation = -index * angleStep;
        isRotating = true;
        
        // Play sounds
        if (characterSwitchSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(characterSwitchSound);
        }
        
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuClickSound();
        }
        
        UpdateCharacterDisplay();
    }

    /// <summary>
    /// Called when player name input changes
    /// </summary>
    private void OnPlayerNameChanged(string newName)
    {
        Debug.Log($"[CharacterCarousel] Name changed to: '{newName}' (length: {newName.Length})");
        UpdateLockInButton();
    }

    /// <summary>
    /// Updates the lock-in button's interactable state
    /// </summary>
    private void UpdateLockInButton()
    {
        if (lockInButton == null)
        {
            Debug.LogWarning("[CharacterCarousel] Lock-in button not assigned!");
            return;
        }
        
        // Always enable lock-in button (no name requirement)
        lockInButton.interactable = true;
        
        Debug.Log("[CharacterCarousel] Lock-in button enabled");
    }

    /// <summary>
    /// Called when lock-in button is clicked
    /// Public so it can be called directly from UI button events
    /// </summary>
    public void OnLockInButtonClicked()
    {
        string characterName = currentCharacterIndex < characterNames.Count ? characterNames[currentCharacterIndex] : "Unknown";
        
        // Save to PlayerProfile
        if (PlayerProfile.Instance != null)
        {
            PlayerProfile.Instance.SetSelectedCharacter(currentCharacterIndex, characterName);
        }
        else
        {
            // Fallback to direct PlayerPrefs
            PlayerPrefs.SetInt("SelectedCharacter", currentCharacterIndex);
            PlayerPrefs.SetString("SelectedCharacterName", characterName);
            PlayerPrefs.Save();
            Debug.LogWarning("[CharacterCarousel] PlayerProfile instance not found - saved to PlayerPrefs directly");
        }
        
        // Play character-specific lock-in sound
        Debug.Log($"[CharacterCarousel] Lock-in sounds list count: {characterLockInSounds.Count}, Current index: {currentCharacterIndex}");
        
        AudioClip lockInSound = null;
        if (currentCharacterIndex < characterLockInSounds.Count)
        {
            lockInSound = characterLockInSounds[currentCharacterIndex];
            Debug.Log($"[CharacterCarousel] Lock-in sound at index {currentCharacterIndex}: {(lockInSound != null ? lockInSound.name : "NULL")}");
            
            if (lockInSound != null && audioSource != null)
            {
                // Temporarily reduce background music volume if AudioManager exists
                // Use AudioManager's coroutine so it persists even when this canvas is destroyed
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.TemporarilyReduceMusicVolume(0.3f, lockInSound.length);
                }
                
                audioSource.volume = 1.0f; // Ensure maximum volume
                audioSource.PlayOneShot(lockInSound, 1.5f); // Play at 150% volume to overcome music
                Debug.Log($"[CharacterCarousel] ✓ Playing lock-in sound for {characterName} at volume 1.5x, duration: {lockInSound.length}s");
            }
            else
            {
                Debug.LogWarning($"[CharacterCarousel] Cannot play lock-in sound - AudioClip is null: {lockInSound == null}, AudioSource is null: {audioSource == null}");
            }
        }
        else
        {
            Debug.LogWarning($"[CharacterCarousel] No lock-in sound assigned for character index {currentCharacterIndex} (List has {characterLockInSounds.Count} sounds)");
        }
        
        Debug.Log($"[CharacterCarousel] ✓ LOCKED IN - Character: {characterName} (Index: {currentCharacterIndex})");
        
        // Start fade effect and audio, then destroy
        StartCoroutine(LockInFadeAndDestroy(lockInSound));
    }

    /// <summary>
    /// Public method to show/hide the carousel
    /// </summary>
    public void ShowCarousel(bool show)
    {
        if (carouselPanel != null)
        {
            carouselPanel.SetActive(show);
        }
        
        if (show)
        {
            // Refresh display when showing
            UpdateCharacterDisplay();
            UpdateCharacterShading();
        }
    }

    /// <summary>
    /// Coroutine to fade out non-selected characters and UI, then destroy canvas after audio
    /// </summary>
    private IEnumerator LockInFadeAndDestroy(AudioClip lockInSound)
    {
        Debug.Log("[CharacterCarousel] Starting lock-in fade effect");
        
        // Disable buttons to prevent interaction during fade
        if (leftButton != null) leftButton.interactable = false;
        if (rightButton != null) rightButton.interactable = false;
        if (lockInButton != null) lockInButton.interactable = false;
        
        // Start fading out non-selected characters and UI elements
        StartCoroutine(FadeOutNonSelectedCharacters());
        StartCoroutine(FadeOutUIElements());
        
        // Show hidden objects after lock-in
        foreach (GameObject obj in objectsToHideDuringSelection)
        {
            if (obj != null)
            {
                obj.SetActive(true);
                Debug.Log($"[CharacterCarousel] Shown {obj.name} after character selection");
            }
        }
        
        // Wait for audio to finish playing (or a minimum delay if no audio)
        float waitTime = lockInSound != null ? lockInSound.length : 0.5f;
        Debug.Log($"[CharacterCarousel] Waiting {waitTime}s before destroying canvas to let audio play");
        yield return new WaitForSeconds(waitTime);
        
        // Destroy the character selection canvas completely
        if (carouselPanel != null)
        {
            // Get the root canvas
            Canvas rootCanvas = carouselPanel.GetComponentInParent<Canvas>();
            if (rootCanvas != null)
            {
                Debug.Log($"[CharacterCarousel] Destroying root canvas: {rootCanvas.gameObject.name}");
                Destroy(rootCanvas.gameObject);
            }
            else
            {
                Debug.Log($"[CharacterCarousel] Destroying carousel panel: {carouselPanel.name}");
                Destroy(carouselPanel);
            }
        }
        
        // Notify GameManager that character selection is complete
        if (GameManager.Instance != null)
        {
            Debug.Log("[CharacterCarousel] Notifying GameManager that selection is complete");
            // GameManager can now show main menu or proceed with game start
            // You can add a method to GameManager if needed: GameManager.Instance.OnCharacterSelectionComplete();
        }
    }
    
    /// <summary>
    /// Fades out all characters except the selected one
    /// </summary>
    private IEnumerator FadeOutNonSelectedCharacters()
    {
        float elapsed = 0f;
        
        while (elapsed < lockInFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / lockInFadeDuration;
            
            for (int i = 0; i < characterInstances.Count; i++)
            {
                if (i == currentCharacterIndex)
                {
                    // Keep selected character fully visible (or even brighten it)
                    ApplyBrightnessToCharacter(characterInstances[i], 1.0f);
                }
                else
                {
                    // Fade out non-selected characters to black
                    float brightness = Mathf.Lerp(inactiveCharacterBrightness, 0f, t);
                    ApplyBrightnessToCharacter(characterInstances[i], brightness);
                }
            }
            
            yield return null;
        }
        
        // Hide non-selected characters completely
        for (int i = 0; i < characterInstances.Count; i++)
        {
            if (i != currentCharacterIndex)
            {
                characterInstances[i].SetActive(false);
                Debug.Log($"[CharacterCarousel] Hid non-selected character at index {i}");
            }
        }
    }
    
    /// <summary>
    /// Fades out UI elements during lock-in
    /// </summary>
    private IEnumerator FadeOutUIElements()
    {
        if (uiElementsToFade.Count == 0)
        {
            Debug.Log("[CharacterCarousel] No UI elements to fade - list is empty");
            yield break;
        }
        
        float elapsed = 0f;
        
        // Store initial alpha values
        List<float> initialAlphas = new List<float>();
        foreach (var canvasGroup in uiElementsToFade)
        {
            if (canvasGroup != null)
            {
                initialAlphas.Add(canvasGroup.alpha);
            }
        }
        
        while (elapsed < lockInFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / lockInFadeDuration;
            
            for (int i = 0; i < uiElementsToFade.Count; i++)
            {
                if (uiElementsToFade[i] != null)
                {
                    uiElementsToFade[i].alpha = Mathf.Lerp(initialAlphas[i], 0f, t);
                }
            }
            
            yield return null;
        }
        
        // Ensure fully faded
        foreach (var canvasGroup in uiElementsToFade)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
        }
        
        Debug.Log($"[CharacterCarousel] Faded out {uiElementsToFade.Count} UI elements");
    }

    /// <summary>
    /// Resets the carousel to default state
    /// </summary>
    public void ResetCarousel()
    {
        currentCharacterIndex = 0;
        
        if (playerNameInput != null)
        {
            playerNameInput.text = "";
        }
        
        if (carouselContainer != null)
        {
            targetRotation = 0;
            carouselContainer.transform.localRotation = Quaternion.Euler(0, 0, 0);
            isRotating = false;
        }
        
        UpdateCharacterDisplay();
        UpdateCharacterShading();
    }

    /// <summary>
    /// Gets the currently selected character index
    /// </summary>
    public int GetSelectedCharacterIndex()
    {
        return currentCharacterIndex;
    }

    /// <summary>
    /// Gets the currently selected character name
    /// </summary>
    public string GetSelectedCharacterName()
    {
        return currentCharacterIndex < characterNames.Count ? characterNames[currentCharacterIndex] : $"Character {currentCharacterIndex + 1}";
    }
    
    /// <summary>
    /// Recursively sets the layer for the character and all its children
    /// </summary>
    private void SetLayerRecursively(GameObject obj, int layer)
    {
        if (obj == null) return;
        
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
    
    /// <summary>
    /// Forces material refresh to ensure materials render properly after instantiation
    /// </summary>
    private void RefreshMaterials(GameObject obj, int characterIndex)
    {
        if (obj == null) return;
        
        // Check if this character needs brightness reduction (Knight is typically index 4)
        bool needsBrightnessReduction = (characterIndex == 4);
        float brightnessMultiplier = needsBrightnessReduction ? 0.5f : 1.0f;
        
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        Debug.Log($"[CharacterCarousel] Found {renderers.Length} renderers in {obj.name}");
        
        foreach (Renderer renderer in renderers)
        {
            if (renderer != null)
            {
                // Get shared materials from the prefab first
                Material[] sharedMats = renderer.sharedMaterials;
                Debug.Log($"[CharacterCarousel] {renderer.gameObject.name} has {sharedMats.Length} shared materials");
                
                // Log material names for debugging
                for (int i = 0; i < sharedMats.Length; i++)
                {
                    if (sharedMats[i] != null)
                    {
                        Debug.Log($"[CharacterCarousel]   Material {i}: {sharedMats[i].name}, Shader: {sharedMats[i].shader.name}");
                    }
                    else
                    {
                        Debug.LogWarning($"[CharacterCarousel]   Material {i}: NULL!");
                    }
                }
                
                // Force material instance creation by accessing materials property
                Material[] materials = renderer.materials;
                
                // Fix: Check if base color is black but emission has data - copy emission to base
                foreach (Material mat in materials)
                {
                    if (mat != null && mat.HasProperty("_BaseColor") && mat.HasProperty("_EmissionColor"))
                    {
                        Color baseColor = mat.GetColor("_BaseColor");
                        
                        // If base color is black (or very dark), check emission
                        if (baseColor.r < 0.1f && baseColor.g < 0.1f && baseColor.b < 0.1f)
                        {
                            Color emissionColor = mat.GetColor("_EmissionColor");
                            
                            // If emission has color data, use it for base color
                            if (emissionColor.r > 0.1f || emissionColor.g > 0.1f || emissionColor.b > 0.1f)
                            {
                                Debug.LogWarning($"[CharacterCarousel] {mat.name}: Base color is black but emission has data - copying emission to base");
                                mat.SetColor("_BaseColor", new Color(emissionColor.r, emissionColor.g, emissionColor.b, 1f));
                            }
                            // Also check if there's an emission map texture
                            else if (mat.HasProperty("_EmissionMap") && mat.GetTexture("_EmissionMap") != null)
                            {
                                Debug.LogWarning($"[CharacterCarousel] {mat.name}: Base color is black but emission map exists - setting base to white and copying emission map");
                                mat.SetColor("_BaseColor", Color.white);
                                
                                // Copy emission map to base map if base map is empty
                                if (!mat.HasProperty("_BaseMap") || mat.GetTexture("_BaseMap") == null)
                                {
                                    Texture emissionTex = mat.GetTexture("_EmissionMap");
                                    mat.SetTexture("_BaseMap", emissionTex);
                                    Debug.Log($"[CharacterCarousel] Copied emission texture to base map");
                                }
                            }
                        }
                    }
                }
                
                // Apply brightness reduction if needed (for overly bright materials like Knight)
                if (needsBrightnessReduction)
                {
                    foreach (Material mat in materials)
                    {
                        if (mat != null && mat.HasProperty("_BaseColor"))
                        {
                            Color baseColor = mat.GetColor("_BaseColor");
                            mat.SetColor("_BaseColor", baseColor * brightnessMultiplier);
                            Debug.Log($"[CharacterCarousel] Reduced brightness for {mat.name}: {baseColor} -> {baseColor * brightnessMultiplier}");
                        }
                        
                        // Also reduce emission if present
                        if (mat.HasProperty("_EmissionColor"))
                        {
                            Color emissionColor = mat.GetColor("_EmissionColor");
                            if (emissionColor.r > 0.1f || emissionColor.g > 0.1f || emissionColor.b > 0.1f)
                            {
                                mat.SetColor("_EmissionColor", emissionColor * brightnessMultiplier);
                                Debug.Log($"[CharacterCarousel] Reduced emission for {mat.name}");
                            }
                        }
                    }
                }
                
                // Re-assign to ensure proper instantiation
                renderer.materials = materials;
                
                // Ensure renderer is enabled and shadows are cast
                renderer.enabled = true;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
                
                Debug.Log($"[CharacterCarousel] Renderer enabled on {renderer.gameObject.name}, materials count: {materials.Length}");
            }
        }
    }

    void OnDestroy()
    {
        // Cleanup all instantiated characters
        foreach (GameObject instance in characterInstances)
        {
            if (instance != null)
            {
                Destroy(instance);
            }
        }
        
        if (carouselContainer != null)
        {
            Destroy(carouselContainer);
        }
    }
}