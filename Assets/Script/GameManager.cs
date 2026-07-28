using System.Collections;
using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;
using Unity.Netcode;
// using Unity.Services.Relay;
// using RelayManager;

/// <summary>
/// Manages the main game flow, UI menus, camera switching, and network connections.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { set; get; }

    [Header("UI Menus")]
    public GameObject mainMenu;
    public GameObject selectPieceMenu;
    public GameObject serverMenu;
    public GameObject connectMenu;
    public GameObject DialogueMenu;
    public GameObject hostMenu;
    public GameObject quickPlayButton;
    [Header("Quick Play UI")]
    public TextMeshProUGUI quickPlayButtonText;
    public TMPro.TextMeshPro quickPlaySignText; // Quickplay sign text reference (assign in Inspector)
    private bool isSearchingForGame = false; // Quick Play search state
    private CancellationTokenSource quickPlayCancellation;
    // Fix: Add missing menuObjectLayerInt field
    private int menuObjectLayerInt;
    // Fix: Add missing dialogueIsReady field for DialogueManager
    public bool dialogueIsReady = false;
    // Added common scene references that were missing and causing many compile errors
    public Camera mainCamera;
    public Camera sideboardCamera;
    public Animator cameraAnimator;
    public UnityEngine.UI.Image transparentPanel;
    public float fadeDuration = 0.5f;
    public UnityEngine.Vector2Int mouseOver = new UnityEngine.Vector2Int(-1, -1);
    public TMPro.TMP_InputField nameInput;
    public TMPro.TextMeshProUGUI joinCodeText;
    // [Header("Prefabs")]
    // public GameObject serverPrefab; // Removed - using NGO/Relay instead
    // public GameObject clientPrefab; // Removed - using NGO/Relay instead

    // ...existing code...
    private void Start()
    {
        Instance = this; // Singleton pattern

        // Hide menus at start
        if (serverMenu && connectMenu)
        {
            serverMenu.SetActive(false);
            connectMenu.SetActive(false);
            DialogueMenu.SetActive(false);
        }
        DontDestroyOnLoad(gameObject);

        // Get layer mask for menu objects
        menuObjectLayerInt = LayerMask.GetMask("MenuObject");
        if (menuObjectLayerInt == 0)
        {
            Debug.LogError("MenuObject layer not found! Please create it in Unity (Layers -> Add Layer...).");
        }

        // Ensure mainCamera is assigned
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("Main Camera is not assigned and Camera.main is null! Ensure your main camera is tagged 'MainCamera' or assigned in the Inspector.");
            }
        }
    }

    private void OnDestroy()
    {
        // Stop all coroutines
        StopAllCoroutines();
        
        // Clear singleton reference
        if (Instance == this)
        {
            Instance = null;
        }
        
        Debug.Log("[GameManager] Cleaned up game manager");
    }

    // Unity Update method
    public void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            // Prevent clicks through UI
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (mainCamera == null)
                return;

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            float debugRayLength = 1000f;
            RaycastHit hit;
            float raycastDistance = Mathf.Infinity;

            // Raycast for menu object interaction
            if (Physics.Raycast(ray, out hit, raycastDistance, menuObjectLayerInt))
            {
                Debug.Log("Hit: " + hit.collider.gameObject.name + " on layer " + LayerMask.LayerToName(hit.collider.gameObject.layer));
                
                // Play menu click sound for any MenuObject click
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayMenuClickSound();
                }
                
                string objName = hit.collider.gameObject.name;

                if (objName == "joinsign")
                {
                    // ConnectButton();
                    cameraAnimator.SetBool("CameraZoom", true);
                    ConnectButton();
                    
                    // Show QuickPlayButton when join menu opens
                    if (quickPlayButton != null)
                    {
                        quickPlayButton.SetActive(true);
                    }
                }
                else if (objName == "qpsign")
                {
                    Debug.Log("[GameManager] Quickplay sign clicked - running QuickJoinButton()");
                    if (quickPlaySignText != null) quickPlaySignText.text = "Searching";
                    QuickJoinButton();
                }
                else if (objName == "hostsign")
                {
                    Debug.Log("Host sign clicked.");
                    
                    // Cancel any ongoing quick play search
                    CancelQuickPlaySearch();
                    
                    // RelayManager.Instance.CreateRelay(); // REMOVED - HostButton already calls this!
                    HostButton();
                    
                    cameraAnimator.SetBool("HostGame", true);
                    hostMenu.SetActive(true);
                    StartCoroutine(FadeInPanel());
                }
                else if (objName == "StartGameButton")
                {
                    StartGame();
                }
                else if (objName == "cancel_button")
                {
                    // Cancel any ongoing quick play search
                    CancelQuickPlaySearch();
                    
                    BackButton();
                    cameraAnimator.SetBool("CameraZoom", false);
                    
                    // Hide QuickPlayButton when canceling
                    if (quickPlayButton != null)
                    {
                        quickPlayButton.SetActive(false);
                    }
                }
                else if (objName == "join_button")
                {
                    // Cancel any ongoing quick play search
                    CancelQuickPlaySearch();
                    
                    ConnectToServerButton();
                }
                else if (objName == "howtoplay")
                {
                    cameraAnimator.SetBool("CameraHelp", true);
                    HowToPlayButton();
                }
                else if (objName == "computer")
                {
                    // Cancel any ongoing quick play search
                    CancelQuickPlaySearch();
                    
                    // cameraAnimator.SetBool("CameraHelp", true);
                    StartSinglePlayerGame();
                }
            }
            else
            {
                Debug.Log("Raycast did not hit any object in the 'MenuObject' layer.");
            }
        }
    }

    /// <summary>
    /// Updates the mouseOver vector with the current mouse position over UI.
    /// </summary>
    public void UpdateMouseOver()
    {
        if (!Camera.main)
            return;

        RaycastHit hit;
        if (Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hit, 25.0f, LayerMask.GetMask("UI")))
        {
            mouseOver.x = (int)((hit.point.x / 2));
            mouseOver.y = (int)((hit.point.z / 2));
        }
        else
        {
            mouseOver.x = -1;
            mouseOver.y = -1;
        }
        Debug.Log(mouseOver.x);
        Debug.Log(mouseOver.y);
    }

    private IEnumerator FadeInPanel()
    {
        Color color = transparentPanel.color;
        float elapsed = 0f;
        float startAlpha = color.a;
        float targetAlpha = 1f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            color.a = Mathf.Lerp(startAlpha, targetAlpha, t);
            transparentPanel.color = color;
            yield return null;
        }
        color.a = targetAlpha;
        transparentPanel.color = color;
    }

    /// <summary>
    /// Shows the connect menu and hides the main menu.
    /// </summary>
    public void ConnectButton()
    {
        mainMenu.SetActive(false);
        connectMenu.SetActive(true);
    }

    /// <summary>
    /// Hosts a new server and connects as host client using Unity Relay.
    /// Called by 3D MenuObject "hostsign" - always creates PRIVATE lobby.
    /// </summary>
    public async void HostButton()
    {
        Debug.Log("[GameManager] HostButton clicked - Creating PRIVATE lobby...");
        
        // Play cheer sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayCheerSound();
        }
        
        // Save player name if provided
        if (nameInput != null && !string.IsNullOrEmpty(nameInput.text))
        {
            PlayerPrefs.SetString("PlayerName", nameInput.text);
            PlayerPrefs.Save();
            Debug.Log($"Saved player name: {nameInput.text}");
        }
        
        if (LobbyManager.Instance == null)
        {
            Debug.LogError("[GameManager] LobbyManager not found! Add LobbyManager to scene.");
            return;
        }
        
        try
        {
            // Create a private lobby (this calls RelayManager.CreateRelay() internally)
            string lobbyCode = await LobbyManager.Instance.CreatePrivateLobby("Quarto Private Match");
            
            if (string.IsNullOrEmpty(lobbyCode))
            {
                Debug.LogError("[GameManager] Failed to create private lobby");
                return;
            }
            
            Debug.Log($"[GameManager] Private lobby created with code: {lobbyCode}");
            
            // Display the lobby code in the UI
            if (joinCodeText != null)
            {
                joinCodeText.text = $"Lobby Code: {lobbyCode}";
                Debug.Log($"[GameManager] Lobby code displayed in UI: {joinCodeText.text}");
            }
            else
            {
                Debug.LogWarning("[GameManager] joinCodeText is NULL - lobby code won't be displayed in UI");
            }
            
            mainMenu.SetActive(false);
            serverMenu.SetActive(true);
        }
        catch (Exception e)
        {
            Debug.LogError($"[GameManager] Error in HostButton: {e.Message}\n{e.StackTrace}");
        }
    }

    /// <summary>
    /// Shows the how-to-play dialogue.
    /// </summary>
    public void HowToPlayButton()
    {
        dialogueIsReady = true;
        DialogueMenu.SetActive(true);
    }

    /// <summary>
    /// Connects to a server using the lobby code from the input field.
    /// Uses the new lobby system for better matchmaking.
    /// </summary>
    public async void ConnectToServerButton()
    {
        // Play cheer sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayCheerSound();
        }
        
        // Save player name if provided
        if (nameInput != null && !string.IsNullOrEmpty(nameInput.text))
        {
            PlayerPrefs.SetString("PlayerName", nameInput.text);
            PlayerPrefs.Save();
            Debug.Log($"Saved player name: {nameInput.text}");
        }
        
        if (LobbyManager.Instance == null)
        {
            Debug.LogError("[GameManager] LobbyManager not found! Add LobbyManager to scene.");
            return;
        }
        
        string lobbyCode = GameObject.Find("HostInput").GetComponent<TMP_InputField>().text;
        if (string.IsNullOrEmpty(lobbyCode))
        {
            Debug.Log("Please enter a lobby code");
            return;
        }
        
        Debug.Log($"Trying to join lobby: {lobbyCode}");
        bool success = await LobbyManager.Instance.JoinLobbyByCode(lobbyCode);
        
        if (success)
        {
            Debug.Log("[GameManager] Successfully joined lobby!");
            connectMenu.SetActive(false);
        }
        else
        {
            Debug.Log("[GameManager] Failed to join lobby - check code");
        }
    }

    // ==================== QUICK PLAY / LOBBY FEATURES ====================



    /// <summary>
    /// Hosts a PUBLIC game that anyone can quick join (no code needed)
    /// Can be used to switch from private to public
    /// </summary>
    public async void HostPublicGameButton()
    {
        Debug.Log("[GameManager] Host Public Game clicked");
        
        // Play cheer sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayCheerSound();
        }
        
        if (LobbyManager.Instance == null)
        {
            Debug.LogError("[GameManager] LobbyManager not found! Add LobbyManager to scene.");
            return;
        }
        
        // If switching from private to public, delete the old private lobby
        await LobbyManager.Instance.DeleteLobby();
        
        string relayCode = await LobbyManager.Instance.CreatePublicLobby("Quarto Public Match");
        
        if (!string.IsNullOrEmpty(relayCode))
        {
            Debug.Log($"[GameManager] Public game created! Players can Quick Join to find you.");
            
            // Update display
            if (joinCodeText != null)
            {
                joinCodeText.text = $"Hosting Public Game";
            }
        }
        else
        {
            Debug.LogError("[GameManager] Failed to create public game");
        }
    }

    /// <summary>
    /// Hosts a PRIVATE game that requires lobby code
    /// </summary>
    public async void HostPrivateGameButton()
    {
        Debug.Log("[GameManager] Host Private Game clicked");
        
        // Play cheer sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayCheerSound();
        }
        
        if (LobbyManager.Instance == null)
        {
            Debug.LogError("[GameManager] LobbyManager not found! Add LobbyManager to scene.");
            return;
        }
        
        string lobbyCode = await LobbyManager.Instance.CreatePrivateLobby("Quarto Private Match");
        
        if (!string.IsNullOrEmpty(lobbyCode))
        {
            Debug.Log($"[GameManager] Private lobby created! Lobby Code: {lobbyCode}");
            
            // Display lobby code for sharing
            if (joinCodeText != null)
            {
                joinCodeText.text = $"Lobby Code: {lobbyCode}";
            }
            
            connectMenu.SetActive(false);
        }
        else
        {
            Debug.LogError("[GameManager] Failed to create private game");
        }
    }

    /// <summary>
    /// Quick Join - searches for available public game, creates one if none found
    /// Clicking again cancels the search
    /// </summary>
    public async void QuickJoinButton()
    {
        Debug.Log("=== [GameManager] QuickJoinButton() METHOD TRIGGERED! ===");
        Debug.Log($"[GameManager] Button interactable state: {isSearchingForGame}");
        
        // If already searching, cancel the search
        if (isSearchingForGame)
        {
            Debug.Log("[GameManager] Canceling quick play search...");
            CancelQuickPlaySearch();
            return;
        }
        
        Debug.Log("[GameManager] Quick Play clicked - searching for games...");
        
        // Set search state
        isSearchingForGame = true;
        quickPlayCancellation = new CancellationTokenSource();
        
        // Update button text and font size
        if (quickPlayButtonText != null)
        {
            quickPlayButtonText.text = "Searching...";
            quickPlayButtonText.fontSize = 6;
        }
        
        // Play cheer sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayCheerSound();
        }
        
        if (LobbyManager.Instance == null)
        {
            Debug.LogError("[GameManager] LobbyManager not found! Add LobbyManager to scene.");
            ResetQuickPlayButton();
            return;
        }
        
        try
        {
            // Try to quick join an existing public lobby (with retries)
            bool success = false;
            int maxRetries = 10;
            int retryDelay = 5000; // milliseconds (5 seconds)
            
            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                if (attempt > 0)
                {
                    Debug.Log($"[GameManager] Retry {attempt}/{maxRetries} - searching for lobbies... (waiting 5 seconds)");
                    await Task.Delay(retryDelay);
                }
                
                // Check if cancelled during the delay
                if (quickPlayCancellation.Token.IsCancellationRequested)
                {
                    Debug.Log("[GameManager] Quick play was cancelled");
                    ResetQuickPlayButton();
                    return;
                }
                
                success = await LobbyManager.Instance.QuickJoinLobby();
                
                if (success)
                {
                    break; // Successfully joined!
                }
            }
            
            // Check if cancelled during the await
            if (quickPlayCancellation.Token.IsCancellationRequested)
            {
                Debug.Log("[GameManager] Quick play was cancelled");
                ResetQuickPlayButton();
                return;
            }
            
            if (success)
            {
                Debug.Log("[GameManager] Successfully joined a public game!");
                connectMenu.SetActive(false);
                ResetQuickPlayButton();
            }
            else
            {
                // No lobbies found - create a public lobby and wait for players
                Debug.Log("[GameManager] No available games found - creating public lobby...");
                
                string relayCode = await LobbyManager.Instance.CreatePublicLobby("Quarto Quick Play");
                
                // Check if cancelled during the await
                if (quickPlayCancellation.Token.IsCancellationRequested)
                {
                    Debug.Log("[GameManager] Quick play was cancelled during lobby creation");
                    ResetQuickPlayButton();
                    return;
                }
                
                if (!string.IsNullOrEmpty(relayCode))
                {
                    Debug.Log("[GameManager] Public lobby created - waiting for opponent...");
                    // Keep "Searching..." text active - player is now waiting for someone to join
                    // The lobby will automatically connect when someone joins via quick join
                }
                else
                {
                    Debug.LogError("[GameManager] Failed to create public lobby");
                    ResetQuickPlayButton();
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[GameManager] Quick play failed with error: {e.Message}");
            ResetQuickPlayButton();
        }
    }
    
    /// <summary>
    /// Cancels the ongoing quick play search
    /// </summary>
    public void CancelQuickPlaySearch()
    {
        if (isSearchingForGame && quickPlayCancellation != null)
        {
            Debug.Log("[GameManager] Quick play search cancelled by user");
            quickPlayCancellation.Cancel();
            ResetQuickPlayButton();
        }
    }
    
    /// <summary>
    /// Resets the quick play button text and state
    /// </summary>
    private void ResetQuickPlayButton()
    {
        isSearchingForGame = false;
        
        if (quickPlayButtonText != null)
        {
            quickPlayButtonText.text = "Quick Play";
            quickPlayButtonText.fontSize = 8;
        }
        
        if (quickPlayCancellation != null)
        {
            quickPlayCancellation.Dispose();
            quickPlayCancellation = null;
        }
    }

    /// <summary>
    /// Join using lobby code (for private lobbies)
    /// </summary>
    public async void JoinLobbyByCodeButton()
    {
        Debug.Log("[GameManager] Join by Lobby Code clicked");
        
        // Play cheer sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayCheerSound();
        }
        
        if (LobbyManager.Instance == null)
        {
            Debug.LogError("[GameManager] LobbyManager not found! Add LobbyManager to scene.");
            return;
        }
        
        string lobbyCode = GameObject.Find("HostInput").GetComponent<TMP_InputField>().text;
        if (string.IsNullOrEmpty(lobbyCode))
        {
            Debug.Log("[GameManager] Please enter a lobby code");
            return;
        }
        
        Debug.Log($"[GameManager] Attempting to join lobby: {lobbyCode}");
        bool success = await LobbyManager.Instance.JoinLobbyByCode(lobbyCode);
        
        if (success)
        {
            Debug.Log("[GameManager] Successfully joined lobby!");
            connectMenu.SetActive(false);
        }
        else
        {
            Debug.Log("[GameManager] Failed to join lobby - check code");
        }
    }

    // ==================== END QUICK PLAY / LOBBY FEATURES ====================

    /// <summary>
    /// Returns to the main menu and disconnects from network session.
    /// </summary>
    public void BackButton()
    {
        // Cancel any ongoing quick play search
        CancelQuickPlaySearch();
        
        mainMenu.SetActive(true);
        serverMenu.SetActive(false);
        connectMenu.SetActive(false);
        
        // Hide QuickPlayButton when returning to main menu
        if (quickPlayButton != null)
        {
            quickPlayButton.SetActive(false);
        }
        
        // Close the host menu and fade out panel
        if (hostMenu != null) hostMenu.SetActive(false);
        
        // Reset camera animations
        if (cameraAnimator != null)
        {
            cameraAnimator.SetBool("HostGame", false);
            cameraAnimator.SetBool("CameraZoom", false);
            cameraAnimator.SetBool("CameraHelp", false);
        }

        // Shutdown NetworkManager if connected
        if (Unity.Netcode.NetworkManager.Singleton != null && 
            (Unity.Netcode.NetworkManager.Singleton.IsServer || Unity.Netcode.NetworkManager.Singleton.IsClient))
        {
            Debug.Log("[GameManager] Shutting down network connection...");
            Unity.Netcode.NetworkManager.Singleton.Shutdown();
        }
    }

    /// <summary>
    /// Loads the main game scene.
    /// <summary>
    /// Starts the game by loading the Game scene for all networked clients.
    /// </summary>
    public void StartGame()
    {
        Debug.Log("[GameManager] StartGame() called!");
        Debug.Log($"[GameManager] Current scene: {SceneManager.GetActiveScene().name}");
        Debug.Log("[GameManager] Loading 'Game' scene...");
        
        try
        {
            // Use NetworkManager's scene management for proper network synchronization
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                Debug.Log("[GameManager] Server loading scene via NetworkManager.SceneManager");
                NetworkManager.Singleton.SceneManager.LoadScene("Game", LoadSceneMode.Single);
            }
            else
            {
                Debug.Log("[GameManager] Client - server should handle scene loading");
                // Client will automatically load the scene when server loads it
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[GameManager] Failed to load Game scene: {e.Message}");
        }
    }

    /// <summary>
    /// Starts a single-player game against the computer AI.
    /// The player will be WHITE and the computer will be BLACK.
    /// </summary>
    public void StartSinglePlayerGame()
    {
        Debug.Log("[GameManager] Starting single-player mode...");
        
        // Save player name if provided
        if (nameInput != null && !string.IsNullOrEmpty(nameInput.text))
        {
            PlayerPrefs.SetString("PlayerName", nameInput.text);
            PlayerPrefs.Save();
            Debug.Log($"Saved player name: {nameInput.text}");
        }
        
        // Select random computer opponent character (excluding player's choice)
        if (ComputerOpponentCharacter.Instance != null)
        {
            ComputerOpponentCharacter.Instance.SelectOpponentCharacter();
        }
        else
        {
            Debug.LogError("[GameManager] ComputerOpponentCharacter GameObject not found! Create an empty GameObject with ComputerOpponentCharacter script in your scene and configure the character lists.");
        }
        
        // Mark that we're in single-player mode
        PlayerPrefs.SetInt("IsSinglePlayer", 1);
        PlayerPrefs.Save();
        
        // Hide all menus
        mainMenu.SetActive(false);
        if (serverMenu) serverMenu.SetActive(false);
        if (connectMenu) connectMenu.SetActive(false);
        
        // Load the game scene
        SceneManager.LoadScene("Game");
    }

    /// <summary>
    /// Cancels the piece selection and notifies the board.
    /// </summary>
    public void CancelSelectPiece()
    {
        selectPieceMenu.SetActive(false);
        CheckersBoard GiveOppenentPiece = FindObjectOfType<CheckersBoard>();
        GiveOppenentPiece.CancelGivePiece();
    }

    /// <summary>
    /// Gives a piece to the opponent and switches camera back to main board.
    /// </summary>
    public void GivePiece()
    {
        selectPieceMenu.SetActive(false);
        Debug.Log("Give Piece");
        CheckersBoard GiveOppenentPiece = FindObjectOfType<CheckersBoard>();
        GiveOppenentPiece.GivePieceToOpponent();
        GiveOppenentPiece.SwitchCameraToMainBoard();
    }

    /// <summary>
    /// Switches from sideboard camera to main camera.
    /// </summary>
    public void ChangeCamera()
    {
        Debug.Log("CHANGE CAMERA function called.");
        selectPieceMenu.SetActive(false);

        CheckersBoard checkersBoard = FindObjectOfType<CheckersBoard>();
        checkersBoard.SwitchToSideBoardCamera();

        sideboardCamera.gameObject.SetActive(false);
        mainCamera.gameObject.SetActive(true);

        Debug.Log($"AFTER Camera Switch: Main Camera active = {mainCamera.gameObject.activeSelf}, Sideboard Camera active = {sideboardCamera.gameObject.activeSelf}");
    }

    /// <summary>
    /// Switches from main camera to sideboard camera.
    /// </summary>
    public void ChangeCameraBack()
    {
        Debug.Log("CHANGE CAMERA function called.");
        selectPieceMenu.SetActive(true);

        CheckersBoard checkersBoard = FindObjectOfType<CheckersBoard>();
        // checkersBoard.SwitchToSideBoardCamera();

        sideboardCamera.gameObject.SetActive(true);
        mainCamera.gameObject.SetActive(false);

        Debug.Log($"AFTER Camera Switch: Main Camera active = {mainCamera.gameObject.activeSelf}, Sideboard Camera active = {sideboardCamera.gameObject.activeSelf}");
    }
}
