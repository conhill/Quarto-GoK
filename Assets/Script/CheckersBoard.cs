using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Unity.Netcode;
using Quarto.CustomCursor;

public struct SideboardOrder : INetworkSerializable
{
    public int[] ids;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        int length = ids != null ? ids.Length : 0;
        serializer.SerializeValue(ref length);
        if (serializer.IsReader)
            ids = new int[length];
        for (int i = 0; i < length; i++)
        {
            int v = serializer.IsReader ? 0 : ids[i];
            serializer.SerializeValue(ref v);
            if (serializer.IsReader)
                ids[i] = v;
        }
    }
}

public class CheckersBoard : NetworkBehaviour{
        [Header("Piece Height Offsets - Sideboard")]
        public float sideboardTallPieceYOffset = 0.0000043f;   // Tune in Inspector - raises tall pieces on sideboard
        public float sideboardShortPieceYOffset = 0.000015f;  // Tune in Inspector - raises short pieces on sideboard
        
        [Header("Piece Height Offsets - Main Board")]
        public float boardTallPieceYOffset = 0.0000043f;   // Tune in Inspector - raises tall pieces on main board
        public float boardShortPieceYOffset = 0.000015f;  // Tune in Inspector - raises short pieces on main board
    public static CheckersBoard Instance { set; get; }

    public enum GameState
    {
        WaitingForPlayers,
        SelectingPiece,
        PlacingPiece,
        GameOver
    }
    public Piece[,] pieces = new Piece[4, 4];
    public Piece[,] sideBoard = new Piece[2, 8];

    // Prefabs
    public GameObject selectPieceMenu;
    public TMPro.TMP_Text selectPieceCharacteristicsText;
    public GameObject whitePiecePrefab;
    public GameObject blackPiecePrefab;

    public Camera mainCamera;
    public Camera sideboardCamera;
    private Camera activeCamera;

    // Piece Prefabs
    public GameObject whiteTallCircleSolid;
    public GameObject whiteShortCircleSolid;
    public GameObject whiteTallSquareSolid;
    public GameObject whiteShortSquareSolid;
    public GameObject whiteTallCircleHollow;
    public GameObject whiteShortCircleHollow;
    public GameObject whiteTallSquareHollow;
    public GameObject whiteShortSquareHollow;
    public GameObject blackTallCircleSolid;
    public GameObject blackShortCircleSolid;
    public GameObject blackTallSquareSolid;
    public GameObject blackShortSquareSolid;
    public GameObject blackTallCircleHollow;
    public GameObject blackShortCircleHollow;
    public GameObject blackTallSquareHollow;
    public GameObject blackShortSquareHollow;

    public bool isWhite;
    public bool isWhiteTurn;
    public bool whiteSelectingPiece;
    public bool blackSelectingPiece;
    public bool whitePlacingPiece;
    public bool blackPlacingPiece;

    public Transform pieceContainer;
    
    // Cooldown to prevent accidental selection after placing piece
    private float selectionCooldown = 0f;
    private const float SELECTION_COOLDOWN_TIME = 0.3f; // 300ms delay

    private bool isTurnOne;
    private Vector3 boardOffset = new Vector3(-2.0f, 0, -2.0f);
    private Vector3 sideBoardOffset = new Vector3(-2f, 0, -3.5f);
    // pieceOffset X moved negative so sideboard items sit on the left side of the board
    private Vector3 pieceOffset = new Vector3(-10f, 0.7f, -1f);
    private Vector3 placePieceOffset = new Vector3(-1.1f, 0.7f, -1.0f);
    private Vector3 shortPieceHeightOffset = new Vector3(0f, -0.7f, 0f);

    private Vector2 mouseOver;
    private Vector2 sideBoardMouseOver;
    private Piece hoveredPieceName;
    private Vector3 boardTruePosition;
    private Piece selectedPiece;
    private List<Piece> forcedPieces;
    private Vector2 startDrag;
    private Vector2 endDrag;
    private Vector2 selectedPieceOrigin;

    public GameObject shaderViewEmpty;
    // private Client client; // Removed - using NGO RPCs instead
    private bool isFirstTurn = true;
    public Animator cameraAnimator;

    public Canvas turnActionCanvas;

    public TextMeshProUGUI turnActionText;
    
    // Victory/Loss UI - Assign in Inspector:
    // Create a Panel GameObject with a TextMeshProUGUI child for the result message
    public GameObject victoryPanel;
    public TextMeshProUGUI victoryText;
    public GameObject rematchButton; // Assign your rematch button in Inspector
    public TextMeshProUGUI rematchButtonText; // Assign the Text component of the rematch button

    private Piece pendingGivenPiece;
    private bool lastGameResult; // true = player won, false = player lost

    public Transform chatMessageContainer;
    public GameObject messagePrefab;

    // Removed: NetworkVariable<int[,]> boardState - multi-dimensional arrays not supported
    // Using NetworkVariable<BoardState> networkBoard instead
    public NetworkVariable<bool> isNetworkWhiteTurn = new NetworkVariable<bool>(true);
    public NetworkVariable<GameState> gameState = new NetworkVariable<GameState>(GameState.WaitingForPlayers);

    // Add these fields at the top of the class for highlighting winning pieces
    public GameObject winningHighlightPrefab; // Assign a glowing circle prefab in Inspector
    private List<GameObject> winningHighlights = new List<GameObject>();
    private List<Piece> winningPieces = new List<Piece>();
    private string winningAttribute = ""; // Stores which attribute won (e.g., "TALL", "WHITE", "SOLID", "SQUARE")

    // Audio fields for piece dragging sounds
    [Header("Audio Settings")]
    public AudioClip pieceDragSound; // Wood grinding sound (looping recommended)
    public AudioClip pieceLeavesBoardSound; // Sound when cursor leaves board
    public AudioClip pieceEntersBoardSound; // Optional: sound when cursor enters board
    public AudioClip placingPhaseMusic; // Music that plays during the placing phase (INTENSE music)
    public AudioClip battleMusic; // Overarching battle music that plays throughout the game
    public AudioClip turnChangeSound; // Sound effect that plays when turn changes
    public AudioClip endGameMusic; // Music that plays when the game ends (replaces battle music)
    
    private AudioSource dragAudioSource;
    private AudioSource placingMusicSource; // For intense music during piece placement
    private AudioSource battleMusicSource; // For battle music
    private bool isCurrentlyOnBoard = false; // Track if cursor was on board last frame
    
    // Camera zoom variables
    [Header("Camera Zoom Settings")]
    public float targetSideboardZoom = 5f;
    public float normalSideboardZoom = 5f;
    public float zoomedSideboardZoom = 3.5f;
    public float targetBoardZoom = 60f; // Field of View - higher = zoomed out
    public float normalBoardZoom = 60f; // Normal FOV
    public float zoomedBoardZoom = 23f; // Zoomed in FOV (lower = more zoom)
    public float zoomSpeed = 20f; // Faster zoom speed for more noticeable effect

    // Small positional corrections (tweak in Inspector if pieces land slightly off)
    [Header("Position Corrections")]
    public float boardXOffsetAdjustment = 0f;
    public float sideboardXOffsetAdjustment = -0.01f;
    // Absolute X to place sideboard pieces at (useful when board root transforms vary)
    public float sideboardAbsoluteX = -0.01f;

        [Header("Sideboard Placement")]
        public float sideboardRowSpacing = 2.0f;   // Spacing between the two rows (X direction)
        public float sideboardColSpacing = 2.0f;   // Spacing between columns (Z direction)

    private void Start()
    {
        Instance = this;
        
        // Initialize camera zoom to normal size
        if (mainCamera != null)
        {
            mainCamera.fieldOfView = normalBoardZoom;
        }
        if (sideboardCamera != null)
        {
            sideboardCamera.orthographicSize = normalSideboardZoom;
        }
        
        // Stop menu music when game starts
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopMenuMusic();
        }

        /*** Start game selection for single player mode ***/
        // turn on SelectScreen and SelectCamera
        // make sure Select Camera is active and Main Camera is inactive
        // wait for player to select game mode
        // StartGame button - generate board and pieces and begin game
        // Arcade button = Start 5 rounds vs AI.
        // Arcade mode - Disable StartScreen and its buttons - Enable ArcadeScreen and its buttons
        // ArcadeScreen has player character image in PlayerChar Raw Image. 
        // ArcadeScreen has a text display for current round (Difficulty TMP Text) and opponent (OppName TMP Text).
        // Arcade Opponents spawn prefab at CurrOpp empty game object for enemy character in OpponentChar Raw Image. (similar to reaction bubbles)
        // The next 4 characters to play against are loaded above.
        // As the player wins rounds, advance to next opponent until all 5 are beaten or player loses.

        // What we are going to need
        // Isolate the Start Game logic to a callable function that can be called from StartGame button or Arcade mode.
        // Track current round and opponent in Arcade mode.
        // Make sure this new single game and arcade mode do not affect multiplayer mode.

        
        // Initialize game state (don't assign colors yet - wait for OnNetworkSpawn)
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        isTurnOne = true;
        forcedPieces = new List<Piece>();
        selectPieceMenu.SetActive(false);
        
