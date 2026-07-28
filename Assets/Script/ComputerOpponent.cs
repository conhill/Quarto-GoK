using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controls the AI opponent behavior in single-player mode.
/// The AI plays as BLACK with configurable difficulty levels.
/// </summary>
public class ComputerOpponent : MonoBehaviour
{
    public static ComputerOpponent Instance { get; private set; }
    
    public enum Difficulty
    {
        Easy,   // Random piece selection, random placement
        Medium, // Smart piece selection (avoid giving wins), random placement
        Hard    // Smart piece selection + smart placement (find winning moves)
    }
    
    [Header("AI Settings")]
    [SerializeField] private float thinkingDelay = 1.5f; // Time before AI makes a move
    [SerializeField] private bool isEnabled = false; // Whether AI is active
    [SerializeField] private Difficulty difficulty = Difficulty.Easy; // AI difficulty level
    
    private CheckersBoard board;
    private bool isProcessingMove = false;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[ComputerOpponent] AI opponent initialized");
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Start()
    {
        // Try to get CheckersBoard, but it might not be initialized yet
        // Update() will retry if null
        board = CheckersBoard.Instance;
    }
    
    private void Update()
    {
        if (!isEnabled || isProcessingMove)
        {
            return;
        }
        
        // CRITICAL: Skip if we're in multiplayer mode
        // ComputerOpponent should ONLY run in single-player
        bool isMultiplayer = (Unity.Netcode.NetworkManager.Singleton != null && 
                              Unity.Netcode.NetworkManager.Singleton.IsListening);
        
        if (isMultiplayer)
        {
            // Multiplayer detected - disable AI and exit
            if (isEnabled)
            {
                isEnabled = false;
            }
            return;
        }
        
        if (board == null)
        {
            // Try to get the board again if it's null
            board = CheckersBoard.Instance;
            if (board == null)
            {
                return;
            }
        }
        
        // CRITICAL FIX: Check isProcessingMove BEFORE starting coroutine
        // Previous code could start multiple coroutines per frame
        if (board != null && !board.isWhiteTurn)
        {
            if (board.blackSelectingPiece)
            {
                isProcessingMove = true; // Set BEFORE starting coroutine
                StartCoroutine(AISelectPiece());
            }
            else if (board.blackPlacingPiece)
            {
                isProcessingMove = true; // Set BEFORE starting coroutine
                StartCoroutine(AIPlacePiece());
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
    }
    
    /// <summary>
    /// Enable or disable the AI opponent
    /// </summary>
    public void SetEnabled(bool enabled)
    {
        isEnabled = enabled;
    }
    
    /// <summary>
    /// Set the AI difficulty level
    /// </summary>
    public void SetDifficulty(Difficulty newDifficulty)
    {
        difficulty = newDifficulty;
        Debug.Log($"[ComputerOpponent] Difficulty set to: {difficulty}");
    }
    
    /// <summary>
    /// AI selects a piece from the sideboard to give to the player
    /// Difficulty affects piece selection strategy
    /// </summary>
    private IEnumerator AISelectPiece()
    {
        isProcessingMove = true;
        // Play positive voice (category 1) from opponent character
        PlayOpponentVoice(1);
        
        // Wait to simulate thinking
        yield return new WaitForSeconds(thinkingDelay);
        
        // Find all available pieces on the sideboard
        List<Vector2Int> availablePieces = new List<Vector2Int>();
        
        for (int x = 0; x < 2; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Piece piece = board.sideBoard[x, y];
                if (piece != null && piece.gameObject.activeSelf)
                {
                    availablePieces.Add(new Vector2Int(x, y));
                }
            }
        }
        
        if (availablePieces.Count == 0)
        {
            Debug.LogError("[ComputerOpponent] No available pieces to select!");
            isProcessingMove = false;
            yield break;
        }
        
        Vector2Int selectedPos;
        
        // Difficulty-based piece selection
        switch (difficulty)
        {
            case Difficulty.Easy:
                // Easy: Random selection
                selectedPos = availablePieces[Random.Range(0, availablePieces.Count)];
                Debug.Log($"[AI-Easy] Selected random piece at [{selectedPos.x},{selectedPos.y}]");
                break;
                
            case Difficulty.Medium:
            case Difficulty.Hard:
                // Medium/Hard: Avoid giving pieces that would let opponent win
                selectedPos = SelectSafePiece(availablePieces);
                Debug.Log($"[AI-{difficulty}] Selected safe piece at [{selectedPos.x},{selectedPos.y}]");
                break;
                
            default:
                selectedPos = availablePieces[Random.Range(0, availablePieces.Count)];
                break;
        }
        
        // Simulate the selection by calling the board's method
        board.AISelectAndGivePiece(selectedPos.x, selectedPos.y);
        
        isProcessingMove = false;
    }
    
    /// <summary>
    /// AI places the piece it received on the board
    /// Difficulty affects placement strategy
    /// </summary>
    private IEnumerator AIPlacePiece()
    {
        isProcessingMove = true;
        // No reaction here; category 3 is now triggered when player places a piece
        // Wait to simulate thinking
        yield return new WaitForSeconds(thinkingDelay);
        
        // Find all empty spots on the board
        List<Vector2Int> emptySpots = new List<Vector2Int>();
        
        for (int x = 0; x < 4; x++)
        {
            for (int y = 0; y < 4; y++)
            {
                if (board.pieces[x, y] == null)
                {
                    emptySpots.Add(new Vector2Int(x, y));
                }
            }
        }
        
        if (emptySpots.Count == 0)
        {
            Debug.LogError("[ComputerOpponent] No empty spots to place piece!");
            isProcessingMove = false;
            yield break;
        }
        
        Vector2Int placePos;
        
        // Difficulty-based placement
        switch (difficulty)
        {
            case Difficulty.Easy:
            case Difficulty.Medium:
                // Easy/Medium: Random placement
                placePos = emptySpots[Random.Range(0, emptySpots.Count)];
                Debug.Log($"[AI-{difficulty}] Placing at random position [{placePos.x},{placePos.y}]");
                break;
                
            case Difficulty.Hard:
                // Hard: Look for winning moves, otherwise random
                placePos = FindWinningMove(emptySpots);
                if (placePos.x >= 0)
                {
                    Debug.Log($"[AI-Hard] Found WINNING move at [{placePos.x},{placePos.y}]!");
                }
                else
                {
                    placePos = emptySpots[Random.Range(0, emptySpots.Count)];
                    Debug.Log($"[AI-Hard] No winning move, placing random at [{placePos.x},{placePos.y}]");
                }
                break;
                
            default:
                placePos = emptySpots[Random.Range(0, emptySpots.Count)];
                break;
        }
        
        // Place the piece
        board.AIPlacePiece(placePos.x, placePos.y);
        
        isProcessingMove = false;
    }
    
    
    // ==================== AI STRATEGY METHODS ====================
    
    /// <summary>
    /// Selects a "safe" piece to give to opponent (Medium/Hard difficulty)
    /// Tries to avoid giving pieces that would create a winning move for the opponent
    /// </summary>
    private Vector2Int SelectSafePiece(List<Vector2Int> availablePieces)
    {
        List<Vector2Int> safePieces = new List<Vector2Int>();
        List<Vector2Int> dangerousPieces = new List<Vector2Int>();
        
        // Check each available piece
        foreach (var piecePos in availablePieces)
        {
            Piece piece = board.sideBoard[piecePos.x, piecePos.y];
            if (piece == null) continue;
            
            bool isDangerous = false;
            
            // Check if giving this piece would let opponent win on any empty spot
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    if (board.pieces[x, y] == null)
                    {
                        // Temporarily place piece to test
                        board.pieces[x, y] = piece;
                        
                        // Check if this creates a win
                        if (WouldCreateWin(x, y, piece))
                        {
                            isDangerous = true;
                        }
                        
                        // Remove temporary piece
                        board.pieces[x, y] = null;
                        
                        if (isDangerous) break;
                    }
                }
                if (isDangerous) break;
            }
            
            if (isDangerous)
            {
                dangerousPieces.Add(piecePos);
            }
            else
            {
                safePieces.Add(piecePos);
            }
        }
        
