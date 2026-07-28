using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Quarto.CustomCursor;

/// <summary>
/// Manages the Arcade Mode 5-round gauntlet against AI opponents.
/// Tracks current round, opponent progression, and win/loss state.
/// </summary>
public class ArcadeModeManager : MonoBehaviour
{
    public static ArcadeModeManager Instance { get; private set; }

    [Header("UI References")]
    [Tooltip("Parent screen for arcade mode")]
    public GameObject arcadeScreen;
    
    [Tooltip("Player character portrait")]
    public RawImage playerCharImage;
    
    [Tooltip("Opponent bubble prefab (same as reaction bubble)")]
    public GameObject opponentBubblePrefab;
    
    [Tooltip("Transform where opponent bubble spawns")]
    public Transform opponentBubbleSpawnPoint;
    
    [Tooltip("Displays current round (e.g., 'Round 1 of 5')")]
    public TMP_Text difficultyText;
    
    [Tooltip("Displays opponent name")]
    public TMP_Text oppNameText;
    
    [Header("Arcade State")]
    private int currentRound = 0;
    private int totalRounds = 5;
    private bool arcadeModeActive = false;
    private bool gameInProgress = false; // Tracks if current game round is being played
    private bool waitingToAdvance = false; // True after winning a round, waiting to advance to next opponent
    private List<string> opponentQueue = new List<string>();
    private GameObject currentOpponentBubble; // Current opponent bubble instance

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // Initially hide arcade screen
        if (arcadeScreen != null)
        {
            arcadeScreen.SetActive(false);
        }
    }

    /// <summary>
    /// Starts Arcade Mode - called when player clicks "Arcade" button
    /// Sets up first opponent but doesn't start game yet (player clicks Continue to start)
    /// </summary>
    public void StartArcadeMode()
    {
        Debug.Log("[ArcadeMode] Starting Arcade Mode!");
        
        arcadeModeActive = true;
        gameInProgress = false;
        waitingToAdvance = false;
        currentRound = 0;
        
        // Get player's selected character
        string playerCharacterName = PlayerProfile.Instance != null 
            ? PlayerProfile.Instance.GetSelectedCharacter() 
            : "Unknown";
        
        Debug.Log($"[ArcadeMode] Player character: {playerCharacterName}");
        
        // Generate opponent queue (5 opponents, excluding player's character)
        GenerateOpponentQueue(playerCharacterName);
        
        // Show player character portrait
        SetPlayerPortrait(playerCharacterName);
        
        // Show arcade screen
        if (arcadeScreen != null)
        {
            arcadeScreen.SetActive(true);
        }
        
        // Setup first opponent (but don't start game yet)
        SetupNextOpponent();
    }

    /// <summary>
    /// Generates a queue of 5 random opponents (excluding player's character)
    /// </summary>
    private void GenerateOpponentQueue(string playerCharacterName)
    {
        opponentQueue.Clear();
        
        if (CharacterDataManager.Instance == null)
        {
            Debug.LogError("[ArcadeMode] CharacterDataManager not found!");
            return;
        }
        
        // Get available opponents from CharacterDataManager (excluding player)
        List<string> availableOpponents = CharacterDataManager.Instance.GetCharacterNamesExcluding(playerCharacterName);
        
        if (availableOpponents.Count < totalRounds)
        {
            Debug.LogWarning($"[ArcadeMode] Not enough opponents! Need {totalRounds}, have {availableOpponents.Count}");
        }
        
        // Randomly select 5 opponents (or as many as available)
        int opponentsToSelect = Mathf.Min(totalRounds, availableOpponents.Count);
        for (int i = 0; i < opponentsToSelect; i++)
        {
            int randomIndex = Random.Range(0, availableOpponents.Count);
            opponentQueue.Add(availableOpponents[randomIndex]);
            availableOpponents.RemoveAt(randomIndex); // No duplicates
        }
        
        Debug.Log($"[ArcadeMode] Generated opponent queue: {string.Join(", ", opponentQueue)}");
    }

    /// <summary>
    /// Sets up the next opponent (updates UI and portraits only, doesn't start game)
    /// </summary>
    public void SetupNextOpponent()
    {
        if (!arcadeModeActive)
        {
            Debug.LogWarning("[ArcadeMode] Tried to setup opponent but arcade mode is not active");
            return;
        }
        
        if (currentRound >= opponentQueue.Count)
        {
            Debug.Log("[ArcadeMode] All rounds completed! Player wins arcade!");
            ArcadeComplete(true);
            return;
        }
        
        currentRound++;
        string opponentName = opponentQueue[currentRound - 1];
        
        Debug.Log($"[ArcadeMode] Setting up Round {currentRound}/{totalRounds} vs {opponentName}");
        
        // Update UI
        UpdateArcadeUI(opponentName);
        
        // Set opponent portrait (no 3D prefab spawning!)
        SetOpponentPortrait(opponentName);
        
        // Game is NOT in progress yet - player must click Continue to start
        gameInProgress = false;
    }

    /// <summary>
    /// Updates the arcade UI with current round and opponent info
    /// </summary>
    private void UpdateArcadeUI(string opponentName)
    {
        // Get difficulty for this round
        ComputerOpponent.Difficulty difficulty = GetDifficultyForRound(currentRound);
        
        // Display round number
        if (oppNameText != null)
        {
            oppNameText.text = $"Round {currentRound}/{totalRounds}";
        }
        
        // Display difficulty
        if (difficultyText != null)
        {
            difficultyText.text = difficulty.ToString();
        }
    }

    /// <summary>
    /// Spawns opponent character bubble (displays portrait + name)
    /// </summary>
    private void SetOpponentPortrait(string opponentName)
    {
        if (CharacterDataManager.Instance == null)
        {
            Debug.LogError("[ArcadeMode] CharacterDataManager not found!");
            return;
        }
        
        Debug.Log($"[ArcadeMode] Setting opponent portrait for: '{opponentName}'");
        
        // Destroy previous opponent bubble
        if (currentOpponentBubble != null)
        {
            Destroy(currentOpponentBubble);
        }
        
        // Spawn new opponent bubble
        if (opponentBubblePrefab == null)
        {
            Debug.LogError("[ArcadeMode] opponentBubblePrefab not assigned!");
            return;
        }
        
        if (opponentBubbleSpawnPoint == null)
        {
            Debug.LogError("[ArcadeMode] opponentBubbleSpawnPoint not assigned!");
            return;
        }
        
        // Instantiate bubble
        currentOpponentBubble = Instantiate(opponentBubblePrefab, opponentBubbleSpawnPoint);
        currentOpponentBubble.transform.localPosition = Vector3.zero;
        currentOpponentBubble.SetActive(true);
        
        // Get opponent portrait from CharacterDataManager
        Texture opponentPortrait = CharacterDataManager.Instance.GetCharacterPortrait(opponentName);
        
        if (opponentPortrait != null)
        {
            Debug.Log($"[ArcadeMode] Retrieved portrait for '{opponentName}': {opponentPortrait.name}");
        }
        else
        {
            Debug.LogError($"[ArcadeMode] No portrait found for '{opponentName}'!");
        }
        
        // Setup bubble with portrait and name (instead of reaction text)
        var bubbleController = currentOpponentBubble.GetComponent<ReactionBubbleController>();
        if (bubbleController != null)
        {
            // Use category -1 to indicate this is a character display, not a reaction
            bubbleController.Setup(opponentPortrait, opponentName, -1);
            Debug.Log($"[ArcadeMode] Spawned opponent bubble: {opponentName}");
        }
        else
        {
            Debug.LogWarning($"[ArcadeMode] ReactionBubbleController not found on bubble prefab!");
        }
    }

    /// <summary>
    /// Sets the player's character portrait
    /// </summary>
    private void SetPlayerPortrait(string playerCharacterName)
    {
        if (CharacterDataManager.Instance == null)
        {
            Debug.LogError("[ArcadeMode] CharacterDataManager not found!");
            return;
        }
        
        Texture playerPortrait = CharacterDataManager.Instance.GetCharacterPortrait(playerCharacterName);
        if (playerPortrait != null && playerCharImage != null)
        {
            playerCharImage.texture = playerPortrait;
            Debug.Log($"[ArcadeMode] Set player portrait: {playerCharacterName}");
        }
        else
        {
            Debug.LogWarning($"[ArcadeMode] Could not find portrait for player: {playerCharacterName}");
        }
    }

    /// <summary>
    /// Handles Continue button click - either starts current game or advances to next opponent
    /// </summary>
    public void OnContinueClicked()
    {
        if (!gameInProgress)
        {
            // Start the game with current opponent
            Debug.Log("[ArcadeMode] Continue: Starting game with current opponent");
            StartCurrentRound();
        }
        else
        {
            Debug.LogWarning("[ArcadeMode] Continue clicked but game is in progress - ignoring");
        }
    }
    
    /// <summary>
    /// Starts the actual game round with the current opponent
    /// </summary>
    private void StartCurrentRound()
    {
        if (currentRound <= 0 || currentRound > opponentQueue.Count)
        {
            Debug.LogError("[ArcadeMode] Invalid current round!");
            return;
        }
        
        string opponentName = opponentQueue[currentRound - 1];
        
        // Set AI difficulty based on round progression
        ComputerOpponent.Difficulty difficulty = GetDifficultyForRound(currentRound);
        if (ComputerOpponent.Instance != null)
        {
            ComputerOpponent.Instance.SetDifficulty(difficulty);
            Debug.Log($"[ArcadeMode] Set AI difficulty to {difficulty} for round {currentRound}");
        }
        
        Debug.Log($"[ArcadeMode] Starting game vs {opponentName}");
        
        gameInProgress = true;
        
        // Stop select screen music and start battle music
        if (SelectScreenManager.Instance != null)
        {
            SelectScreenManager.Instance.StopSelectScreenMusic();
        }
        
        // Disable cursor canvas during gameplay
        if (CursorControllerComplex.Instance != null)
        {
            CursorControllerComplex.Instance.SetCursorCanvasActive(false);
            Debug.Log("[ArcadeMode] Disabled cursor canvas for gameplay");
        }
        
        // Re-enable main camera for gameplay
        if (Camera.main != null)
        {
            Camera.main.gameObject.SetActive(true);
            Debug.Log("[ArcadeMode] Re-enabled main camera for gameplay");
        }
        
        // Hide the SelectScreen panel (game is starting)
        if (SelectScreenManager.Instance != null)
        {
            SelectScreenManager.Instance.gameObject.SetActive(false);
            Debug.Log("[ArcadeMode] Hid SelectScreen");
        }
        
        // Tell ComputerOpponentCharacter to use this specific opponent
        if (ComputerOpponentCharacter.Instance != null)
        {
            ComputerOpponentCharacter.Instance.SetSpecificOpponent(opponentName);
        }
        
        // Tell CheckersBoard to start a single-player game
        if (CheckersBoard.Instance != null)
        {
            CheckersBoard.Instance.StartSinglePlayerGameRound();
        }
        else
        {
            Debug.LogError("[ArcadeMode] CheckersBoard.Instance is null!");
        }
    }

    /// <summary>
    /// Called when a round ends (win or loss)
    /// </summary>
    public void OnRoundComplete(bool playerWon)
    {
        Debug.Log($"[ArcadeMode] Round {currentRound} complete. Player won: {playerWon}");
        
        gameInProgress = false; // Game finished
        
        if (!playerWon)
        {
            // Player lost - arcade mode over
            waitingToAdvance = false;
            ArcadeComplete(false);
            return;
        }
        
        // Player won - check if more rounds remain
        if (currentRound >= totalRounds)
        {
            // All rounds complete - player wins!
            waitingToAdvance = false;
            ArcadeComplete(true);
        }
        else
        {
            // More rounds remain - opponent will be set up immediately
            waitingToAdvance = false;
            Debug.Log("[ArcadeMode] Round won! Next opponent ready...");
        }
    }

    /// <summary>
    /// Called when arcade mode is complete (all rounds won or player lost)
    /// </summary>
    private void ArcadeComplete(bool playerWonAll)
    {
        arcadeModeActive = false;
        gameInProgress = false;
        waitingToAdvance = false;
        
        // Destroy opponent bubble
        if (currentOpponentBubble != null)
        {
            Destroy(currentOpponentBubble);
        }
        
        if (playerWonAll)
        {
            Debug.Log("[ArcadeMode] 🎉 ARCADE COMPLETE! Player won all 5 rounds!");
            // TODO: Show victory screen with special arcade completion message
        }
        else
        {
            Debug.Log("[ArcadeMode] Arcade ended. Player lost.");
            // TODO: Show defeat screen with option to retry
        }
    }

    /// <summary>
    /// Quits arcade mode and returns to main menu
    /// </summary>
    public void QuitArcade()
    {
        Debug.Log("[ArcadeMode] Quitting arcade mode");
        arcadeModeActive = false;
        gameInProgress = false;
        waitingToAdvance = false;
        currentRound = 0;
        opponentQueue.Clear();
        
        // Destroy opponent bubble
        if (currentOpponentBubble != null)
        {
            Destroy(currentOpponentBubble);
            currentOpponentBubble = null;
        }
        
        // Hide arcade screen
        if (arcadeScreen != null)
        {
            arcadeScreen.SetActive(false);
        }
        
        // Return to main menu scene
        UnityEngine.SceneManagement.SceneManager.LoadScene("Game");
        
        Debug.Log("[ArcadeMode] Arcade mode ended and reset - returning to menu");
    }

    /// <summary>
    /// Check if arcade mode is currently active
    /// </summary>
    public bool IsArcadeModeActive()
    {
        return arcadeModeActive;
    }

    /// <summary>
    /// Get current round number
    /// </summary>
    public int GetCurrentRound()
    {
        return currentRound;
    }
    
    /// <summary>
    /// Returns the appropriate difficulty for the given round
    /// Round 1: Easy, Round 2: Medium, Round 3: Medium, Round 4: Hard, Round 5: Hard
    /// </summary>
    private ComputerOpponent.Difficulty GetDifficultyForRound(int round)
    {
        switch (round)
        {
            case 1:
                return ComputerOpponent.Difficulty.Easy;
            case 2:
            case 3:
                return ComputerOpponent.Difficulty.Medium;
            case 4:
            case 5:
                return ComputerOpponent.Difficulty.Hard;
            default:
                Debug.LogWarning($"[ArcadeMode] Unexpected round {round}, defaulting to Medium");
                return ComputerOpponent.Difficulty.Medium;
        }
    }
}