        // Hide victory panel at start
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }
        
        // Setup audio source for drag sounds
        dragAudioSource = gameObject.AddComponent<AudioSource>();
        dragAudioSource.loop = true; // Loop the grinding sound
        dragAudioSource.playOnAwake = false;
        dragAudioSource.volume = 0.3f; // Adjust volume (0.0 to 1.0)
        if (pieceDragSound != null)
        {
            dragAudioSource.clip = pieceDragSound;
        }
        
        // Setup audio source for placing phase music
        placingMusicSource = gameObject.AddComponent<AudioSource>();
        placingMusicSource.loop = true; // Loop the music
        placingMusicSource.playOnAwake = false;
        placingMusicSource.volume = 0.2f; // Lower volume for background music
        if (placingPhaseMusic != null)
        {
            placingMusicSource.clip = placingPhaseMusic;
        }
        
        // Setup audio source for battle music (overarching background music)
        battleMusicSource = gameObject.AddComponent<AudioSource>();
        battleMusicSource.loop = true; // Loop the battle music
        battleMusicSource.playOnAwake = false;
        battleMusicSource.volume = 0.15f; // Background volume (lowered)
        if (battleMusic != null)
        {
            battleMusicSource.clip = battleMusic;
            // Don't play immediately - wait for game to start via StartSinglePlayerGameRound() or StartMultiplayerGame()
            Debug.Log("[CheckersBoard] Battle music ready (will start when game begins)");
        }
        
        GenerateBoard();
        
        // Check if we're in single-player mode
        bool isSinglePlayer = PlayerPrefs.GetInt("IsSinglePlayer", 0) == 1;
        
        if (isSinglePlayer)
        {
            Debug.Log("[CheckersBoard] Single-player mode detected!");
            
            // Clear the single-player flag
            PlayerPrefs.SetInt("IsSinglePlayer", 0);
            PlayerPrefs.Save();
            
            // Set up single-player game
            // WHITE (player) starts by selecting a piece to give to BLACK (AI)
            isWhite = true; // Player is always white
            whiteSelectingPiece = true; // Player starts by selecting
            blackSelectingPiece = false;
            whitePlacingPiece = false;
            blackPlacingPiece = false;
            isWhiteTurn = true; // White's turn to select a piece
            
            // Enable the AI opponent
            if (ComputerOpponent.Instance != null)
            {
                ComputerOpponent.Instance.SetEnabled(true);
            }
            
            UpdateTurnActionUI();
            return; // Skip network initialization
        }
        
        // Check if we're in single-player debug mode (no NetworkManager)
        if (NetworkManager.Singleton == null)
        {
            
            // Default to white player in debug mode
            isWhite = true;
            whiteSelectingPiece = true;
            blackSelectingPiece = false;
            isWhiteTurn = true;
            
            // Initialize a default NetworkVariable value
            isNetworkWhiteTurn = new NetworkVariable<bool>(true);
            
            UpdateTurnActionUI();
        }
        else
        {
            // Start checking for network initialization
            StartCoroutine(WaitForNetworkInitialization());
        }
    }
    
    private System.Collections.IEnumerator WaitForNetworkInitialization()
    {
        // Wait until we're spawned on the network
        while (!IsSpawned)
        {
            yield return null;
        }
        
        Debug.Log("[CheckersBoard] Network is ready! Initializing player roles...");
        InitializePlayerRole();
    }
    
    private void InitializePlayerRole()
    {
        Debug.Log($"[CheckersBoard] InitializePlayerRole - IsServer={IsServer}, IsHost={IsHost}, IsClient={IsClient}");
        
        // Disable SelectScreen for multiplayer games
        if (SelectScreenManager.Instance != null)
        {
            SelectScreenManager.Instance.gameObject.SetActive(false);
            Debug.Log("[CheckersBoard] SelectScreen disabled for multiplayer game");
        }
        
        // Start battle music for multiplayer
        if (battleMusicSource != null && battleMusic != null && !battleMusicSource.isPlaying)
        {
            battleMusicSource.Play();
            Debug.Log("[CheckersBoard] Battle music started for multiplayer game");
        }
        
        // Determine player color based on network role
        isWhite = IsHost; // Host is white, client is black
        Debug.Log($"[CheckersBoard] Player color assigned: {(isWhite ? "WHITE (Host)" : "BLACK (Client)")}");
        
        // Only the server sets the initial turn
        if (IsServer)
        {
            isNetworkWhiteTurn.Value = true; // White (host) starts
        }
        
        // Set local state based on player color
        if (isWhite)
        {
            // White (host) starts by selecting a piece for black
            whiteSelectingPiece = true;
            blackSelectingPiece = false;
            whitePlacingPiece = false;
            blackPlacingPiece = false;
            isWhiteTurn = true;
        }
        else
        {
            // Black (client) starts by waiting for white to select a piece
            whiteSelectingPiece = false;
            blackSelectingPiece = false; // NOT selecting - waiting!
            whitePlacingPiece = false;
            blackPlacingPiece = false;
            isWhiteTurn = false;
        }
        
        // Update UI now that we know our color
        UpdateTurnActionUI();
    }
    
    /// <summary>
    /// Starts a single-player game round (can be called from SelectScreen or Arcade Mode)
    /// </summary>
    public void StartSinglePlayerGameRound()
    {
        Debug.Log("[CheckersBoard] StartSinglePlayerGameRound called");
        
        // Start battle music (reset clip first in case endGameMusic was playing)
        if (battleMusicSource != null && battleMusic != null)
        {
            battleMusicSource.Stop(); // Stop any current music
            battleMusicSource.clip = battleMusic; // Set to battle music
            battleMusicSource.Play();
            Debug.Log("[CheckersBoard] Battle music started");
        }
        
        // Set single-player mode flag
        PlayerPrefs.SetInt("IsSinglePlayer", 1);
        PlayerPrefs.Save();
        
        // Set up single-player game
        isWhite = true; // Player is always white
        whiteSelectingPiece = true; // Player starts by selecting
        blackSelectingPiece = false;
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        isWhiteTurn = true; // White's turn to select a piece
        isFirstTurn = true;
        
        // Reset game state
        if (gameState != null)
        {
            gameState.Value = GameState.SelectingPiece;
        }
        
        // Clear any existing pieces
        DestroyAllPiecesAndHighlights();
        
        // Generate fresh board
        GenerateBoard();
        
        // Enable the AI opponent
        if (ComputerOpponent.Instance != null)
        {
            ComputerOpponent.Instance.SetEnabled(true);
        }
        else
        {
            Debug.LogError("[CheckersBoard] ComputerOpponent.Instance is null!");
        }
        
        // Switch to sideboard for piece selection
        SwitchCameraToSideboard();
        
        // Update UI
        UpdateTurnActionUI();
        
        Debug.Log("[CheckersBoard] Single-player game round started successfully");
    }

    public void Update()
    {
        UpdateMouseOver();
        UpdateSideBoardMouseOver();
        UpdateSideboardCameraZoom(); // Add camera zoom based on mouse hover
        UpdateBoardCameraZoom(); // Add camera zoom when dragging piece on board
        
        // Update selection cooldown timer
        if (selectionCooldown > 0)
        {
            selectionCooldown -= Time.deltaTime;
        }

        int x = (int)mouseOver.x;
        int y = (int)mouseOver.y;
        int x2 = (int)sideBoardMouseOver.x;
        int y2 = (int)sideBoardMouseOver.y;
        
        // Control cursor visibility based on active camera
        if (mainCamera != null && mainCamera.gameObject.activeSelf)
        {
            // SPECIAL CASE: Show sprite cursor during game over (victory screen)
            if (gameState.Value == GameState.GameOver)
            {
                if (CursorControllerComplex.Instance != null)
                {
                    CursorControllerComplex.Instance.SetToMode(ModeOfCursor.Default);
                }
            }
            else
            {
                // Main board is active during gameplay - hide cursor (just show dragged piece)
                if (CursorControllerComplex.Instance != null)
                {
                    CursorControllerComplex.Instance.ResetToSystemCursor();
                }
            }
        }
        else if (sideboardCamera != null && sideboardCamera.gameObject.activeSelf)
        {
            // Sideboard is active - show custom sprite cursor
            if (CursorControllerComplex.Instance != null)
            {
                CursorControllerComplex.Instance.SetToMode(ModeOfCursor.Default);
            }
        }

        if (isNetworkWhiteTurn.Value)
        {
            if (isFirstTurn)
            {
                SwitchCameraToSideboard();
                isFirstTurn = false;
            }

            if (whitePlacingPiece && selectedPiece != null && !isTurnOne)
            {
                // Debug.Log("in piece drag for white");
                UpdatePieceDrag(selectedPiece);
            }
            if (Input.GetMouseButtonDown(0) && whitePlacingPiece)
            {
                // Only attempt move if hovering over valid board position
                if (x >= 0 && x < 4 && y >= 0 && y < 4)
                {
                    // When placing, use sideboard coords as source (x1,y1) and board coords as destination (x2,y2)
                    TryMove((int)selectedPieceOrigin.x, (int)selectedPieceOrigin.y, x, y);
                }
            }
            if (Input.GetMouseButtonDown(0) && whiteSelectingPiece)
            {
                // Only allow selection if no piece is currently selected AND cooldown expired
                if (hoveredPieceName && selectedPiece == null && selectionCooldown <= 0)
                {
                    SelectPiece(x2, y2);
                }
            }
        }
        else
        {
            if (isFirstTurn)
            {
                SwitchCameraToMainBoard();
                isFirstTurn = false;
            }
            if (blackPlacingPiece && selectedPiece != null)
            {
                UpdatePieceDrag(selectedPiece);
            }
            if (Input.GetMouseButtonDown(0) && blackPlacingPiece)
            {
                // Only attempt move if hovering over valid board position
                if (x >= 0 && x < 4 && y >= 0 && y < 4)
                {
                    Debug.Log("Try Move call");
                    // When placing, use sideboard coords as source (x1,y1) and board coords as destination (x2,y2)
                    TryMove((int)selectedPieceOrigin.x, (int)selectedPieceOrigin.y, x, y);
                }
            }
            if (Input.GetMouseButtonDown(0) && blackSelectingPiece)
            {
                // Only allow selection if no piece is currently selected AND cooldown expired
                if (hoveredPieceName && selectedPiece == null && selectionCooldown <= 0)
                {
                    SelectPiece(x2, y2);
                }
            }
        }
    }

    // --- Camera Zoom ---
    // Smooth camera zoom when hovering over sideboard
    private void UpdateSideboardCameraZoom()
    {
        // Only zoom when sideboard camera is active
        if (activeCamera != sideboardCamera || sideboardCamera == null)
            return;
            
        bool isHoveringSideboard = hoveredPieceName != null; // Use existing hover detection
        
        // Set target zoom based on hover state
        targetSideboardZoom = isHoveringSideboard ? zoomedSideboardZoom : normalSideboardZoom;
        
        // Smoothly interpolate to target
        sideboardCamera.orthographicSize = Mathf.Lerp(
            sideboardCamera.orthographicSize,
            targetSideboardZoom,
            Time.deltaTime * zoomSpeed
        );
    }
    
    // Smooth camera zoom for main board when hovering or dragging piece
    private void UpdateBoardCameraZoom()
    {
        // Only zoom when main camera is active
        if (activeCamera != mainCamera || mainCamera == null)
        {
            if (Input.GetKey(KeyCode.LeftShift))
            {
                Debug.Log($"[BoardZoom] EXITING EARLY - activeCamera is not mainCamera or mainCamera is null");
            }
            return;
        }
        
        // Check if hovering over the board - ONLY zoom when cursor is on board
        bool isHoveringBoard = mouseOver.x >= 0 && mouseOver.x < 4 && mouseOver.y >= 0 && mouseOver.y < 4;

        // Zoom in ONLY when hovering board (resets when cursor leaves)
        float previousTarget = targetBoardZoom;
        targetBoardZoom = isHoveringBoard ? zoomedBoardZoom : normalBoardZoom;
        // Smoothly interpolate to target
        float previousZoom = mainCamera.fieldOfView;
        mainCamera.fieldOfView = Mathf.Lerp(
            mainCamera.fieldOfView,
            targetBoardZoom,
            Time.deltaTime * zoomSpeed
        );
    }
    
    // --- Camera Functions ---
    public void SwitchCameraToSideboard()
    {
        // if (isFirstTurn)
        // {
        if (mainCamera && mainCamera.gameObject)
        {
            mainCamera.gameObject.SetActive(false);
        }
        if (sideboardCamera)
        {
            // Clean up ANY selection state when switching to sideboard
            if (selectedPiece != null)
            {
                Debug.Log($"[SwitchCameraToSideboard] Clearing selected piece: {selectedPiece.name}");
                selectedPiece = null;
            }
            
            if (pendingGivenPiece != null)
            {
                Debug.Log($"[SwitchCameraToSideboard] Clearing pending given piece: {pendingGivenPiece.name}");
                pendingGivenPiece = null;
            }
            
            // Hide the "Give Piece to Opponent" button
            selectPieceMenu.SetActive(false);
            
            sideboardCamera.gameObject.SetActive(true);
            activeCamera = sideboardCamera;
            
            // Update canvas to follow sideboard camera
            if (turnActionCanvas != null)
            {
                turnActionCanvas.worldCamera = sideboardCamera;
            }
        }
        // }
    }

    void UpdateTurnActionUI()
    {
        if (turnActionText == null)
        {
            Debug.LogWarning("[UpdateTurnActionUI] turnActionText is null!");
            return;
        }

        // Don't update UI if game is over - preserve victory/defeat message
        if (gameState.Value == GameState.GameOver)
        {
            Debug.Log("[UpdateTurnActionUI] Game is over - preserving victory message");
            return;
        }

        // Placing piece
        if ((isWhite && whitePlacingPiece) || (!isWhite && blackPlacingPiece))
        {
            turnActionText.SetText("Place a Piece");
        }
        // Selecting piece for opponent
        else if ((isWhite && whiteSelectingPiece) || (!isWhite && blackSelectingPiece))
        {
            turnActionText.SetText("Select a Piece for Opponent");
        }
        // Waiting for opponent to select a piece for you
        else if ((isWhite && blackSelectingPiece) || (!isWhite && whiteSelectingPiece))
        {
            turnActionText.SetText("Waiting for opponent to select a piece...");
        }
        // Waiting for opponent to place a piece
        else if ((isWhite && blackPlacingPiece) || (!isWhite && whitePlacingPiece))
        {
            turnActionText.SetText("Waiting for opponent to place a piece...");
        }
        else
        {
            turnActionText.SetText("Opponent is taking their turn...");
        }
    }

    public void SwitchCameraToMainBoard()
    {
        if (sideboardCamera != null) sideboardCamera.gameObject.SetActive(false);
        if (mainCamera != null) mainCamera.gameObject.SetActive(true);
        activeCamera = mainCamera;
        
        Debug.Log($"[SwitchCameraToMainBoard] Switched to MAIN BOARD camera - cursor should be HIDDEN");

        if (turnActionCanvas != null)
            turnActionCanvas.worldCamera = mainCamera;
    }
    
    // Public method to get the currently active camera for other systems
    public Camera GetActiveCamera()
    {
        return activeCamera;
    }

    public void SwitchToSideBoardCamera()
    {
        sideboardCamera.gameObject.SetActive(true);
        mainCamera.gameObject.SetActive(false);
        selectPieceMenu.SetActive(false);
        activeCamera = sideboardCamera;

        if (turnActionCanvas != null)
            turnActionCanvas.worldCamera = sideboardCamera;
    }

    // --- Mouse/Selection Functions ---
    public void UpdateMouseOver()
    {
        // Use mainCamera directly when checking board position
        if (!mainCamera)
        {
            return;
        }

        RaycastHit hit;
        if (Physics.Raycast(mainCamera.ScreenPointToRay(Input.mousePosition), out hit, 100.0f, LayerMask.GetMask("Board")))
        {
            mouseOver.x = (int)((hit.point.x / 2) - boardOffset.x);
            mouseOver.y = (int)((hit.point.z / 2) - boardOffset.z);
            boardTruePosition.x = (int)(hit.point.x - 0.75);
            boardTruePosition.z = (int)(hit.point.z);
            
            // Debug logging to see what's happening
            if (Input.GetKey(KeyCode.LeftShift))
            {
                Debug.Log($"[UpdateMouseOver] Hit point: {hit.point}, mouseOver: ({mouseOver.x}, {mouseOver.y})");
            }
        }
        else
        {
            mouseOver.x = -1;
            mouseOver.y = -1;
            
            // Debug when raycast fails
            if (Input.GetKey(KeyCode.LeftShift))
            {
                Debug.Log($"[UpdateMouseOver] Raycast MISSED the board! Camera: {mainCamera.name}, Active: {mainCamera.gameObject.activeSelf}");
            }
        }

        if (mouseOver.x >= 4 || mouseOver.y >= 4 || mouseOver.x < 0 || mouseOver.y < 0)
        {
            mouseOver.x = -1;
            mouseOver.y = -1;
        }
    }

    public void UpdateSideBoardMouseOver()
    {
        if (!sideboardCamera)
            return;

        RaycastHit hit;
        Ray ray = sideboardCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out hit, 50.0f, LayerMask.GetMask("Default")))
        {
            GameObject hitObject = hit.collider.gameObject;
            Piece piece = hitObject.GetComponent<Piece>();
            if (piece != null)
            {
                hoveredPieceName = piece;
                sideBoardMouseOver.x = (int)((hit.point.x) - sideBoardOffset.x);
                sideBoardMouseOver.y = (int)((hit.point.z) - sideBoardOffset.z);
                
                // Update cursor to hover mode when over a selectable piece
                if (CursorControllerComplex.Instance != null)
                {
                    // Only show hover cursor if we're in selecting mode and no piece is selected
                    bool isSelecting = (isWhite && whiteSelectingPiece) || (!isWhite && blackSelectingPiece);
                    if (isSelecting && selectedPiece == null)
                    {
                        CursorControllerComplex.Instance.SetToMode(ModeOfCursor.Hover);
                    }
                }
            }
            else
            {
                sideBoardMouseOver.x = -1;
                sideBoardMouseOver.y = -1;
                hoveredPieceName = null;
                
                // Reset to default cursor when not over a piece
                if (CursorControllerComplex.Instance != null)
                {
                    CursorControllerComplex.Instance.SetToMode(ModeOfCursor.Default);
                }
            }
        }
        else
        {
            sideBoardMouseOver.x = -1;
            sideBoardMouseOver.y = -1;
            hoveredPieceName = null;
            
            // Reset to default cursor when not hitting anything
            if (CursorControllerComplex.Instance != null)
            {
                CursorControllerComplex.Instance.SetToMode(ModeOfCursor.Default);
            }
        }
    }

    private void UpdatePieceDrag(Piece p)
    {
        if (!activeCamera)
        {
            Debug.LogWarning("[UpdatePieceDrag] activeCamera is null! Cannot drag piece.");
            return;
        }

        if (p == null)
        {
            Debug.LogWarning("[UpdatePieceDrag] Piece is null!");
            return;
        }

        // Check if this is the local player's turn to place
        bool isMyTurnToPlace = (isWhite && whitePlacingPiece) || (!isWhite && blackPlacingPiece);

        RaycastHit hit;
        Ray ray = activeCamera.ScreenPointToRay(Input.mousePosition);
        
        // Try to raycast to the board to follow the mouse ON the board
        if (Physics.Raycast(ray, out hit, 100.0f, LayerMask.GetMask("Board")))
        {
            // Cursor is OVER the board - piece follows the board surface
            p.transform.position = hit.point + Vector3.up;
            
            // Keep piece upright with correct rotation (270 on X-axis)
            p.transform.rotation = Quaternion.Euler(270, 0, 0);
            
            // CURSOR: Hide cursor when piece is on the board
            if (CursorControllerComplex.Instance != null)
            {
                CursorControllerComplex.Instance.HideCursor();
            }
            
            // Audio: Only play sounds if it's this player's turn to place
            if (isMyTurnToPlace)
            {
                // Start playing drag sound if not already playing
                if (!isCurrentlyOnBoard)
                {
                    isCurrentlyOnBoard = true;
                    
                    // Play enter board sound (optional)
                    if (pieceEntersBoardSound != null)
                    {
                        AudioSource.PlayClipAtPoint(pieceEntersBoardSound, p.transform.position, 0.5f);
                    }
                    
                    // Start looping drag sound
                    if (dragAudioSource != null && pieceDragSound != null && !dragAudioSource.isPlaying)
                    {
                        dragAudioSource.Play();
                    }
                }
            }
        }
        else
        {
            // Cursor is OFF the board - show piece next to cursor in screen space
            
            // CURSOR: Show sprite cursor when piece is off the board
            if (CursorControllerComplex.Instance != null)
            {
                CursorControllerComplex.Instance.ShowCursorOffBoard();
            }
            
            // Audio: Only play sounds if it's this player's turn to place
            if (isMyTurnToPlace)
            {
                // Stop drag sound and play "leaves board" sound
                if (isCurrentlyOnBoard)
                {
                    isCurrentlyOnBoard = false;
                    
                    // Stop the drag grinding sound
                    if (dragAudioSource != null && dragAudioSource.isPlaying)
                    {
                        dragAudioSource.Stop();
                    }
                    
                    // Play "leaves board" sound effect
                    if (pieceLeavesBoardSound != null)
                    {
                        AudioSource.PlayClipAtPoint(pieceLeavesBoardSound, p.transform.position, 0.5f);
                    }
                }
            }
            
            // Get mouse position in screen space
            Vector3 mousePos = Input.mousePosition;
            
            // Position piece at a fixed distance from camera following mouse
            float distanceFromCamera = 5f; // Distance from camera in world units
            mousePos.z = distanceFromCamera;
            Vector3 worldPos = activeCamera.ScreenToWorldPoint(mousePos);
            
            p.transform.position = worldPos;
            
            // Keep piece upright with correct rotation (270 on X-axis)
            p.transform.rotation = Quaternion.Euler(270, 0, 0);
        }
    }

    private void StopDragAudio()
    {
        // Stop drag audio and reset state
        if (dragAudioSource != null && dragAudioSource.isPlaying)
        {
            dragAudioSource.Stop();
        }
        
        // Stop placing phase music when piece is placed
        if (placingMusicSource != null && placingMusicSource.isPlaying)
        {
            placingMusicSource.Stop();
            Debug.Log("[StopDragAudio] Stopped placing phase music");
        }
        
        // Resume battle music when placing phase ends
        if (battleMusicSource != null && !battleMusicSource.isPlaying && battleMusic != null)
        {
            battleMusicSource.UnPause();
            Debug.Log("[StopDragAudio] Resumed battle music");
        }
        
        isCurrentlyOnBoard = false;
    }

    private void StartPlacingMusic()
    {
        // Pause battle music when placing phase starts
        if (battleMusicSource != null && battleMusicSource.isPlaying)
        {
            battleMusicSource.Pause();
            Debug.Log("[StartPlacingMusic] Paused battle music");
        }
        
        // Start intense placing phase music
        if (placingMusicSource != null && placingPhaseMusic != null && !placingMusicSource.isPlaying)
        {
            placingMusicSource.Play();
            Debug.Log("[StartPlacingMusic] Started placing phase music (INTENSE)");
        }
    }

    private void PlayTurnChangeSound()
    {
        // Play turn change sound effect
        if (turnChangeSound != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(turnChangeSound, Camera.main.transform.position, 0.5f);
        }
        else if (turnChangeSound != null)
        {
            // Fallback: play at origin if camera not available yet
            AudioSource.PlayClipAtPoint(turnChangeSound, Vector3.zero, 0.5f);
        }
    }

    // --- Piece Selection and Placement ---
    private void SelectPiece(int x, int y)
    {
            isTurnOne = false;
            Debug.Log("Attempting to select x: " + x + " : " + y);

            Piece p = hoveredPieceName;
        if (p != null)
        {
            selectedPiece = p;
            selectedPieceOrigin = new Vector2(p.x, p.y);
            Debug.Log($"[Select] Selected piece at sideBoard[{p.x},{p.y}] which is '{p.name}'");

            // Update TMP UI with the selected piece's characteristics
            if (selectPieceCharacteristicsText != null && selectedPiece != null)
            {
                selectPieceCharacteristicsText.text = selectedPiece.GetCharacteristics();
            }

            // Hide the piece from the sideboard immediately after selection
            selectedPiece.gameObject.SetActive(false);
            
            Transform imageTargetTransform = GameObject.Find("3DPiece")?.transform;
            if (imageTargetTransform != null)
            {
                // Destroy any existing preview in 3DPiece
                foreach (Transform child in imageTargetTransform)
                {
                    GameObject.Destroy(child.gameObject);
                }
                // Use the SELECTED piece's name (not the hovered name)
                string pieceName = selectedPiece.name.Replace("(Clone)", "").Trim();
                Debug.Log($"[SelectPiece] Creating UIPiece from: '{pieceName}' for 3DPiece preview");
                GameObject UIPiece = InstantiatePrefabFromName(pieceName, Vector3.zero, null);
                if (UIPiece != null && imageTargetTransform != null)
                {
                    // Set parent with worldPositionStays = true to preserve world transform
                    UIPiece.transform.SetParent(imageTargetTransform, true);
                }
                if (UIPiece == null)
                {
                    Debug.LogError("[SelectPiece] Failed to instantiate UIPiece!");
                    return;
                }
                UIPiece.layer = 8;
                UIPiece.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                
                // Scale: tall pieces need 120z to match sideboard proportions (sideboard: 0.05, 0.05, 3 vs short: 0.05, 0.05, 1.5 = 2x ratio)
                float zScale = pieceName.ToLower().Contains("tall") ? 120f : 60f;
                UIPiece.transform.localScale = new Vector3(60f, 60f, zScale);
                
                UIPiece.transform.localPosition = Vector3.zero;
                UIPiece.name = "UIPiece";
                Debug.Log($"[SelectPiece] UIPiece preview created as child of 3DPiece: {pieceName} with scale (60, 60, {zScale})");
            }
            selectPieceMenu.SetActive(true);
        }
    }
    [ServerRpc(RequireOwnership = false)]
    public void TryMoveServerRpc(int x1, int y1, int x2, int y2, int pieceId)
    {
        // Server validates and broadcasts the move to all clients
        Debug.Log($"[ServerRpc] Move received: piece {pieceId} from [{x1},{y1}] to [{x2},{y2}]");

        // Broadcast to all clients via ClientRpc
        ProcessMoveClientRpc(x1, y1, x2, y2, pieceId);
    }

    [ClientRpc]
    private void ProcessMoveClientRpc(int x1, int y1, int x2, int y2, int pieceId)
    {
        // Skip if this is the client who sent the move (they already did it locally)
        // We check if the piece is already placed at the destination
        if (pieces[x2, y2] != null && pieces[x2, y2].GetPieceId() == pieceId)
        {
            Debug.Log($"[ClientRpc] Skipping - piece already placed locally");
            return;
        }

        // Check if square is occupied by a different piece
        if (pieces[x2, y2] != null)
        {
            Debug.LogError($"[ClientRpc] Square [{x2},{y2}] is already occupied! Board state desync!");
            return;
        }

        Debug.Log($"[ClientRpc] Processing opponent's move: piece {pieceId} to [{x2},{y2}]");

        // Find the piece in OUR sideboard by ID (each player has their own pieces)
        Piece pieceToMove = GetPieceByIdFromSideboard(pieceId);

        if (pieceToMove != null)
        {
            // Move the piece from sideboard to board
            pieces[x2, y2] = pieceToMove;
            sideBoard[pieceToMove.x, pieceToMove.y] = null;
            
            // Enable collider for placed pieces
            Collider col = pieceToMove.GetComponent<Collider>();
            if (col != null) col.enabled = true;
            
            // Move the piece to correct position BEFORE activating it
            // This prevents it from appearing at wrong location
            MovePiece(pieceToMove, x2, y2, placePieceOffset, boardOffset);
            
            // NOW activate it at the correct position
            pieceToMove.gameObject.SetActive(true);
            
            Debug.Log($"[ClientRpc] Placed opponent's piece at [{x2},{y2}]");
            
            // CRITICAL: Check for victory after opponent's move!
            CheckVictory(x2, y2);
        }
        else
        {
            Debug.LogError($"[ClientRpc] Could not find piece {pieceId} in sideboard!");
        }
    }

    // Helper method to find a piece by its ID anywhere in the sideboard
    private Piece GetPieceByIdFromSideboard(int pieceId)
    {
        // Sideboard is [2, 8] (2 rows, 8 columns)
        for (int x = 0; x < 2; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                if (sideBoard[x, y] != null && sideBoard[x, y].GetPieceId() == pieceId)
                {
                    Debug.Log($"[GetPieceByIdFromSideboard] Found piece {pieceId} at sideBoard[{x},{y}]");
                    return sideBoard[x, y];
                }
            }
        }
        Debug.LogWarning($"[GetPieceByIdFromSideboard] Could not find piece with ID {pieceId} in sideboard");
        return null;
    }

    [ServerRpc(RequireOwnership = false)]
    public void GivePieceToOpponentServerRpc(int x, int y, int pieceId)
    {
        Debug.Log($"[ServerRpc] GivePieceToOpponent received - piece at [{x},{y}] with ID {pieceId}");
        // This is called by the player who is selecting a piece for the opponent.
        // The server tells all clients which piece was given.
        GivePieceToOpponentClientRpc(x, y, pieceId);
    }

    [ClientRpc]
    private void GivePieceToOpponentClientRpc(int x, int y, int pieceId)
    {
        Debug.Log($"[ClientRpc] GivePieceToOpponent received - piece at [{x},{y}] with ID {pieceId}");
        ReceiveGivenPiece(x, y, pieceId);
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log($"[CheckersBoard] OnNetworkSpawn called! IsServer={IsServer}, IsHost={IsHost}, IsClient={IsClient}");
        
        // Register NetworkVariable callbacks
        isNetworkWhiteTurn.OnValueChanged += OnTurnChanged;
        gameState.OnValueChanged += OnGameStateChanged;
        Debug.Log("[CheckersBoard] NetworkVariable callbacks registered");
        
        // Initialize player role (also done in WaitForNetworkInitialization coroutine as backup)
        InitializePlayerRole();

        // If we're the server, initialize the match now so clients will receive the sideboard order
        if (IsServer)
        {
            Debug.Log("[OnNetworkSpawn] Server detected - starting match initialization");
            StartMatch();
        }
        else
        {
            Debug.Log("[OnNetworkSpawn] Client detected - waiting for server to provide sideboard order");
        }
    }

    private void OnDestroy()
    {
        Debug.Log("[CheckersBoard] OnDestroy - Cleaning up resources");
        
        // Unregister NetworkVariable callbacks to prevent memory leaks
        if (isNetworkWhiteTurn != null)
        {
            isNetworkWhiteTurn.OnValueChanged -= OnTurnChanged;
        }
        if (gameState != null)
        {
            gameState.OnValueChanged -= OnGameStateChanged;
        }
        
        // Stop all coroutines
        StopAllCoroutines();
        
        // Stop and destroy dynamically created AudioSources
        if (dragAudioSource != null)
        {
            dragAudioSource.Stop();
            Destroy(dragAudioSource);
            dragAudioSource = null;
        }
        if (placingMusicSource != null)
        {
            placingMusicSource.Stop();
            Destroy(placingMusicSource);
            placingMusicSource = null;
        }
        if (battleMusicSource != null)
        {
            battleMusicSource.Stop();
            Destroy(battleMusicSource);
            battleMusicSource = null;
        }
        
        // Clear lists to help garbage collection
        if (forcedPieces != null)
        {
            forcedPieces.Clear();
            forcedPieces = null;
        }
        if (winningHighlights != null)
        {
            foreach (var highlight in winningHighlights)
            {
                if (highlight != null)
                {
                    Destroy(highlight);
                }
            }
            winningHighlights.Clear();
            winningHighlights = null;
        }
        if (winningPieces != null)
        {
            winningPieces.Clear();
            winningPieces = null;
        }
        
        // Clear singleton reference
        if (Instance == this)
        {
            Instance = null;
        }
        
        Debug.Log("[CheckersBoard] Cleanup complete");
    }

    // Example implementation for board position (customize as needed)
    private Vector3 GetBoardPosition(int x, int y)
    {
        return boardOffset + new Vector3(x * 2, 0, y * 2);
    }

    private void OnTurnChanged(bool oldTurn, bool newTurn)
    {
        // Update your local turn state/UI
        isWhiteTurn = newTurn;
        UpdateTurnActionUI();
    }

    private void OnGameStateChanged(GameState oldState, GameState newState)
    {
        if (newState == GameState.GameOver)
        {
            // Show victory/defeat UI, disable input, etc.
            Debug.Log("Game Over!");
        }
    }

    // Helper to map pieceId to prefab
    private GameObject GetPrefabForPieceId(int pieceId)
    {
        // Map piece IDs to prefabs based on Piece.GetPieceId()
        switch (pieceId)
        {
            case 0: return whiteTallSquareSolid;
            case 1: return whiteShortSquareSolid;
            case 2: return whiteTallCircleSolid;
            case 3: return whiteShortCircleSolid;
            case 4: return whiteTallSquareHollow;
            case 5: return whiteShortSquareHollow;
            case 6: return whiteTallCircleHollow;
            case 7: return whiteShortCircleHollow;
            case 8: return blackTallSquareSolid;
            case 9: return blackShortSquareSolid;
            case 10: return blackTallCircleSolid;
            case 11: return blackShortCircleSolid;
            case 12: return blackTallSquareHollow;
            case 13: return blackShortSquareHollow;
            case 14: return blackTallCircleHollow;
            case 15: return blackShortCircleHollow;
            default: 
                Debug.LogError($"Invalid piece ID: {pieceId}");
                return null;
        }
    }

    public void TryMove(int x1, int y1, int x2, int y2, bool force = false)
    {
        if (!(whitePlacingPiece || blackPlacingPiece) && !force)
        {
            Debug.LogWarning("TryMove called but not in placing state!");
            return;
        }
        endDrag = new Vector2(x2, y2);

        // If this is a remote move (selectedPiece is null), fetch it from the sideboard
        if (selectedPiece == null)
        {
            if (pendingGivenPiece != null)
            {
                selectedPiece = pendingGivenPiece;
                selectedPieceOrigin = new Vector2(x1, y1);
                Debug.Log("[TryMove] Using pendingGivenPiece for remote move.");
                pendingGivenPiece = null; // Clear after use
            }
            else if (sideBoard[x1, y1] != null)
            {
                // Fallback: get piece from sideboard (for server processing client moves)
                selectedPiece = sideBoard[x1, y1];
                selectedPieceOrigin = new Vector2(x1, y1);
                Debug.Log($"[TryMove] Retrieved piece from sideBoard[{x1},{y1}] for remote move: {selectedPiece.name}");
            }
            else
            {
                Debug.LogError($"[TryMove] Remote move: No piece found at sideBoard[{x1},{y1}] and no pendingGivenPiece!");
                return;
            }
        }

        if (selectedPiece != null)
        {
            selectedPiece.gameObject.SetActive(true);
        }

        // Check if coordinates are valid
        if (x2 < 0 || x2 >= 4 || y2 < 0 || y2 >= 4)
        {
            Debug.Log($"[TryMove] Invalid board position: [{x2},{y2}]");
            return;
        }

        // Check if square is already occupied
        if (pieces[x2, y2] != null)
        {
            Debug.Log($"Square [{x2},{y2}] is occupied. Choose another square.");
            return;
        }

        if (selectedPiece != null)
        {
            if (force || selectedPiece.ValidMove(pieces, x1, y1, x2, y2))
            {
                pieces[x2, y2] = selectedPiece;
                // Record the piece's board coordinates so other systems can reference them
                try
                {
                    selectedPiece.x = x2;
                    selectedPiece.y = y2;
                }
                catch (System.Exception) { }
                sideBoard[(int)selectedPieceOrigin.x, (int)selectedPieceOrigin.y] = null;
                
                // Ensure piece is active and visible
                selectedPiece.gameObject.SetActive(true);
                Collider col = selectedPiece.GetComponent<Collider>();
                if (col != null) col.enabled = true;
                
                MovePiece(selectedPiece, x2, y2, placePieceOffset, boardOffset);
                Debug.Log($"[TryMove] Placed piece '{selectedPiece.name}' at pieces[{x2},{y2}] -> {pieces[x2,y2]?.name}");
                
                // Stop any drag audio when piece is placed
                StopDragAudio();
                
                // NOTE: Audio reactions now handled by ComputerOpponent with CharacterVoiceData
                
                // Only send network RPC if we're in multiplayer mode
                if (!force && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                {
                    int pieceId = selectedPiece.GetPieceId();
                    TryMoveServerRpc((int)selectedPieceOrigin.x, (int)selectedPieceOrigin.y, x2, y2, pieceId);
                    
                    // Client-side cleanup after sending RPC
                    CheckVictory(x2, y2);
                    
                    // Check if game is over before continuing
                    if (gameState.Value == GameState.GameOver)
                    {
                        Debug.Log("[TryMove] Game over detected - stopping turn logic");
                        whitePlacingPiece = false;
                        blackPlacingPiece = false;
                        whiteSelectingPiece = false;
                        blackSelectingPiece = false;
                        selectedPiece = null;
                        pendingGivenPiece = null;
                        return;
                    }
                    
                    whitePlacingPiece = false;
                    blackPlacingPiece = false;
                    selectedPiece = null;
                    pendingGivenPiece = null;
                    
                    // Hide the "Give Piece to Opponent" button after placing
                    if (selectPieceMenu != null)
                    {
                        selectPieceMenu.SetActive(false);
                        Debug.Log("[TryMove] Multiplayer: Disabled Give Piece button after placing piece");
                    }
                    
                    // Update turn state - the player who just placed now selects for opponent
                    if (isWhite)
                        whiteSelectingPiece = true;
                    else
                        blackSelectingPiece = true;
                    
                    // NOTE: Audio reactions now handled by ComputerOpponent with CharacterVoiceData
                    
                    SwitchCameraToSideboard();
                    
                    // Set cooldown to prevent immediate selection after camera switch
                    selectionCooldown = SELECTION_COOLDOWN_TIME;
                    Debug.Log($"[TryMove] Multiplayer: Set selection cooldown: {SELECTION_COOLDOWN_TIME}s");
                    
                    return; // Exit after handling multiplayer logic
                }
                
                // Handle force parameter
                if (force)
                {
                    whitePlacingPiece = false;
                    blackPlacingPiece = false;
                    selectedPiece = null;
                    return;
                }
                
                // Check if we're in single-player mode
                bool isSinglePlayer = (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening);
                
                if (isSinglePlayer)
                {
                    // Single-player logic: WHITE player just placed, now selects piece for BLACK AI
                    Debug.Log("[TryMove] Single-player: WHITE placed piece, switching to selection phase");
                    
                    // CHECK FOR VICTORY FIRST!
                    CheckVictory(x2, y2);

                    // Play opponent thinking reaction (category 3) when player places a piece
                    if (ComputerOpponent.Instance != null)
                    {
                        ComputerOpponent.Instance.PlayOpponentVoice(3);
                    }

                    whitePlacingPiece = false;
                    whiteSelectingPiece = true; // WHITE now selects a piece for BLACK
                    selectedPiece = null;
                    isWhiteTurn = true; // WHITE's turn to select
                    

                    // Hide the "Give Piece to Opponent" button after placing
                    if (selectPieceMenu != null)
                    {
                        selectPieceMenu.SetActive(false);
                        Debug.Log("[TryMove] Single-player: Disabled Give Piece button after placing piece");
                    }
                    
                    // NOTE: Audio reactions now handled by ComputerOpponent with CharacterVoiceData
                    
                    // Don't switch camera if game is over (stay on board to see winning pieces)
                    if (gameState.Value != GameState.GameOver)
                    {
                        SwitchCameraToSideboard();
                        
                        // Set cooldown to prevent immediate selection after camera switch
                        selectionCooldown = SELECTION_COOLDOWN_TIME;
                        Debug.Log($"[TryMove] Set selection cooldown: {SELECTION_COOLDOWN_TIME}s");
                    }
                    else
                    {
                        Debug.Log("[TryMove] Game is over - staying on board camera to show winning pieces");
                    }
                    UpdateTurnActionUI();
                    return;
                }
                
                // Multiplayer logic (old path - should not reach here normally)
                // The player who just placed should now select a piece for opponent
                
                // Check if game is over before continuing turn logic
                if (gameState.Value == GameState.GameOver)
                {
                    Debug.Log("[TryMove] Game over detected in old path - stopping turn logic");
                    whitePlacingPiece = false;
                    blackPlacingPiece = false;
                    whiteSelectingPiece = false;
                    blackSelectingPiece = false;
                    selectedPiece = null;
                    return;
                }
                
                whitePlacingPiece = false;
                blackPlacingPiece = false;
                selectedPiece = null;
                
                // DON'T toggle turn - same player selects after placing
                // isWhiteTurn = !isWhiteTurn;  // REMOVED - incorrect logic
                // isNetworkWhiteTurn.Value = isWhiteTurn;  // REMOVED - incorrect logic
                
                // Hide the "Give Piece to Opponent" button after placing
                if (selectPieceMenu != null)
                {
                    selectPieceMenu.SetActive(false);
                    Debug.Log("[TryMove] Multiplayer (old path): Disabled Give Piece button after placing piece");
                }
                
                if ((isNetworkWhiteTurn.Value && isWhite) || (!isNetworkWhiteTurn.Value && !isWhite))
                {
                    // It's this client's turn to select a piece for the opponent
                    if (isNetworkWhiteTurn.Value)
                        whiteSelectingPiece = true;
                    else
                        blackSelectingPiece = true;

                    SwitchCameraToSideboard();
                    
                    // Set cooldown to prevent immediate selection after camera switch
                    selectionCooldown = SELECTION_COOLDOWN_TIME;
                    Debug.Log($"[TryMove] Multiplayer: Set selection cooldown: {SELECTION_COOLDOWN_TIME}s");
                }
                else
                {
                    // It's not this client's turn, stay on main board and do not allow selection
                    whiteSelectingPiece = false;
                    blackSelectingPiece = false;
                    SwitchCameraToMainBoard();
                }
                UpdateTurnActionUI();
            }
            else
            {
                return;
            }
        }
    }

    private void EndTurn()
    {
        int y = (int)endDrag.y;
        int x = (int)endDrag.x;

        string msg = "CMOV|";
        msg += startDrag.x.ToString() + "|";
        msg += startDrag.y.ToString() + "|";
        msg += endDrag.x.ToString() + "|";
        msg += endDrag.y.ToString();

        // client.Send(msg); // Removed - using TryMoveServerRpc instead
        // Movement is already handled by TryMoveServerRpc in TryMove()

        selectedPiece = null;
        startDrag = Vector2.zero;
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        
        // Hide the "Give Piece to Opponent" button after placing
        if (selectPieceMenu != null)
        {
            selectPieceMenu.SetActive(false);
            Debug.Log("[EndTurn] Disabled Give Piece button after placing piece");
        }
        
        if (isNetworkWhiteTurn.Value)
            whiteSelectingPiece = true;
        else
            blackSelectingPiece = true;
        isWhiteTurn = !isWhiteTurn;
        isNetworkWhiteTurn.Value = isWhiteTurn;
        
        // Play turn change sound
        PlayTurnChangeSound();
        
        Debug.Log("Checking Victory");
        CheckVictory(x, y);
        UpdateTurnActionUI();
    }

    public void GivePieceToOpponent()
    {
        // Destroy the preview in 3DPiece if it exists
        Transform imageTargetTransform = GameObject.Find("3DPiece")?.transform;
        if (imageTargetTransform != null)
        {
            foreach (Transform child in imageTargetTransform)
            {
                GameObject.Destroy(child.gameObject);
            }
        }
        DestoryUIPiece();
        if (selectedPiece != null)
        {
            Debug.Log($"[GivePiece] Giving piece at sideBoard[{selectedPiece.x},{selectedPiece.y}] which is '{selectedPiece.name}'");
            
            int pieceId = selectedPiece.GetPieceId();
            int pieceX = selectedPiece.x;
            int pieceY = selectedPiece.y;
            
            // Deactivate the piece visually for the giver (but keep it in sideboard array)
            // This prevents the giver from seeing it jump around
            selectedPiece.gameObject.SetActive(false);
            Collider col = selectedPiece.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            
            // Clear our selection
            selectedPiece = null;
            
            // Hide the select piece menu
            selectPieceMenu.SetActive(false);
            
            // Check if we're in single-player mode using PlayerPrefs flag
            bool isSinglePlayer = PlayerPrefs.GetInt("IsSinglePlayer", 0) == 1;
            
            if (isSinglePlayer)
            {
                // Single-player mode: WHITE gave piece to BLACK (AI)
                Debug.Log("[GivePiece] Single-player: WHITE gave piece to BLACK AI");
                whiteSelectingPiece = false;
                blackPlacingPiece = true; // AI will now place the piece
                isWhiteTurn = false; // BLACK's (AI) turn
                
                // Switch camera back to main board for AI placement
                SwitchCameraToMainBoard();
                
                // Play turn change sound when turn actually switches
                PlayTurnChangeSound();
                
                UpdateTurnActionUI();
            }
            else
            {
                // Network mode: Send to server
                Debug.Log($"[GivePieceToOpponent] Sending GivePieceToOpponentServerRpc({pieceX}, {pieceY}, pieceId:{pieceId})");
                // Only invoke ServerRpc if the NetworkManager is running/listening
                if (global::Unity.Netcode.NetworkManager.Singleton != null && global::Unity.Netcode.NetworkManager.Singleton.IsListening)
                {
                    GivePieceToOpponentServerRpc(pieceX, pieceY, pieceId);
                }
                else
                {
                    Debug.LogWarning("[GivePieceToOpponent] NetworkManager not started - simulating ServerRpc locally");
                    // Simulate server behavior locally by calling the receive handler directly
                    ReceiveGivenPiece(pieceX, pieceY, pieceId);
                }
                
                if (IsServer)
                {
                    isNetworkWhiteTurn.Value = !isNetworkWhiteTurn.Value;
                    Debug.Log($"[GivePieceToOpponent] Server switched turn to: {(isNetworkWhiteTurn.Value ? "WHITE" : "BLACK")}");

                    // Play turn change sound when turn actually switches
                    PlayTurnChangeSound();
                }
                whiteSelectingPiece = false;
                blackSelectingPiece = false;
                whitePlacingPiece = false;
                blackPlacingPiece = false;
                UpdateTurnActionUI();
            }
        }
        else
        {
            Debug.LogError("[GivePieceToOpponent] No piece selected!");
        }
    }

    public void CancelGivePiece()
    {
        // Re-show the piece in the sideboard if it was selected
        if (selectedPiece != null)
        {
            selectedPiece.gameObject.SetActive(true);
            Debug.Log($"[CancelGivePiece] Re-showing piece: {selectedPiece.name}");
        }
        
        selectedPiece = null;
        
        if (isNetworkWhiteTurn.Value)
            whiteSelectingPiece = true;
        else
            blackSelectingPiece = true;
            
        DestoryUIPiece();
        UpdateTurnActionUI();
    }

    public void ReceiveGivenPiece(int x, int y, int pieceId)
    {
        Debug.Log($"[ReceiveGivenPiece] Called with piece at [{x},{y}] with ID {pieceId}");
        
        // Check if we're in single-player mode
        // Single-player when there's no NetworkManager OR the NetworkManager is not listening
        bool isSinglePlayer = (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening);
        
        if (!isSinglePlayer)
        {
            // Multiplayer: Check if this player should be receiving the piece
            // The giver is the one whose turn it currently is
            // The receiver is the one whose turn it is NOT
            bool isCurrentlyMyTurn = (isWhite && isNetworkWhiteTurn.Value) || (!isWhite && !isNetworkWhiteTurn.Value);
            
            if (isCurrentlyMyTurn)
            {
                Debug.Log($"[ReceiveGivenPiece] This player is the GIVER, not the receiver. Ignoring.");
                return;
            }
        }
        
        Debug.Log($"[ReceiveGivenPiece] This player is the RECEIVER. Processing piece reception.");
        
        // Find the piece in OUR sideboard by ID (each player has their own copy of all pieces)
        selectedPiece = GetPieceByIdFromSideboard(pieceId);
        
        if (selectedPiece == null)
        {
            Debug.LogError($"[ReceiveGivenPiece] Could not find piece with ID {pieceId} in sideboard!");
            return;
        }
        
        pendingGivenPiece = selectedPiece;
        selectedPieceOrigin = new Vector2(selectedPiece.x, selectedPiece.y);
        
        // Allow piece dragging by clearing isTurnOne flag
        isTurnOne = false;
        
        Debug.Log($"[ReceiveGivenPiece] Received piece: {selectedPiece.name} from sideboard[{selectedPiece.x},{selectedPiece.y}]");
        
        // Activate the piece for placement
        selectedPiece.gameObject.SetActive(true);
        
        // Reset rotation to ensure proper orientation (270 on X-axis)
        selectedPiece.transform.rotation = Quaternion.Euler(270, 0, 0);
        
        // Start placing phase music
        
        // NOTE: Audio reactions now handled by ComputerOpponent with CharacterVoiceData
        
        // Update player state
        if (isWhite)
        {
            whiteSelectingPiece = false;
            whitePlacingPiece = true;
            isWhiteTurn = true;
            isNetworkWhiteTurn.Value = true;
        }
        else
        {
            blackSelectingPiece = false;
            blackPlacingPiece = true;
            isWhiteTurn = false;
            isNetworkWhiteTurn.Value = false;
        }

        // Disable collider while dragging
        Collider col = selectedPiece.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        // Position piece at cursor
        Vector3 startPos = Vector3.zero;
        if (mainCamera != null)
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 25.0f, LayerMask.GetMask("Board")))
            {
                startPos = hit.point + Vector3.up;
            }
        }
        selectedPiece.transform.position = startPos;

        SwitchCameraToMainBoard();
        UpdateTurnActionUI();
    }

    public void DestoryUIPiece()
    {
        Destroy(GameObject.Find("UIPiece"));
    }

    // --- Board and Piece Generation ---
    private void GenerateBoard()
    {
        // Create the full set of piece names (16 unique pieces)
        List<string> defaultPieceNames = new List<string>()
        {
            "quarto_white_tall_square_solid",
            "quarto_white_short_square_solid",
            "quarto_black_tall_square_solid",
            "quarto_black_short_square_solid",
            "quarto_white_tall_circle_solid",
            "quarto_white_short_circle_solid",
            "quarto_black_tall_circle_solid",
            "quarto_black_short_circle_solid",
            "quarto_white_tall_square_hollow",
            "quarto_white_short_square_hollow",
            "quarto_black_tall_square_hollow",
            "quarto_black_short_square_hollow",
            "quarto_white_tall_circle_hollow",
            "quarto_white_short_circle_hollow",
            "quarto_black_tall_circle_hollow",
            "quarto_black_short_circle_hollow"
        };

        bool networked = (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening);

        if (networked)
        {
            // In networked games, the server decides the shuffle and broadcasts it to clients
            if (IsServer)
            {
                List<string> pieceNames = new List<string>(defaultPieceNames);
                // Shuffle list in-place using Fisher-Yates (Unity random)
                for (int i = pieceNames.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    string tmp = pieceNames[i];
                    pieceNames[i] = pieceNames[j];
                    pieceNames[j] = tmp;
                }

                // Build board locally on server
                Debug.Log("[GenerateBoard] Server generating board and broadcasting order");
                GenerateBoardFromList(pieceNames);

                // Broadcast ordering to all clients
                // Convert piece names to IDs and send order via INetworkSerializable struct
                int[] ids = new int[pieceNames.Count];
                for (int i = 0; i < pieceNames.Count; i++)
                {
                    ids[i] = GetPieceIdForName(pieceNames[i]);
                }
                SetSideboardOrderClientRpc(new SideboardOrder { ids = ids });
            }
        }
        else
        {
            // Single-player or no-network: shuffle locally and build the board
            List<string> pieceNames = new List<string>(defaultPieceNames);
            for (int i = pieceNames.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                string tmp = pieceNames[i];
                pieceNames[i] = pieceNames[j];
                pieceNames[j] = tmp;
            }
            Debug.Log("[GenerateBoard] Single-player generating board locally");
            GenerateBoardFromList(pieceNames);
        }
    }

    private void GenerateBoardFromList(List<string> pieceNames)
    {
        Debug.Log($"[GenerateBoardFromList] Generating sideboard for {pieceNames.Count} pieces");
        // Place pieces into the sideboard (2 rows x 8 cols) preserving the provided order
        for (int i = 0; i < pieceNames.Count && i < 16; i++)
        {
            int x = (i >= 8) ? 1 : 0;
            GeneratePieces(pieceNames[i], x, i);
        }
    }

    [ClientRpc]
    private void SetSideboardOrderClientRpc(SideboardOrder order)
    {
        // Don't generate pieces on clients - server already generated them
        // This method is kept for backward compatibility but doesn't need to do anything
        // since the server-spawned pieces are already synced to all clients
        if (IsServer)
            return; // Server already generated, skip

        if (order.ids == null || order.ids.Length == 0)
            return;

        List<string> names = new List<string>();
        for (int i = 0; i < order.ids.Length; i++)
        {
            names.Add(GetPieceNameForId(order.ids[i]));
        }
        Debug.Log("[SetSideboardOrderClientRpc] Client received piece order but NOT generating (server handles)");
        // DO NOT call GenerateBoardFromList(names) - it would duplicate pieces
    }

    // Helper: map piece prefab name to its id (same mapping as Piece.GetPieceId)
    private int GetPieceIdForName(string name)
    {
        switch (name.Replace("(Clone)", "").Trim())
        {
            case "quarto_white_tall_square_solid": return 0;
            case "quarto_white_short_square_solid": return 1;
            case "quarto_white_tall_circle_solid": return 2;
            case "quarto_white_short_circle_solid": return 3;
            case "quarto_white_tall_square_hollow": return 4;
            case "quarto_white_short_square_hollow": return 5;
            case "quarto_white_tall_circle_hollow": return 6;
            case "quarto_white_short_circle_hollow": return 7;
            case "quarto_black_tall_square_solid": return 8;
            case "quarto_black_short_square_solid": return 9;
            case "quarto_black_tall_circle_solid": return 10;
            case "quarto_black_short_circle_solid": return 11;
            case "quarto_black_tall_square_hollow": return 12;
            case "quarto_black_short_square_hollow": return 13;
            case "quarto_black_tall_circle_hollow": return 14;
            case "quarto_black_short_circle_hollow": return 15;
            default: return -1;
        }
    }

    // Helper: map id back to prefab name
    private string GetPieceNameForId(int id)
    {
        switch (id)
        {
            case 0: return "quarto_white_tall_square_solid";
            case 1: return "quarto_white_short_square_solid";
            case 2: return "quarto_white_tall_circle_solid";
            case 3: return "quarto_white_short_circle_solid";
            case 4: return "quarto_white_tall_square_hollow";
            case 5: return "quarto_white_short_square_hollow";
            case 6: return "quarto_white_tall_circle_hollow";
            case 7: return "quarto_white_short_circle_hollow";
            case 8: return "quarto_black_tall_square_solid";
            case 9: return "quarto_black_short_square_solid";
            case 10: return "quarto_black_tall_circle_solid";
            case 11: return "quarto_black_short_circle_solid";
            case 12: return "quarto_black_tall_square_hollow";
            case 13: return "quarto_black_short_square_hollow";
            case 14: return "quarto_black_tall_circle_hollow";
            case 15: return "quarto_black_short_circle_hollow";
            default: return "";
        }
    }

    private void GeneratePieces(string name, int x, int y)
    {
        if (y >= 8)
            y = y - 8;

        GameObject pf = InstantiatePrefabFromName(name, Vector3.zero, null);
        // Parent to the container instead of the board to avoid scale distortion
        if (pieceContainer != null)
            pf.transform.SetParent(pieceContainer, true); // true = preserve world transform
        else {
            GameObject boardRoot = GameObject.Find("Board");
            if (boardRoot != null)
                pf.transform.SetParent(boardRoot.transform, true);
            else
                pf.transform.SetParent(transform, true);
        }
        
        // Test rotation: 270 degrees on X-axis only
        pf.transform.rotation = Quaternion.Euler(270, 0, 0);
        
        // Scale: Fixed values that look good for these specific models
        // Short and tall pieces use the same X/Y but different Z (height)
        float scaleX = 0.05f;
        float scaleY = 0.05f;
        float scaleZ = name.Contains("short") ? 1.5f : 3f; // Short: 1.5, Tall: 3
        
        pf.transform.localScale = new Vector3(scaleX, scaleY, scaleZ);
        
        Debug.Log($"[GeneratePieces] {name} - Scale: {pf.transform.localScale}, Rotation: {pf.transform.rotation.eulerAngles}");
        
        // Add BoxCollider - let it auto-fit to the mesh
        BoxCollider collider = pf.AddComponent<BoxCollider>();
        
        Piece p = pf.GetComponent<Piece>();
        sideBoard[x, y] = p;
        // Store sideboard coordinates (row=x, col=y)
        p.x = x; // row
        p.y = y; // column

        Debug.Log($"[GeneratePieces] Placed sideboard piece '{name}' at sideBoard[{x},{y}]");

        Vector3 startPieceOffset = pieceOffset;
        if (name.IndexOf("short") > -1)
            startPieceOffset.y += sideboardShortPieceYOffset;
        else
            startPieceOffset.y += sideboardTallPieceYOffset;

        // Place sideboard pieces in correct 2x8 grid
        MovePiece(p, x, y, startPieceOffset, sideBoardOffset);
    }

    private void MovePiece(Piece p, int x, int y, Vector3 offset, Vector3 boardOffset)
    {
        Vector3 targetPos;

        if (boardOffset == sideBoardOffset)
        {
            // Sideboard grid (2x8): x=row (0 or 1), y=col (0-7)
            // Use public spacing and allow fine-tuning X position with sideboardAbsoluteX
            targetPos = new Vector3(sideboardAbsoluteX + x * sideboardRowSpacing, 0, y * sideboardColSpacing) + boardOffset + offset;

            GameObject boardRoot = GameObject.Find("Board");
            if (boardRoot != null)
            {
                Vector3 localTarget = boardRoot.transform.InverseTransformPoint(targetPos);
                // Apply small inspector tweak in local space if requested
                if (sideboardXOffsetAdjustment != 0f)
                {
                    localTarget.x += sideboardXOffsetAdjustment;
                }

                p.transform.SetParent(boardRoot.transform, false);
                p.transform.localPosition = localTarget;
                p.transform.localRotation = Quaternion.Euler(180, 0, 0);
                Debug.Log($"[MovePiece] Placed '{p.name}' under Board (sideboard): worldTarget={targetPos} localTarget={localTarget} (sideboardAbsoluteX={sideboardAbsoluteX})");
                return;
            }
            else
            {
                // Fallback to world placement if Board root missing
                p.transform.position = targetPos;
                p.transform.rotation = Quaternion.Euler(180, 0, 0);
                if (sideboardXOffsetAdjustment != 0f)
                {
                    Vector3 pos = p.transform.position;
                    pos.x += sideboardXOffsetAdjustment;
                    p.transform.position = pos;
                }
                Debug.Log($"[MovePiece] Placed '{p.name}' at world sideboard position (Board missing): {p.transform.position}");
                return;
            }
        }
        else
        {
            // Main board: 4x4
            // Apply tall/short Y offset for correct vertical placement
            Vector3 boardPieceOffset = offset;
            if (p != null && p.name.ToLower().Contains("short"))
                boardPieceOffset.y += boardShortPieceYOffset;
            else
                boardPieceOffset.y += boardTallPieceYOffset;

            targetPos = new Vector3(x * 2.0f, 0, y * 2.0f) + boardPieceOffset + boardOffset;
            targetPos.x += boardXOffsetAdjustment;

            GameObject boardRoot = GameObject.Find("Board");
            if (boardRoot != null)
            {
                Vector3 localTarget = boardRoot.transform.InverseTransformPoint(targetPos);
                p.transform.SetParent(boardRoot.transform, false);
                p.transform.localPosition = localTarget;
                p.transform.localRotation = Quaternion.Euler(0, 180, 0);
                Debug.Log($"[MovePiece] Placed '{p.name}' under Board (main): worldTarget={targetPos} localTarget={localTarget}");
                return;
            }
            else
            {
                p.transform.position = targetPos;
                p.transform.rotation = Quaternion.Euler(0, 180, 0);
                Debug.Log($"[MovePiece] Placed '{p.name}' at world board position (Board missing): {p.transform.position}");
                return;
            }
        }

        // In case none of the conditions matched, log a warning
        Debug.LogWarning($"[MovePiece] Could not determine target position for piece '{p.name}' (x={x}, y={y})");
        
#if UNITY_EDITOR
        Debug.Log($"[MovePiece] '{p?.name}' | Parent: {p?.transform.parent?.name} | localScale: {p?.transform.localScale} | worldPos: {p?.transform.position}");
#endif
    }

    // --- Victory Checking ---
    private void CheckVictory(int x, int y)
    {
        List<Piece> winningCombo = checkRowColumnDiagBox(x, y);
        if (winningCombo != null && winningCombo.Count == 4)
        {
            // Store winning pieces for highlighting
            winningPieces = winningCombo;
            
            // Determine who won based on who just placed the winning piece
            // In single player: check who was placing (whitePlacingPiece or blackPlacingPiece)
            // In multiplayer: use network turn variable
            bool isSinglePlayer = (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening);
            bool winnerIsWhite;
            
            if (isSinglePlayer)
            {
                // In single player, check who was placing the piece
                winnerIsWhite = whitePlacingPiece; // If white was placing, white wins; if black was placing, black wins
                Debug.Log($"[CheckVictory] Single-player victory! whitePlacingPiece={whitePlacingPiece}, Winner: {(winnerIsWhite ? "White" : "Black")}");
            }
            else
            {
                // In multiplayer, use the network turn variable
                winnerIsWhite = isNetworkWhiteTurn.Value;
                Debug.Log($"[CheckVictory] Multiplayer victory! isNetworkWhiteTurn={isNetworkWhiteTurn.Value}, Winner: {(winnerIsWhite ? "White" : "Black")}");
            }
            
            // Send victory notification to both players
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                if (IsServer)
                {
                    // Send winning piece positions to all clients
                    int[] winningIndices = new int[4];
                    for (int i = 0; i < 4; i++)
                    {
                        // Find the board position of each winning piece
                        for (int bx = 0; bx < 4; bx++)
                        {
                            for (int by = 0; by < 4; by++)
                            {
                                if (pieces[bx, by] == winningCombo[i])
                                {
                                    winningIndices[i] = bx * 4 + by; // Convert to single index
                                    break;
                                }
                            }
                        }
                    }
                    AnnounceVictoryClientRpc(winnerIsWhite, winningIndices);
                }
            }
            else
            {
                // Debug mode
                Victory(winnerIsWhite);
                HighlightWinningPieces(winningCombo);
            }
        }
    }
    
    [ClientRpc]
    private void AnnounceVictoryClientRpc(bool winnerIsWhite, int[] winningIndices)
    {
        // Reconstruct winning pieces list from indices
        List<Piece> winningCombo = new List<Piece>();
        foreach (int index in winningIndices)
        {
            int bx = index / 4;
            int by = index % 4;
            if (pieces[bx, by] != null)
            {
                winningCombo.Add(pieces[bx, by]);
            }
        }
        
        Victory(winnerIsWhite);
        HighlightWinningPieces(winningCombo);
    }

    private List<Piece> checkRowColumnDiagBox(int x, int y)
    {
        Debug.Log($"[checkRowColumnDiagBox] Checking for victory at ({x},{y})");
        Debug.Log($"[checkRowColumnDiagBox] Board state:");
        for (int by = 0; by < 4; by++)
        {
            string row = $"  Row {by}: ";
            for (int bx = 0; bx < 4; bx++)
            {
                row += pieces[bx, by] != null ? pieces[bx, by].name : "null";
                row += " | ";
            }
            Debug.Log(row);
        }
        
        if (x < 0 || y < 0 || x > 4 || y > 4)
        {
            Debug.LogWarning($"[checkRowColumnDiagBox] Invalid position ({x},{y})");
            return null;
        }

        List<Piece> winningCombo = null;

        //ROW CHECK
        if (x == 0 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking ROW at x=0: ({x},{y}), ({x+1},{y}), ({x+2},{y}), ({x+3},{y})");
            winningCombo = CheckCombination(pieces[x, y], pieces[x + 1, y], pieces[x + 2, y], pieces[x + 3, y]);
        }
        else if (x == 3 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking ROW at x=3: ({x},{y}), ({x-1},{y}), ({x-2},{y}), ({x-3},{y})");
            winningCombo = CheckCombination(pieces[x, y], pieces[x - 1, y], pieces[x - 2, y], pieces[x - 3, y]);
        }
        else if (x == 2 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking ROW at x=2: ({x-2},{y}), ({x-1},{y}), ({x},{y}), ({x+1},{y})");
            winningCombo = CheckCombination(pieces[x - 2, y], pieces[x - 1, y], pieces[x, y], pieces[x + 1, y]);
        }
        else if (winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking ROW at x={x}: ({x-1},{y}), ({x},{y}), ({x+1},{y}), ({x+2},{y})");
            winningCombo = CheckCombination(pieces[x - 1, y], pieces[x, y], pieces[x + 1, y], pieces[x + 2, y]);
        }

        //COLUMN CHECK
        if (y == 0 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking COLUMN at y=0: ({x},{y}), ({x},{y+1}), ({x},{y+2}), ({x},{y+3})");
            winningCombo = CheckCombination(pieces[x, y], pieces[x, y + 1], pieces[x, y + 2], pieces[x, y + 3]);
        }
        else if (y == 3 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking COLUMN at y=3: ({x},{y}), ({x},{y-1}), ({x},{y-2}), ({x},{y-3})");
            winningCombo = CheckCombination(pieces[x, y], pieces[x, y - 1], pieces[x, y - 2], pieces[x, y - 3]);
        }
        else if (y == 2 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking COLUMN at y=2: ({x},{y-2}), ({x},{y-1}), ({x},{y}), ({x},{y+1})");
            winningCombo = CheckCombination(pieces[x, y - 2], pieces[x, y - 1], pieces[x, y], pieces[x, y + 1]);
        }
        else if (winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking COLUMN at y={y}: ({x},{y-1}), ({x},{y}), ({x},{y+1}), ({x},{y+2})");
            winningCombo = CheckCombination(pieces[x, y - 1], pieces[x, y], pieces[x, y + 1], pieces[x, y + 2]);
        }

        //DIAGONALS
        if (((x == 0 && y == 0) || (x == 1 && y == 1) || (x == 2 && y == 2) || (x == 3 && y == 3)) && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking DIAGONAL \\: (0,0), (1,1), (2,2), (3,3)");
            winningCombo = CheckCombination(pieces[0, 0], pieces[1, 1], pieces[2, 2], pieces[3, 3]);
        }
        else if (((x == 0 && y == 3) || (x == 1 && y == 2) || (x == 2 && y == 1) || (x == 3 && y == 0)) && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking DIAGONAL /: (0,3), (1,2), (2,1), (3,0)");
            winningCombo = CheckCombination(pieces[0, 3], pieces[1, 2], pieces[2, 1], pieces[3, 0]);
        }

        //CHECK SQUARE (2x2)
        // Check square where (x,y) is bottom-left corner
        if (x < 3 && y < 3 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking SQUARE: ({x},{y}), ({x},{y+1}), ({x+1},{y}), ({x+1},{y+1})");
            winningCombo = CheckCombination(pieces[x, y], pieces[x, y + 1], pieces[x + 1, y], pieces[x + 1, y + 1]);
        }
        // Check square where (x,y) is bottom-right corner
        if (x > 0 && y < 3 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking SQUARE: ({x},{y}), ({x},{y+1}), ({x-1},{y}), ({x-1},{y+1})");
            winningCombo = CheckCombination(pieces[x, y], pieces[x, y + 1], pieces[x - 1, y], pieces[x - 1, y + 1]);
        }
        // Check square where (x,y) is top-left corner
        if (x < 3 && y > 0 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking SQUARE: ({x},{y}), ({x},{y-1}), ({x+1},{y}), ({x+1},{y-1})");
            winningCombo = CheckCombination(pieces[x, y], pieces[x, y - 1], pieces[x + 1, y], pieces[x + 1, y - 1]);
        }
        // Check square where (x,y) is top-right corner
        if (x > 0 && y > 0 && winningCombo == null)
        {
            Debug.Log($"[checkRowColumnDiagBox] Checking SQUARE: ({x},{y}), ({x},{y-1}), ({x-1},{y}), ({x-1},{y-1})");
            winningCombo = CheckCombination(pieces[x, y], pieces[x, y - 1], pieces[x - 1, y], pieces[x - 1, y - 1]);
        }
        
        if (winningCombo != null)
        {
            Debug.Log($"[checkRowColumnDiagBox] WINNING COMBO FOUND!");
        }
        else
        {
            Debug.Log($"[checkRowColumnDiagBox] No winning combo found at ({x},{y})");
        }
        
        return winningCombo;
    }

    // Helper method that returns the winning pieces if they match, or null if they don't
    private List<Piece> CheckCombination(Piece p1, Piece p2, Piece p3, Piece p4)
    {
        string p1Name = p1 != null ? p1.name : "null";
        string p2Name = p2 != null ? p2.name : "null";
        string p3Name = p3 != null ? p3.name : "null";
        string p4Name = p4 != null ? p4.name : "null";
        
        Debug.Log($"[CheckCombination] Checking: {p1Name}, {p2Name}, {p3Name}, {p4Name}");
        
        if (haveTheSameAttributes(p1, p2, p3, p4))
        {
            Debug.Log($"[CheckCombination] MATCH FOUND! {p1Name}, {p2Name}, {p3Name}, {p4Name} share attributes");
            return new List<Piece> { p1, p2, p3, p4 };
        }
        
        Debug.Log($"[CheckCombination] No match");
        return null;
    }

    public bool haveTheSameAttributes(Piece p1, Piece p2, Piece p3, Piece p4)
    {
        if (p1 == null || p2 == null || p3 == null || p4 == null)
        {
            Debug.Log($"[haveTheSameAttributes] One or more pieces is null - returning false");
            return false;
        }

        // Log all attributes
        Debug.Log($"[haveTheSameAttributes] p1: isSolid={p1.isSolid}, isWhite={p1.isWhite}, isSquare={p1.isSquare}, isTall={p1.isTall}");
        Debug.Log($"[haveTheSameAttributes] p2: isSolid={p2.isSolid}, isWhite={p2.isWhite}, isSquare={p2.isSquare}, isTall={p2.isTall}");
        Debug.Log($"[haveTheSameAttributes] p3: isSolid={p3.isSolid}, isWhite={p3.isWhite}, isSquare={p3.isSquare}, isTall={p3.isTall}");
        Debug.Log($"[haveTheSameAttributes] p4: isSolid={p4.isSolid}, isWhite={p4.isWhite}, isSquare={p4.isSquare}, isTall={p4.isTall}");

        // Check each attribute
        bool allSolid = p1.isSolid && p2.isSolid && p3.isSolid && p4.isSolid;
        bool allHollow = !p1.isSolid && !p2.isSolid && !p3.isSolid && !p4.isSolid;
        bool allWhite = p1.isWhite && p2.isWhite && p3.isWhite && p4.isWhite;
        bool allBlack = !p1.isWhite && !p2.isWhite && !p3.isWhite && !p4.isWhite;
        bool allSquare = p1.isSquare && p2.isSquare && p3.isSquare && p4.isSquare;
        bool allCircle = !p1.isSquare && !p2.isSquare && !p3.isSquare && !p4.isSquare;
        bool allTall = p1.isTall && p2.isTall && p3.isTall && p4.isTall;
        bool allShort = !p1.isTall && !p2.isTall && !p3.isTall && !p4.isTall;

        Debug.Log($"[haveTheSameAttributes] allSolid={allSolid}, allHollow={allHollow}, allWhite={allWhite}, allBlack={allBlack}, allSquare={allSquare}, allCircle={allCircle}, allTall={allTall}, allShort={allShort}");

        // Determine which attribute matched and store it
        if (allSolid)
        {
            winningAttribute = "SOLID";
            Debug.Log($"[haveTheSameAttributes] WIN CONDITION MET: 4 SOLID!");
            return true;
        }
        else if (allHollow)
        {
            winningAttribute = "HOLLOW";
            Debug.Log($"[haveTheSameAttributes] WIN CONDITION MET: 4 HOLLOW!");
            return true;
        }
        else if (allWhite)
        {
            winningAttribute = "WHITE";
            Debug.Log($"[haveTheSameAttributes] WIN CONDITION MET: 4 WHITE!");
            return true;
        }
        else if (allBlack)
        {
            winningAttribute = "BLACK";
            Debug.Log($"[haveTheSameAttributes] WIN CONDITION MET: 4 BLACK!");
            return true;
        }
        else if (allSquare)
        {
            winningAttribute = "SQUARE";
            Debug.Log($"[haveTheSameAttributes] WIN CONDITION MET: 4 SQUARE!");
            return true;
        }
        else if (allCircle)
        {
            winningAttribute = "CIRCLE";
            Debug.Log($"[haveTheSameAttributes] WIN CONDITION MET: 4 CIRCLE!");
            return true;
        }
        else if (allTall)
        {
            winningAttribute = "TALL";
            Debug.Log($"[haveTheSameAttributes] WIN CONDITION MET: 4 TALL!");
            return true;
        }
        else if (allShort)
        {
            winningAttribute = "SHORT";
            Debug.Log($"[haveTheSameAttributes] WIN CONDITION MET: 4 SHORT!");
            return true;
        }
        
        Debug.Log($"[haveTheSameAttributes] No matching attributes found");
        return false;
    }

    private void HighlightWinningPieces(List<Piece> winningCombo)
    {
        if (winningCombo == null || winningCombo.Count != 4)
        {
            Debug.LogWarning("[HighlightWinningPieces] Invalid winning combination!");
            return;
        }

        Debug.Log($"[HighlightWinningPieces] Highlighting {winningCombo.Count} winning pieces");

        // Clear any existing highlights
        foreach (GameObject highlight in winningHighlights)
        {
            if (highlight != null)
                Destroy(highlight);
        }
        winningHighlights.Clear();

        // Create highlights for each winning piece
        foreach (Piece piece in winningCombo)
        {
            if (piece != null)
            {
                GameObject highlight = null;
                
                // Use the actual piece's world position
                Vector3 piecePosition = piece.transform.position;
                Vector3 highlightPosition = new Vector3(
                    piecePosition.x,
                    piecePosition.y + 0.1f, // Slightly above the piece
                    piecePosition.z
                );
                
                Debug.Log($"[HighlightWinningPieces] Highlighting piece at board[{piece.x},{piece.y}] worldPos=({piecePosition.x:F2},{piecePosition.y:F2},{piecePosition.z:F2})");
                
                // If you have a prefab assigned, use it
                if (winningHighlightPrefab != null)
                {
                    highlight = Instantiate(winningHighlightPrefab, highlightPosition, Quaternion.identity);
                    highlight.transform.SetParent(transform); // Attach to board, not piece
                }
                else
                {
                    // Create a simple glowing cylinder as fallback
                    highlight = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    highlight.transform.position = highlightPosition;
                    highlight.transform.localScale = new Vector3(1.5f, 0.05f, 1.5f); // Flat circle
                    highlight.transform.SetParent(transform);
                    
                    // Make it glow (you'll want to assign a glowing material in Inspector)
                    Renderer renderer = highlight.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        // Create a simple emissive material
                        Material glowMat = new Material(Shader.Find("Standard"));
                        glowMat.SetColor("_Color", Color.yellow);
                        glowMat.SetColor("_EmissionColor", Color.yellow * 2f);
                        glowMat.EnableKeyword("_EMISSION");
                        renderer.material = glowMat;
                    }
                    
                    // Remove collider so it doesn't interfere
                    Destroy(highlight.GetComponent<Collider>());
                }
                
                winningHighlights.Add(highlight);
                Debug.Log($"[HighlightWinningPieces] Created highlight at board position ({piece.x},{piece.y}) -> world pos {highlightPosition}");
            }
        }
    }

    private void Victory(bool winnerIsWhite)
    {
        Debug.Log($"[Victory] Game Over! Winner: {(winnerIsWhite ? "White" : "Black")}");
        
        // SET GAME STATE TO GAME OVER - CRITICAL FOR CAMERA LOGIC!
        gameState.Value = GameState.GameOver;
        
        // IMPORTANT: Switch BOTH players to main camera to see the board
        SwitchCameraToMainBoard();
        
        // Ensure cursor is visible during game over screen
        Cursor.visible = true; // Force Unity cursor visible
        if (CursorControllerComplex.Instance != null)
        {
            CursorControllerComplex.Instance.SetToMode(ModeOfCursor.Default);
            Debug.Log("[Victory] Cursor set to visible");
        }
        
        // Destroy the UIPiece (example piece) if it exists
        GameObject uiPiece = GameObject.Find("UIPiece");
        if (uiPiece != null)
        {
            Destroy(uiPiece);
            Debug.Log("[Victory] Destroyed UIPiece");
        }
        
        // Hide the select piece menu
        if (selectPieceMenu != null)
        {
            selectPieceMenu.SetActive(false);
        }
        
        // Stop battle music and play end game music
        if (battleMusicSource != null)
        {
            battleMusicSource.Stop();
        }
        if (endGameMusic != null && battleMusicSource != null)
        {
            battleMusicSource.clip = endGameMusic;
            battleMusicSource.Play();
            Debug.Log("[Victory] Playing end game music");
        }
        
        // Enable rematch button
        if (rematchButton != null)
        {
            rematchButton.SetActive(true);
            Debug.Log("[Victory] Rematch button enabled");
        }
        
        // Disable game controls
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        whiteSelectingPiece = false;
        blackSelectingPiece = false;
        
        // Determine if this player won or lost
        bool thisPlayerWon = (isWhite && winnerIsWhite) || (!isWhite && !winnerIsWhite);
        
        // Store result for RematchGame to use
        lastGameResult = thisPlayerWon;
        
        string resultMessage;
        if (thisPlayerWon)
        {
            resultMessage = $"VICTORY!\n\nYou Won!\n\n4 {winningAttribute}";
            Debug.Log($"[Victory] {(isWhite ? "White" : "Black")} player WON with 4 {winningAttribute}!");
            
            // Update button text based on arcade mode
            bool isArcadeMode = ArcadeModeManager.Instance != null && ArcadeModeManager.Instance.IsArcadeModeActive();
            if (rematchButtonText != null)
            {
                rematchButtonText.text = isArcadeMode ? "Continue" : "Play Again";
            }
            
            // NOTE: Win reactions now handled by ComputerOpponent with CharacterVoiceData
        }
        else
        {
            resultMessage = $"DEFEAT\n\nYou Lost\n\n4 {winningAttribute}";
            Debug.Log($"[Victory] {(isWhite ? "White" : "Black")} player LOST to 4 {winningAttribute}");
            
            // Loss always shows "Play Again"
            if (rematchButtonText != null)
            {
                rematchButtonText.text = "Play Again";
            }
        }
        
        // Show victory panel if available
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            if (victoryText != null)
            {
                victoryText.text = resultMessage;
            }
        }
        else
        {
            Debug.LogWarning("[Victory] No victory panel assigned! Result will show in turn action text.");
        }
        
        // ALWAYS update turn action text to show result on main board
        if (turnActionText != null)
        {
            turnActionText.text = resultMessage;
            Debug.Log($"[Victory] Set turnActionText to: {resultMessage}");
        }
        
        // Notify Arcade Mode Manager if in arcade mode
        if (ArcadeModeManager.Instance != null && ArcadeModeManager.Instance.IsArcadeModeActive())
        {
            Debug.Log("[Victory] Notifying ArcadeModeManager of round completion");
            ArcadeModeManager.Instance.OnRoundComplete(thisPlayerWon);
        }
    }

    // Method to return to menu - call this from your rematch button
    public void RematchGame()
    {
        Debug.Log($"[RematchGame] Called - lastGameResult: {(lastGameResult ? "WIN" : "LOSS")}");
        
        // Check if we're in arcade mode
        bool isArcadeMode = ArcadeModeManager.Instance != null && ArcadeModeManager.Instance.IsArcadeModeActive();
        
        // Common cleanup: Destroy pieces and clear state
        DestroyAllPiecesAndHighlights();
        pieces = new Piece[4, 4];
        sideBoard = new Piece[2, 8];
        selectedPiece = null;
        pendingGivenPiece = null;
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        whiteSelectingPiece = false;
        blackSelectingPiece = false;
        
        // Clear single-player flag
        PlayerPrefs.SetInt("IsSinglePlayer", 0);
        PlayerPrefs.Save();
        
        // Hide victory UI
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (rematchButton != null) rematchButton.SetActive(false);
        if (selectPieceMenu != null) selectPieceMenu.SetActive(false);
        
        // Reset game state
        gameState.Value = GameState.WaitingForPlayers;
        
        if (isArcadeMode)
        {
            if (lastGameResult)
            {
                // PLAYER WON - Advance to next opponent and show SelectScreen
                Debug.Log("[RematchGame] Player won - advancing to next opponent");
                
                // Stop battle music
                if (battleMusicSource != null && battleMusicSource.isPlaying)
                {
                    battleMusicSource.Stop();
                    Debug.Log("[RematchGame] Stopped battle music");
                }
                
                // Notify ArcadeModeManager and advance to next opponent immediately
                if (ArcadeModeManager.Instance != null)
                {
                    ArcadeModeManager.Instance.OnRoundComplete(true);
                    ArcadeModeManager.Instance.SetupNextOpponent();
                    Debug.Log("[RematchGame] Advanced to next opponent");
                }
                
                // Re-enable cursor for menu interaction
                Cursor.visible = true;
                if (CursorControllerComplex.Instance != null)
                {
                    // Enable cursor canvas for SelectScreen
                    CursorControllerComplex.Instance.SetCursorCanvasActive(true);
                    
                    CursorControllerComplex.Instance.SetToMode(ModeOfCursor.Default);
                    // Force show cursor in default mode for menu
                    var spriteCursor = CursorControllerComplex.Instance.GetComponentInChildren<SpriteCursor>();
                    if (spriteCursor != null)
                    {
                        spriteCursor.Show();
                        spriteCursor.SetMode(ModeOfCursor.Default);
                    }
                    Debug.Log("[RematchGame] Cursor re-enabled for SelectScreen");
                }
                
                // Show SelectScreen with arcade screen active
                if (SelectScreenManager.Instance != null)
                {
                    SelectScreenManager.Instance.gameObject.SetActive(true);
                    
                    // Play select screen music
                    SelectScreenManager.Instance.PlaySelectScreenMusic();
                    
                    // Disable main camera to fix cursor visibility
                    if (Camera.main != null)
                    {
                        Camera.main.gameObject.SetActive(false);
                        Debug.Log("[RematchGame] Disabled main camera for SelectScreen");
                    }
                    
                    // Show arcade screen, hide start screen
                    if (SelectScreenManager.Instance.arcadeScreen != null)
                    {
                        SelectScreenManager.Instance.arcadeScreen.SetActive(true);
                    }
                    if (SelectScreenManager.Instance.startScreen != null)
                    {
                        SelectScreenManager.Instance.startScreen.SetActive(false);
                    }
                    
                    Debug.Log("[RematchGame] Showing SelectScreen with arcade screen for next opponent");
                }
            }
            else
            {
                // PLAYER LOST - Exit arcade mode, return to start screen
                Debug.Log("[RematchGame] Player lost - exiting arcade mode");
                
                // End arcade mode
                if (ArcadeModeManager.Instance != null)
                {
                    ArcadeModeManager.Instance.QuitArcade();
                }
                
                // Stop battle music
                if (battleMusicSource != null && battleMusicSource.isPlaying)
                {
                    battleMusicSource.Stop();
                    Debug.Log("[RematchGame] Stopped battle music after loss");
                }
                
                // Re-enable cursor for menu interaction
                Cursor.visible = true;
                if (CursorControllerComplex.Instance != null)
                {
                    // Enable cursor canvas for SelectScreen
                    CursorControllerComplex.Instance.SetCursorCanvasActive(true);
                    
                    CursorControllerComplex.Instance.SetToMode(ModeOfCursor.Default);
                    // Force show cursor in default mode for menu
                    var spriteCursor = CursorControllerComplex.Instance.GetComponentInChildren<SpriteCursor>();
                    if (spriteCursor != null)
                    {
                        spriteCursor.Show();
                        spriteCursor.SetMode(ModeOfCursor.Default);
                    }
                    Debug.Log("[RematchGame] Cursor re-enabled for SelectScreen after loss");
                }
                
                // Show SelectScreen with start screen active
                if (SelectScreenManager.Instance != null)
                {
                    SelectScreenManager.Instance.gameObject.SetActive(true);
                    
                    // Play select screen music
                    SelectScreenManager.Instance.PlaySelectScreenMusic();
                    
                    // Disable main camera to fix cursor visibility
                    if (Camera.main != null)
                    {
                        Camera.main.gameObject.SetActive(false);
                        Debug.Log("[RematchGame] Disabled main camera for SelectScreen after loss");
                    }
                    
                    // Show start screen, hide arcade screen
                    if (SelectScreenManager.Instance.startScreen != null)
                    {
                        SelectScreenManager.Instance.startScreen.SetActive(true);
                    }
                    if (SelectScreenManager.Instance.arcadeScreen != null)
                    {
                        SelectScreenManager.Instance.arcadeScreen.SetActive(false);
                    }
                    
                    Debug.Log("[RematchGame] Showing SelectScreen with start screen after loss");
                }
            }
            return;
        }
        
        // Not in arcade mode - handle network or regular rematch
        bool isNetworked = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        
        if (isNetworked)
        {
            // Shutdown network connection first
            Debug.Log("[RematchGame] Shutting down network connection...");
            NetworkManager.Singleton.Shutdown();
        }
        
        // Load the Menu scene - this will reset all game state
        Debug.Log("[RematchGame] Loading Menu scene...");
        SceneManager.LoadScene("Menu");
    }

    // Reset the current match in-place (keep player in Game scene)
    // This clears the board and sideboard, regenerates pieces and resets state.
    public void ResetMatch()
    {
        Debug.Log("[ResetMatch] Requested");
        bool networked = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

        if (networked)
        {
            if (IsServer)
            {
                Debug.Log("[ResetMatch] Server performing reset and notifying clients");
                InternalReset();
                ResetMatchClientRpc();
            }
            else
            {
                Debug.Log("[ResetMatch] Client requested reset - asking server to perform reset");
                RequestResetServerRpc();
            }
        }
        else
        {
            Debug.Log("[ResetMatch] Single-player reset");
            InternalReset();
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestResetServerRpc(ServerRpcParams rpcParams = default)
    {
        if (!IsServer)
        {
            Debug.LogWarning("[RequestResetServerRpc] Ignoring request on non-server");
            return;
        }
        Debug.Log("[RequestResetServerRpc] Server received reset request from client - performing reset");
        InternalReset();
        ResetMatchClientRpc();
    }

    [ClientRpc]
    private void ResetMatchClientRpc()
    {
        Debug.Log("[ResetMatchClientRpc] Received - performing local reset");
        InternalReset();
    }

    // Internal reset implementation - idempotent and safe to call on all clients/server
    private void InternalReset()
    {
        Debug.Log("[InternalReset] Performing full reset: destroying pieces and restarting match");

        // Destroy everything generated at runtime (board pieces, sideboard pieces, highlights, previews)
        DestroyAllPiecesAndHighlights();

        // Clear selection state
        selectedPiece = null;
        pendingGivenPiece = null;

        // Clear lists
        if (forcedPieces != null) forcedPieces.Clear(); else forcedPieces = new List<Piece>();
        if (winningPieces != null) winningPieces.Clear();

        // Hide UI elements
        if (selectPieceMenu != null) selectPieceMenu.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (rematchButton != null) rematchButton.SetActive(false);

        // Reset flags
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        whiteSelectingPiece = false;
        blackSelectingPiece = false;
        isTurnOne = true;

        // Reset network turn to default (white starts) on server
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && IsServer)
        {
            isNetworkWhiteTurn.Value = true;
        }

        // Start a fresh match (this will regenerate sideboard/board and set cameras/UI)
        StartMatch();

        Debug.Log("[InternalReset] Reset complete");
    }

    // Public method to initialize or restart the match (build sideboard/board, set cameras, UI)
    public void StartMatch()
    {
        Debug.Log("[StartMatch] Initializing match state and generating board");

        // Clear any lingering runtime objects before building
        DestroyAllPiecesAndHighlights();

        // Reset arrays
        pieces = new Piece[4,4];
        sideBoard = new Piece[2,8];

        // Ensure UI hidden
        if (selectPieceMenu != null) selectPieceMenu.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (rematchButton != null) rematchButton.SetActive(false);

        // Generate board (server will broadcast order to clients)
        GenerateBoard();

        // Reset camera to sideboard view by default
        if (sideboardCamera != null)
        {
            if (mainCamera != null) mainCamera.gameObject.SetActive(false);
            sideboardCamera.gameObject.SetActive(true);
            activeCamera = sideboardCamera;
            sideboardCamera.orthographicSize = normalSideboardZoom;
        }
        if (mainCamera != null)
            mainCamera.fieldOfView = normalBoardZoom;

        if (turnActionCanvas != null)
            turnActionCanvas.worldCamera = activeCamera;

        // Reset animator and cursor
        if (cameraAnimator != null)
        {
            cameraAnimator.SetBool("HostGame", false);
            cameraAnimator.SetBool("CameraZoom", false);
            cameraAnimator.SetBool("CameraHelp", false);
        }
        if (CursorControllerComplex.Instance != null)
        {
            CursorControllerComplex.Instance.SetToMode(ModeOfCursor.Default);
            CursorControllerComplex.Instance.ShowCursorOffBoard();
        }

        // Reset gameplay flags
        isTurnOne = true;
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        whiteSelectingPiece = false;
        blackSelectingPiece = false;
        forcedPieces = new List<Piece>();

        // Decide starting roles
        bool isSinglePlayer = PlayerPrefs.GetInt("IsSinglePlayer", 0) == 1 || (NetworkManager.Singleton == null || NetworkManager.Singleton.IsListening);
        if (isSinglePlayer)
        {
            isWhite = true;
            whiteSelectingPiece = true;
            blackSelectingPiece = false;
        }
        else
        {
            bool startWhite = isNetworkWhiteTurn.Value;
            isWhite = startWhite;
            whiteSelectingPiece = startWhite;
            blackSelectingPiece = !startWhite;
        }

        UpdateTurnActionUI();

        Debug.Log("[StartMatch] Match initialization complete");
    }

    // Destroy all dynamically-created pieces and highlight objects
    private void DestroyAllPiecesAndHighlights()
    {
        // Destroy board pieces
        if (pieces != null)
        {
            for (int i = 0; i < pieces.GetLength(0); i++)
            {
                for (int j = 0; j < pieces.GetLength(1); j++)
                {
                    if (pieces[i, j] != null)
                    {
                        Destroy(pieces[i, j].gameObject);
                        pieces[i, j] = null;
                    }
                }
            }
        }

        // Destroy sideboard pieces
        if (sideBoard != null)
        {
            for (int i = 0; i < sideBoard.GetLength(0); i++)
            {
                for (int j = 0; j < sideBoard.GetLength(1); j++)
                {
                    if (sideBoard[i, j] != null)
                    {
                        Destroy(sideBoard[i, j].gameObject);
                        sideBoard[i, j] = null;
                    }
                }
            }
        }

        // Destroy any UI preview piece named UIPiece
        GameObject uiPreview = GameObject.Find("UIPiece");
        if (uiPreview != null) Destroy(uiPreview);

        // Destroy winning highlights
        if (winningHighlights != null)
        {
            foreach (var h in winningHighlights)
            {
                if (h != null) Destroy(h);
            }
            winningHighlights.Clear();
        }

        // Also clear any stored winning pieces
        if (winningPieces != null)
        {
            winningPieces.Clear();
        }

        // Destroy any spawned objects that are children of the "Board" GameObject
        GameObject boardRoot = GameObject.Find("Board");
        if (boardRoot != null)
        {
            Debug.Log("[DestroyAllPiecesAndHighlights] Found Board root - destroying its children");
            List<GameObject> children = new List<GameObject>();
            foreach (Transform t in boardRoot.transform)
            {
                if (t != null && t.gameObject != null)
                    children.Add(t.gameObject);
            }
            foreach (var c in children)
            {
                Debug.Log($"[DestroyAllPiecesAndHighlights] Destroying Board child: {c.name}");
                Destroy(c);
            }
        }
        else
        {
            // Fallback: destroy any GameObjects currently on the Board layer (except objects explicitly named "Board")
            int boardLayer = LayerMask.NameToLayer("Board");
            if (boardLayer >= 0)
            {
                Debug.Log("[DestroyAllPiecesAndHighlights] Board root not found - destroying objects on Board layer");
                GameObject[] all = GameObject.FindObjectsOfType<GameObject>();
                List<GameObject> toDestroy = new List<GameObject>();
                foreach (var go in all)
                {
                    if (go == null) continue;
                    if (go.name == "Board") continue; // keep root if present
                    if (go.layer == boardLayer)
                    {
                        toDestroy.Add(go);
                    }
                }
                foreach (var d in toDestroy)
                {
                    Debug.Log($"[DestroyAllPiecesAndHighlights] Destroying layer-board object: {d.name}");
                    Destroy(d);
                }
            }
        }

        // Destroy any lingering UI preview named UIPiece (defensive cleanup in case it wasn't under Board)
        GameObject uiPreviewFallback = GameObject.Find("UIPiece");
        if (uiPreviewFallback != null)
        {
            Debug.Log("[DestroyAllPiecesAndHighlights] Destroying fallback UIPiece");
            Destroy(uiPreviewFallback);
        }

        // Reset forced pieces list and piece arrays to clean state
        if (forcedPieces != null) forcedPieces.Clear();
        pieces = new Piece[4,4];
        sideBoard = new Piece[2,8];
    }

    public void ChatMessage(string message)
    {
        // Instantiate the message prefab
        GameObject go = Instantiate(messagePrefab) as GameObject;
        go.transform.SetParent(chatMessageContainer, false); // false = keep local scale
        
        // Reset transform to ensure proper UI scaling
        RectTransform rectTransform = go.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.localScale = Vector3.one;
            rectTransform.localPosition = Vector3.zero;
        }

        // Set the message text
        TextMeshProUGUI textComponent = go.GetComponentInChildren<TextMeshProUGUI>();
        if (textComponent != null)
        {
            textComponent.text = message;
            textComponent.fontSize = 14f; // Set consistent font size
        }
        
        Debug.Log("Chat Message: " + message);
    }

    public void SendChatMessage()
    {
        string i = GameObject.Find("MessageInput").GetComponent<TMP_InputField>().text;
        if (i == "")
        {
            return;
        }
        // client.Send("CMSG|" + i); // Removed - using NGO RPC instead
        SendChatMessageServerRpc(i);
        GameObject.Find("MessageInput").GetComponent<TMP_InputField>().text = "";
    }

    [ServerRpc(RequireOwnership = false)]
    private void SendChatMessageServerRpc(string message, ServerRpcParams rpcParams = default)
    {
        // Get the client ID that sent the message
        ulong clientId = rpcParams.Receive.SenderClientId;
        
        // Use stored player name, fallback to Player {clientId}
        string playerName = PlayerPrefs.GetString("PlayerName", $"Player {clientId}");
        
        // Broadcast to all clients
        BroadcastChatMessageClientRpc(playerName + ": " + message);
    }

    [ClientRpc]
    private void BroadcastChatMessageClientRpc(string message)
    {
        ChatMessage(message);
    }

    // ========================================================================
    // AI HELPER METHODS FOR COMPUTER OPPONENT
    // ========================================================================
    
    /// <summary>
    /// Called by AI to select and give a piece to the player (single-player mode only)
    /// BLACK AI selects a piece and gives it to WHITE player
    /// </summary>
    public void AISelectAndGivePiece(int x, int y)
    {
        Piece piece = sideBoard[x, y];
        if (piece == null)
        {
            Debug.LogError($"[AI] No piece at sideboard[{x},{y}]");
            return;
        }
        
        Debug.Log($"[AI] BLACK selecting and giving piece: {piece.name} at [{x},{y}] to WHITE player");
        
        int pieceId = piece.GetPieceId();
        
        // Hide the AI's copy of the piece
        piece.gameObject.SetActive(false);
        
        // Update game state: BLACK finished selecting, now WHITE places
        blackSelectingPiece = false;
        whitePlacingPiece = true; // Player (white) will now place the piece
        isWhiteTurn = true; // WHITE's turn to place
        
        // Call ReceiveGivenPiece to properly set up the piece for the player
        // This will handle piece activation, audio, camera switching, and cursor following
        ReceiveGivenPiece(x, y, pieceId);
        
        Debug.Log($"[AI] Piece given to WHITE player, they can now place it");
    }
    
    /// <summary>
    /// Called by AI to place a piece on the board (single-player mode only)
    /// BLACK AI places the piece that WHITE player gave it
    /// </summary>
    public void AIPlacePiece(int x, int y)
    {
        // Find the piece that was given to the AI (should be the pendingGivenPiece or find it)
        Piece pieceToPlace = null;
        
        // Find the piece that black should be placing (hidden piece on sideboard)
        for (int sx = 0; sx < 2; sx++)
        {
            for (int sy = 0; sy < 8; sy++)
            {
                Piece p = sideBoard[sx, sy];
                if (p != null && !p.gameObject.activeSelf)
                {
                    // This is likely the piece that was given to black
                    pieceToPlace = p;
                    break;
                }
            }
            if (pieceToPlace != null) break;
        }
        
        if (pieceToPlace == null)
        {
            Debug.LogError("[AI] Could not find piece to place!");
            return;
        }
        
        Debug.Log($"[AI] BLACK placing piece {pieceToPlace.name} at board[{x},{y}]");
        
        // Store original sideboard position before changing it
        int originalX = pieceToPlace.x;
        int originalY = pieceToPlace.y;
        
        // Place the piece on the board
        pieces[x, y] = pieceToPlace;
        pieceToPlace.x = x;
        pieceToPlace.y = y;
        
        // Make it visible and move it
        pieceToPlace.gameObject.SetActive(true);
        
        // Re-enable the collider (it was disabled when given to AI)
        Collider col = pieceToPlace.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = true;
        }
        
        MovePiece(pieceToPlace, x, y, placePieceOffset, boardOffset);
        
        // Remove from sideboard using the original coordinates
        sideBoard[originalX, originalY] = null;
        
        // Check for victory (CheckVictory handles everything internally)
        CheckVictory(x, y);
        
        // Only continue turn logic if game is not over
        if (gameState.Value == GameState.GameOver)
        {
            Debug.Log("[AIPlacePiece] Game over detected - stopping AI turn logic");
            blackPlacingPiece = false;
            blackSelectingPiece = false;
            return;
        }
        
        // After BLACK places, BLACK now selects a piece for WHITE
        blackPlacingPiece = false;
        blackSelectingPiece = true; // BLACK (AI) will now select a piece for WHITE
        isWhiteTurn = false; // BLACK's turn to select
        
        UpdateTurnActionUI();
    }
    
    /// <summary>
    /// Helper method to find a piece by its ID
    /// </summary>
    private Piece FindPieceById(int pieceId)
    {
        // Search in sideboard
        for (int x = 0; x < 2; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Piece p = sideBoard[x, y];
                if (p != null && p.GetPieceId() == pieceId)
                {
                    return p;
                }
            }
        }
        
        // Search on board
        for (int x = 0; x < 4; x++)
        {
            for (int y = 0; y < 4; y++)
            {
                Piece p = pieces[x, y];
                if (p != null && p.GetPieceId() == pieceId)
                {
                    return p;
                }
            }
        }
        
        return null;
    }

    // Instantiate a piece prefab by name, with optional position and parent
    private GameObject InstantiatePrefabFromName(string name, Vector3 pos, Transform parent)
    {
        GameObject prefab = null;
        switch (name)
        {
            case "quarto_black_tall_square_solid": prefab = blackTallSquareSolid; break;
            case "quarto_black_short_square_solid": prefab = blackShortSquareSolid; break;
            case "quarto_black_tall_circle_solid": prefab = blackTallCircleSolid; break;
            case "quarto_black_short_circle_solid": prefab = blackShortCircleSolid; break;
            case "quarto_black_tall_square_hollow": prefab = blackTallSquareHollow; break;
            case "quarto_black_short_square_hollow": prefab = blackShortSquareHollow; break;
            case "quarto_black_tall_circle_hollow": prefab = blackTallCircleHollow; break;
            case "quarto_black_short_circle_hollow": prefab = blackShortCircleHollow; break;
            case "quarto_white_tall_square_solid": prefab = whiteTallSquareSolid; break;
            case "quarto_white_short_square_solid": prefab = whiteShortSquareSolid; break;
            case "quarto_white_tall_circle_solid": prefab = whiteTallCircleSolid; break;
            case "quarto_white_short_circle_solid": prefab = whiteShortCircleSolid; break;
            case "quarto_white_tall_square_hollow": prefab = whiteTallSquareHollow; break;
            case "quarto_white_short_square_hollow": prefab = whiteShortSquareHollow; break;
            case "quarto_white_tall_circle_hollow": prefab = whiteTallCircleHollow; break;
            case "quarto_white_short_circle_hollow": prefab = whiteShortCircleHollow; break;
            default: prefab = whitePiecePrefab; break;
        }
        if (parent != null)
            return Instantiate(prefab, pos, Quaternion.identity, parent);
        else
            return Instantiate(prefab, pos, Quaternion.identity);
    }
}