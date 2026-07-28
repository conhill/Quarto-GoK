using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the SelectScreen UI buttons and transitions between start/arcade screens
/// Attach this to the SelectScreen GameObject
/// </summary>
public class SelectScreenManager : MonoBehaviour
{
    public static SelectScreenManager Instance { get; private set; }
    
    [Header("UI Screens")]
    [Tooltip("The initial start screen with StartGame and Arcade buttons")]
    public GameObject startScreen;
    
    [Tooltip("The arcade mode screen")]
    public GameObject arcadeScreen;
    
    [Header("Buttons")]
    [Tooltip("StartGame button - starts single match")]
    public Button startGameButton;
    
    [Tooltip("Arcade button - starts 5-round arcade mode")]
    public Button arcadeButton;
    
    [Tooltip("Continue button on arcade screen - advances to next round")]
    public Button continueButton;
    
    [Tooltip("Quit button on arcade screen - returns to menu")]
    public Button quitButton;
    
    [Header("Difficulty Selection")]
    [Tooltip("ToggleGroup containing Easy, Medium, Hard toggles")]
    public ToggleGroup difficultyToggleGroup;
    
    [Header("Audio")]
    [Tooltip("Background music to play on the SelectScreen")]
    public AudioClip selectScreenMusic;
    
    private AudioSource musicSource;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Setup audio source for background music
        musicSource = gameObject.GetComponent<AudioSource>();
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
        }
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.volume = 0.3f; // Background music volume
        
        // Play select screen music
        if (selectScreenMusic != null)
        {
            musicSource.clip = selectScreenMusic;
            musicSource.Play();
            Debug.Log("[SelectScreen] Playing select screen background music");
        }
        
        // Setup button listeners
        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(OnStartGameClicked);
        }
        
        if (arcadeButton != null)
        {
            arcadeButton.onClick.AddListener(OnArcadeClicked);
        }
        
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
        }
        
        if (quitButton != null)
        {
            quitButton.onClick.AddListener(OnQuitClicked);
        }
        
        // Initially show start screen, hide arcade screen
        ShowStartScreen();
    }

    /// <summary>
    /// Called when StartGame button is clicked - starts single match vs AI
    /// </summary>
    private void OnStartGameClicked()
    {
        Debug.Log("[SelectScreen] StartGame clicked");
        
        // Play button sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuClickSound();
        }
        
        // Read difficulty from toggle group and set AI difficulty
        ComputerOpponent.Difficulty selectedDifficulty = GetSelectedDifficulty();
        if (ComputerOpponent.Instance != null)
        {
            ComputerOpponent.Instance.SetDifficulty(selectedDifficulty);
        }
        
        // Start single-player game (existing functionality)
        if (CheckersBoard.Instance != null)
        {
            CheckersBoard.Instance.StartSinglePlayerGameRound();
        }
        
        // Hide select screen
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Called when Arcade button is clicked - starts 5-round arcade mode
    /// </summary>
    private void OnArcadeClicked()
    {
        Debug.Log("[SelectScreen] Arcade clicked");
        
        // Play button sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuClickSound();
        }
        
        // Hide start screen, show arcade screen
        ShowArcadeScreen();
        
        // Start arcade mode
        if (ArcadeModeManager.Instance != null)
        {
            ArcadeModeManager.Instance.StartArcadeMode();
        }
        else
        {
            Debug.LogError("[SelectScreen] ArcadeModeManager.Instance is null!");
        }
    }

    /// <summary>
    /// Called when Continue button is clicked - either starts current game or advances to next opponent
    /// </summary>
    private void OnContinueClicked()
    {
        Debug.Log("[SelectScreen] Continue clicked");
        
        // Play button sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuClickSound();
        }
        
        // Handle continue (either start game or advance to next opponent)
        if (ArcadeModeManager.Instance != null)
        {
            ArcadeModeManager.Instance.OnContinueClicked();
        }
    }

    /// <summary>
    /// Called when Quit button is clicked - exits arcade and returns to menu
    /// </summary>
    private void OnQuitClicked()
    {
        Debug.Log("[SelectScreen] Quit clicked");
        
        // Play button sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuClickSound();
        }
        
        // Quit arcade mode
        if (ArcadeModeManager.Instance != null)
        {
            ArcadeModeManager.Instance.QuitArcade();
        }
    }

    /// <summary>
    /// Shows the start screen (StartGame and Arcade buttons)
    /// </summary>
    private void ShowStartScreen()
    {
        if (startScreen != null)
        {
            startScreen.SetActive(true);
        }
        
        if (arcadeScreen != null)
        {
            arcadeScreen.SetActive(false);
        }
    }
    
    /// <summary>
    /// Plays the select screen background music
    /// </summary>
    public void PlaySelectScreenMusic()
    {
        if (musicSource != null && selectScreenMusic != null && !musicSource.isPlaying)
        {
            musicSource.clip = selectScreenMusic;
            musicSource.Play();
            Debug.Log("[SelectScreen] Playing select screen music");
        }
    }
    
    /// <summary>
    /// Stops the select screen background music
    /// </summary>
    public void StopSelectScreenMusic()
    {
        if (musicSource != null && musicSource.isPlaying)
        {
            musicSource.Stop();
            Debug.Log("[SelectScreen] Stopped select screen music");
        }
    }

    /// <summary>
    /// Shows the arcade screen (Continue, Quit, and arcade info)
    /// </summary>
    private void ShowArcadeScreen()
    {
        if (startScreen != null)
        {
            startScreen.SetActive(false);
        }
        
        if (arcadeScreen != null)
        {
            arcadeScreen.SetActive(true);
        }
    }
    
    /// <summary>
    /// Gets the selected difficulty from the ToggleGroup
    /// Returns Easy if no toggle is selected or ToggleGroup not assigned
    /// </summary>
    private ComputerOpponent.Difficulty GetSelectedDifficulty()
    {
        if (difficultyToggleGroup == null)
        {
            Debug.LogWarning("[SelectScreen] ToggleGroup not assigned, defaulting to Easy");
            return ComputerOpponent.Difficulty.Easy;
        }
        
        // Get active toggle
        Toggle activeToggle = difficultyToggleGroup.GetFirstActiveToggle();
        if (activeToggle == null)
        {
            Debug.LogWarning("[SelectScreen] No toggle selected, defaulting to Easy");
            return ComputerOpponent.Difficulty.Easy;
        }
        
        // Read toggle name to determine difficulty
        string toggleName = activeToggle.name.ToLower();
        Debug.Log($"[SelectScreen] Selected toggle: {activeToggle.name}");
        
        if (toggleName.Contains("easy"))
        {
            return ComputerOpponent.Difficulty.Easy;
        }
        else if (toggleName.Contains("medium"))
        {
            return ComputerOpponent.Difficulty.Medium;
        }
        else if (toggleName.Contains("hard"))
        {
            return ComputerOpponent.Difficulty.Hard;
        }
        
        Debug.LogWarning($"[SelectScreen] Unknown toggle name '{activeToggle.name}', defaulting to Easy");
        return ComputerOpponent.Difficulty.Easy;
    }
}