        // Prefer safe pieces, but if all are dangerous, pick randomly from dangerous
        if (safePieces.Count > 0)
        {
            Debug.Log($"[AI] Found {safePieces.Count} safe pieces (avoiding {dangerousPieces.Count} dangerous)");
            return safePieces[Random.Range(0, safePieces.Count)];
        }
        else
        {
            Debug.Log($"[AI] All {dangerousPieces.Count} pieces are dangerous - choosing randomly");
            return dangerousPieces[Random.Range(0, dangerousPieces.Count)];
        }
    }
    
    /// <summary>
    /// Finds a winning move for the AI (Hard difficulty)
    /// Returns position if found, otherwise returns (-1, -1)
    /// </summary>
    private Vector2Int FindWinningMove(List<Vector2Int> emptySpots)
    {
        // Get the piece that AI is about to place (should be hidden on sideboard)
        Piece pieceToPlace = null;
        for (int sx = 0; sx < 2; sx++)
        {
            for (int sy = 0; sy < 8; sy++)
            {
                Piece p = board.sideBoard[sx, sy];
                if (p != null && !p.gameObject.activeSelf)
                {
                    pieceToPlace = p;
                    break;
                }
            }
            if (pieceToPlace != null) break;
        }
        
        if (pieceToPlace == null)
        {
            Debug.LogWarning("[AI] Could not find piece to place!");
            return new Vector2Int(-1, -1);
        }
        
        // Test each empty spot to see if it creates a win
        foreach (var pos in emptySpots)
        {
            // Temporarily place piece
            board.pieces[pos.x, pos.y] = pieceToPlace;
            
            // Check if this creates a win
            bool isWin = WouldCreateWin(pos.x, pos.y, pieceToPlace);
            
            // Remove temporary piece
            board.pieces[pos.x, pos.y] = null;
            
            if (isWin)
            {
                return pos; // Found a winning move!
            }
        }
        
        return new Vector2Int(-1, -1); // No winning move found
    }
    
    /// <summary>
    /// Checks if placing a piece at (x, y) would create a winning combination
    /// Uses same logic as CheckersBoard victory checking
    /// </summary>
    private bool WouldCreateWin(int x, int y, Piece piece)
    {
        if (piece == null) return false;
        
        // Check rows, columns, diagonals, and 2x2 squares
        // This is a simplified version of checkRowColumnDiagBox
        
        // Check row
        if (CheckLine(new Vector2Int[] {
            new Vector2Int(0, y),
            new Vector2Int(1, y),
            new Vector2Int(2, y),
            new Vector2Int(3, y)
        })) return true;
        
        // Check column
        if (CheckLine(new Vector2Int[] {
            new Vector2Int(x, 0),
            new Vector2Int(x, 1),
            new Vector2Int(x, 2),
            new Vector2Int(x, 3)
        })) return true;
        
        // Check diagonals
        if (x == y && CheckLine(new Vector2Int[] {
            new Vector2Int(0, 0),
            new Vector2Int(1, 1),
            new Vector2Int(2, 2),
            new Vector2Int(3, 3)
        })) return true;
        
        if (x + y == 3 && CheckLine(new Vector2Int[] {
            new Vector2Int(0, 3),
            new Vector2Int(1, 2),
            new Vector2Int(2, 1),
            new Vector2Int(3, 0)
        })) return true;
        
        // Check 2x2 squares
        int[][] squares = new int[][] {
            new int[] { 0, 0 }, new int[] { 0, 1 }, new int[] { 1, 0 }, new int[] { 1, 1 },
            new int[] { 0, 1 }, new int[] { 0, 2 }, new int[] { 1, 1 }, new int[] { 1, 2 },
            new int[] { 1, 0 }, new int[] { 1, 1 }, new int[] { 2, 0 }, new int[] { 2, 1 },
            new int[] { 1, 1 }, new int[] { 1, 2 }, new int[] { 2, 1 }, new int[] { 2, 2 },
            new int[] { 0, 2 }, new int[] { 0, 3 }, new int[] { 1, 2 }, new int[] { 1, 3 },
            new int[] { 1, 2 }, new int[] { 1, 3 }, new int[] { 2, 2 }, new int[] { 2, 3 },
            new int[] { 2, 0 }, new int[] { 2, 1 }, new int[] { 3, 0 }, new int[] { 3, 1 },
            new int[] { 2, 1 }, new int[] { 2, 2 }, new int[] { 3, 1 }, new int[] { 3, 2 },
            new int[] { 2, 2 }, new int[] { 2, 3 }, new int[] { 3, 2 }, new int[] { 3, 3 }
        };
        
        for (int i = 0; i < squares.Length; i += 4)
        {
            Vector2Int[] square = new Vector2Int[] {
                new Vector2Int(squares[i][0], squares[i][1]),
                new Vector2Int(squares[i + 1][0], squares[i + 1][1]),
                new Vector2Int(squares[i + 2][0], squares[i + 2][1]),
                new Vector2Int(squares[i + 3][0], squares[i + 3][1])
            };
            
            // Check if (x, y) is in this square
            bool inSquare = false;
            foreach (var sq in square)
            {
                if (sq.x == x && sq.y == y)
                {
                    inSquare = true;
                    break;
                }
            }
            
            if (inSquare && CheckLine(square)) return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// Checks if 4 pieces in a line share a common attribute
    /// </summary>
    private bool CheckLine(Vector2Int[] positions)
    {
        if (positions.Length != 4) return false;
        
        Piece[] pieces = new Piece[4];
        for (int i = 0; i < 4; i++)
        {
            pieces[i] = board.pieces[positions[i].x, positions[i].y];
            if (pieces[i] == null) return false; // Line not complete
        }
        
        // Check if all share a common attribute using piece names
        // Names contain: white/black, tall/short, square/circle, solid/hollow
        
        bool allWhite = true, allBlack = true;
        bool allTall = true, allShort = true;
        bool allSquare = true, allCircle = true;
        bool allSolid = true, allHollow = true;
        
        foreach (Piece p in pieces)
        {
            string name = p.name.ToLower();
            
            if (!name.Contains("white")) allWhite = false;
            if (!name.Contains("black")) allBlack = false;
            if (!name.Contains("tall")) allTall = false;
            if (!name.Contains("short")) allShort = false;
            if (!name.Contains("square")) allSquare = false;
            if (!name.Contains("circle")) allCircle = false;
            if (!name.Contains("solid")) allSolid = false;
            if (!name.Contains("hollow")) allHollow = false;
        }
        
        return allWhite || allBlack || allTall || allShort || allSquare || allCircle || allSolid || allHollow;
    }
    
    /// <summary>
    /// Plays a voice clip from the opponent's character voice data
    /// ONLY plays in single-player mode to avoid playing during online multiplayer
    /// </summary>
    /// <param name="categoryIndex">1 = positive, 2 = negative/intense, 3 = thinking</param>
    public void PlayOpponentVoice(int categoryIndex)
    {
        // CRITICAL: Only play opponent voices in single-player mode
        // Check if we're in single-player by checking NetworkManager state
        bool isSinglePlayer = (Unity.Netcode.NetworkManager.Singleton == null || 
                               !Unity.Netcode.NetworkManager.Singleton.IsListening);
        if (!isSinglePlayer)
            return;
        if (ComputerOpponentCharacter.Instance == null)
        {
            Debug.LogWarning("[ComputerOpponent] ComputerOpponentCharacter instance not found!");
            return;
        }
        // Always pick the reaction line ONCE
        var reactionLine = ComputerOpponentCharacter.Instance.GetRandomOpponentReactionLine(categoryIndex);
        Sprite reactionSprite = ComputerOpponentCharacter.Instance.GetOpponentVoiceData()?.reactionImage;
        if (reactionLine == null || reactionLine.audioClip == null)
            return;
        // Log the audio file and text being played
        Debug.Log($"[ComputerOpponent] Playing opponent audio: '{reactionLine.audioClip.name}' | Text: '{reactionLine.text}'");
        // Log the sprite and texture info
        if (reactionSprite == null)
        {
            Debug.LogWarning("[ComputerOpponent] Opponent reaction Sprite is NULL! Check CharacterVoiceData.reactionImage assignment.");
        }
        else if (reactionSprite.texture == null)
        {
            Debug.LogWarning($"[ComputerOpponent] Opponent reaction Sprite '{reactionSprite.name}' has NULL texture! Check import settings (should be Sprite 2D/UI, not Atlas).");
        }
        else
        {
            Debug.Log($"[ComputerOpponent] Using reaction Sprite '{reactionSprite.name}' with texture '{reactionSprite.texture.name}'");
        }
        // Get or create audio source
        AudioSource audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        // Only play if not already playing
        if (audioSource.isPlaying)
        {
            Debug.Log("[ComputerOpponent] Opponent voice already playing - skipping new clip");
            return;
        }
        // Play audio and show bubble (guaranteed sync)
        audioSource.clip = reactionLine.audioClip;
        audioSource.Play();
        if (ReactionPanelLocator.Instance != null)
        {
            Texture tex = (reactionSprite != null && reactionSprite.texture != null) ? reactionSprite.texture : null;
            string text = reactionLine.text;
            ReactionPanelLocator.Instance.ShowReaction(tex, text, categoryIndex);
        }
    }
}
