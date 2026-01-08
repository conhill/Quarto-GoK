using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Unity.Netcode;

public class CheckersBoard : NetworkBehaviour
{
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
    private bool whiteSelectingPiece;
    private bool blackSelectingPiece;
    public bool whitePlacingPiece;
    public bool blackPlacingPiece;

    private bool isTurnOne;
    private Vector3 boardOffset = new Vector3(-2.0f, 0, -2.0f);
    private Vector3 sideBoardOffset = new Vector3(-2f, 0, -3.5f);
    private Vector3 pieceOffset = new Vector3(10f, 0.7f, -1f);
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
    private Client client;
    private bool isFirstTurn = true;
    public Animator cameraAnimator;

    public Canvas turnActionCanvas;

    public TextMeshProUGUI turnActionText;

    private Piece pendingGivenPiece;

    public Transform chatMessageContainer;
    public GameObject messagePrefab;

    public NetworkVariable<int[,]> boardState = new NetworkVariable<int[,]>(new int[4,4]);
    public NetworkVariable<bool> isNetworkWhiteTurn = new NetworkVariable<bool>(true);
    public NetworkVariable<GameState> gameState = new NetworkVariable<GameState>(GameState.WaitingForPlayers);

    public NetworkVariable<BoardState> networkBoard = new NetworkVariable<BoardState>(
        new BoardState { pieces = new int[16] }
    );

    private void Start()
    {
        Instance = this;
        Debug.Log("CheckersBoard Start");
        client = FindObjectOfType<Client>();
        Debug.Log("is client host");
        Debug.Log(client.isHost);
        if (client != null)
        {
            isWhite = client.isHost;
        }
        if (IsServer)
        {
            isNetworkWhiteTurn.Value = true; // White starts
        }
        else
        {
            Debug.LogWarning("Client not found! Defaulting isWhite to true.");
            isWhite = true;
        }
        if (isWhite)
        {
            whiteSelectingPiece = true;
            blackSelectingPiece = false;
            isWhiteTurn = true;
            isNetworkWhiteTurn.Value = true;
        }
        else
        {
            whiteSelectingPiece = false;
            blackSelectingPiece = true;
            isWhiteTurn = false;
            isNetworkWhiteTurn.Value = false;
        }
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        isTurnOne = true;
        forcedPieces = new List<Piece>();
        selectPieceMenu.SetActive(false);
        GenerateBoard();
        UpdateTurnActionUI();
    }

    public void Update()
    {
        UpdateMouseOver();
        UpdateSideBoardMouseOver();

        int x = (int)mouseOver.x;
        int y = (int)mouseOver.y;
        int x2 = (int)sideBoardMouseOver.x;
        int y2 = (int)sideBoardMouseOver.y;

        if (isNetworkWhiteTurn.Value)
        {
            if (isFirstTurn)
            {
                SwitchCameraToSideboard();
                isFirstTurn = false;
            }
            // Debug.Log()
            if (whitePlacingPiece && selectedPiece != null && !isTurnOne)
            {
                // Debug.Log("in piece drag for white");
                UpdatePieceDrag(selectedPiece);
            }
            if (Input.GetMouseButtonDown(0) && whitePlacingPiece)
            {
                // Debug.Log("Try Move call");
                TryMove(x2, y2, x, y);
            }
            if (Input.GetMouseButtonDown(0) && whiteSelectingPiece)
            {
                if (hoveredPieceName)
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
                Debug.Log("Try Move call");
                TryMove(x2, y2, x, y);
            }
            if (Input.GetMouseButtonDown(0) && blackSelectingPiece)
            {
                if (hoveredPieceName)
                {
                    SelectPiece(x2, y2);
                }
            }
        }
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
            selectPieceMenu.SetActive(false);
            sideboardCamera.gameObject.SetActive(true);
            activeCamera = sideboardCamera;
        }
        // }
    }

    void UpdateTurnActionUI()
    {
        Debug.Log("[UpdateTurnActionUI] Called. State: " +
            $"isWhite={isWhite}, isWhiteTurn={isNetworkWhiteTurn.Value}, " +
            $"whitePlacingPiece={whitePlacingPiece}, whiteSelectingPiece={whiteSelectingPiece}, " +
            $"blackPlacingPiece={blackPlacingPiece}, blackSelectingPiece={blackSelectingPiece}");

        if (turnActionText == null)
        {
            Debug.LogWarning("[UpdateTurnActionUI] turnActionText is null!");
            return;
        }

        // Placing piece
        if ((isWhite && whitePlacingPiece) || (!isWhite && blackPlacingPiece))
        {
            Debug.Log("[UpdateTurnActionUI] Showing: Place a Piece");
            turnActionText.SetText("Place a Piece");
        }
        // Selecting piece for opponent
        else if ((isWhite && whiteSelectingPiece) || (!isWhite && blackSelectingPiece))
        {
            Debug.Log("[UpdateTurnActionUI] Showing: Select a Piece for Opponent");
            turnActionText.SetText("Select a Piece for Opponent");
        }
        // Waiting for opponent to select a piece for you
        else if ((isWhite && blackSelectingPiece) || (!isWhite && whiteSelectingPiece))
        {
            Debug.Log("[UpdateTurnActionUI] Showing: Waiting for opponent to select a piece...");
            turnActionText.SetText("Waiting for opponent to select a piece...");
        }
        // Waiting for opponent to place a piece
        else if ((isWhite && blackPlacingPiece) || (!isWhite && whitePlacingPiece))
        {
            Debug.Log("[UpdateTurnActionUI] Showing: Waiting for opponent to place a piece...");
            turnActionText.SetText("Waiting for opponent to place a piece...");
        }
        else
        {
            Debug.Log("[UpdateTurnActionUI] Showing: Opponent is taking their turn...");
            turnActionText.SetText("Opponent is taking their turn...");
        }
    }

    public void SwitchCameraToMainBoard()
    {
        if (sideboardCamera != null) sideboardCamera.gameObject.SetActive(false);
        if (mainCamera != null) mainCamera.gameObject.SetActive(true);
        activeCamera = mainCamera;

        if (turnActionCanvas != null)
            turnActionCanvas.worldCamera = mainCamera;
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
        if (!Camera.main)
            return;

        RaycastHit hit;
        if (Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hit, 25.0f, LayerMask.GetMask("Board")))
        {
            mouseOver.x = (int)((hit.point.x / 2) - boardOffset.x);
            mouseOver.y = (int)((hit.point.z / 2) - boardOffset.z);
            boardTruePosition.x = (int)(hit.point.x - 0.75);
            boardTruePosition.z = (int)(hit.point.z);
        }
        else
        {
            mouseOver.x = -1;
            mouseOver.y = -1;
        }

        if (mouseOver.x >= 4 || mouseOver.y >= 4)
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
                // sideBoardMouseOver.x = Mathf.RoundToInt((hit.point.x - sideBoardOffset.x) / 2f);
                // sideBoardMouseOver.y = Mathf.RoundToInt((hit.point.z - sideBoardOffset.z) / 2f);
                // sideBoardMouseOver.x = Mathf.Clamp(sideBoardMouseOver.x, 0, 1);
                // sideBoardMouseOver.y = Mathf.Clamp(sideBoardMouseOver.y, 0, 7);
            }
            else
            {
                sideBoardMouseOver.x = -1;
                sideBoardMouseOver.y = -1;
                hoveredPieceName = null;
            }
        }
        else
        {
            sideBoardMouseOver.x = -1;
            sideBoardMouseOver.y = -1;
            hoveredPieceName = null;
        }
    }

    private void UpdatePieceDrag(Piece p)
    {
        if (!activeCamera)
        {
            Debug.Log("Unable to find main camera");
            return;
        }

        RaycastHit hit;
        if (Physics.Raycast(activeCamera.ScreenPointToRay(Input.mousePosition), out hit, 25.0f, LayerMask.GetMask("Board")))
        {
            p.transform.position = hit.point + Vector3.up;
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
            Transform imageTargetTransform = GameObject.Find("3DPiece").transform;

            if (imageTargetTransform != null)
            {
                GameObject playerPieceCollection = GameObject.Find("PlayerPiece");
                GameObject UIPiece = InstantiatePrefabFromName(selectedPiece.name.Replace("(Clone)", ""), Vector3.zero, playerPieceCollection != null ? playerPieceCollection.transform : null);
                UIPiece.layer = 8;
                GameObject pedestal = GameObject.Find("Pedestal");
                if (pedestal != null && UIPiece != null)
                {
                    UIPiece.transform.localPosition = pedestal.transform.localPosition;
                    UIPiece.transform.localRotation = pedestal.transform.localRotation;
                }
                UIPiece.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                float hardcodedHeightOffset = 2f;
                UIPiece.transform.localPosition = new Vector3(
                    pedestal.transform.localPosition.x,
                    pedestal.transform.localPosition.y + hardcodedHeightOffset,
                    pedestal.transform.localPosition.z
                );
                UIPiece.name = "UIPiece";
                if (activeCamera != null)
                {
                    Canvas canvas = FindObjectOfType<Canvas>();
                    if (canvas != null)
                    {
                        Vector3 cameraPosition = activeCamera.transform.position;
                        Vector3 canvasPosition = new Vector3(cameraPosition.x, cameraPosition.y, canvas.transform.position.z);
                        canvas.transform.position = canvasPosition;
                    }
                    else
                    {
                        Debug.LogError("Canvas not found in the scene.");
                    }
                }
            }
            selectPieceMenu.SetActive(true);
            if (isNetworkWhiteTurn.Value)
                whiteSelectingPiece = false;
            else
                blackSelectingPiece = false;
        }
    }
    [ServerRpc(RequireOwnership = false)]
    public void TryMoveServerRpc(int x1, int y1, int x2, int y2)
    {
        // This runs on the host/server and updates the board for everyone

        // You may want to validate the move here!

        // Example: update your board state (networkBoard or pieces array)
        // For now, let's just call your local TryMove with force=true
        TryMove(x1, y1, x2, y2, true);
        BoardState state = new BoardState { pieces = new int[16] };
        for (int x = 0; x < 4; x++)
            for (int y = 0; y < 4; y++)
                state.pieces[x * 4 + y] = pieces[x, y] != null ? pieces[x, y].GetPieceId() : -1; // Implement GetPieceId() in Piece

        networkBoard.Value = state;

        // Optionally, update your NetworkVariable<BoardState> here
        // (serialize your pieces array into networkBoard.Value)
    }

    [ServerRpc(RequireOwnership = false)]
    public void GivePieceToOpponentServerRpc(int x, int y)
    {
        // This is called by the player who is selecting a piece for the opponent.
        // The server tells all clients which piece was given.
        GivePieceToOpponentClientRpc(x, y);
    }

    [ClientRpc]
    private void GivePieceToOpponentClientRpc(int x, int y)
    {
        ReceiveGivenPiece(x, y);
    }

    public override void OnNetworkSpawn()
    {
            networkBoard.OnValueChanged += OnBoardChanged;
        isWhiteTurn.OnValueChanged += OnTurnChanged;
        gameState.OnValueChanged += OnGameStateChanged;
    }

    private void OnBoardChanged(BoardState oldState, BoardState newState)
    {
        for (int i = 0; i < 16; i++)
        {
            int x = i / 4;
            int y = i % 4;
            int pieceId = newState.pieces[i];

            if (pieceId == -1)
            {
                if (pieces[x, y] != null)
                {
                    Destroy(pieces[x, y].gameObject);
                    pieces[x, y] = null;
                }
            }
            else
            {
                if (pieces[x, y] == null || pieces[x, y].GetPieceId() != pieceId)
                {
                    if (pieces[x, y] != null)
                        Destroy(pieces[x, y].gameObject);

                    GameObject prefab = GetPrefabForPieceId(pieceId);
                    Vector3 pos = GetBoardPosition(x, y); // You must implement this!
                    GameObject go = Instantiate(prefab, pos, Quaternion.identity, transform);
                    Piece p = go.GetComponent<Piece>();
                    p.x = x;
                    p.y = y;
                    pieces[x, y] = p;
                }
            }
        }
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
        // You must implement this mapping based on your pieceId assignments
        // Example:
        switch (pieceId)
        {
            case 0: return whiteTallSquareSolid;
            case 1: return whiteShortSquareSolid;
            // ... and so on for all 16 pieces ...
            default: return null;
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
            else
            {
                Debug.LogError($"[TryMove] Remote move: No pendingGivenPiece for move from sideBoard[{x1},{y1}]!");
                return;
            }
        }

        Debug.Log("In try move");
        Debug.Log("Selecting Piece From " + selectedPieceOrigin.x + ":" + selectedPieceOrigin.y);
        Debug.Log(selectedPiece.name);
        if (selectedPiece != null)
        {
            selectedPiece.gameObject.SetActive(true);
            Debug.Log($"[TryMove] Placing piece '{selectedPiece.name}' from sideBoard[{selectedPieceOrigin.x},{selectedPieceOrigin.y}] to board[{x2},{y2}]");
        }

        if (x2 < 0 || x2 > 4 || y2 < 0 || y2 > 4)
        {
            Debug.Log("fail 1");
            return;
        }

        if (selectedPiece != null)
        {
            if (force || selectedPiece.ValidMove(pieces, x1, y1, x2, y2))
            {
                pieces[x2, y2] = selectedPiece;
                sideBoard[(int)selectedPieceOrigin.x, (int)selectedPieceOrigin.y] = null;
                Debug.Log("Placing Valid Piece at: " + x2 + " : " + y2);
                MovePiece(selectedPiece, x2, y2, placePieceOffset, boardOffset);
                // SwitchCameraToSideboard();
                Debug.Log("switch camera's and select piece for opponent");
                if (!force) // Only send if this is a local move
                {
                    Debug.Log($"[NETWORK] Sending move: CMOV|{selectedPieceOrigin.x}|{selectedPieceOrigin.y}|{x2}|{y2}");
                    // client.Send($"CMOV|{selectedPieceOrigin.x}|{selectedPieceOrigin.y}|{x2}|{y2}");
                    TryMoveServerRpc((int)selectedPieceOrigin.x, (int)selectedPieceOrigin.y, x2, y2);
                    return;
                }
                CheckVictory(x2, y2);
                whitePlacingPiece = false;
                blackPlacingPiece = false;
                selectedPiece = null;
                Debug.Log($"[TryMove] {(isWhite ? "White" : "Black")} client: Placed piece. isWhiteTurn BEFORE toggle: {isWhiteTurn}");
                isWhiteTurn = !isWhiteTurn;
                isNetworkWhiteTurn.Value = isWhiteTurn; // Update the network variable
                Debug.Log($"[TryMove] isWhiteTurn AFTER toggle: {isWhiteTurn}");
                Debug.Log($"[TryMove] isWhite: {isWhite}, whiteSelectingPiece: {whiteSelectingPiece}, blackSelectingPiece: {blackSelectingPiece}");
                if ((isNetworkWhiteTurn.Value && isWhite) || (!isNetworkWhiteTurn.Value && !isWhite))
                {
                    // It's this client's turn to select a piece for the opponent
                    if (isNetworkWhiteTurn.Value)
                        whiteSelectingPiece = true;
                    else
                        blackSelectingPiece = true;

                    SwitchCameraToSideboard();
                }
                else
                {
                    // It's not this client's turn, stay on main board and do not allow selection
                    whiteSelectingPiece = false;
                    blackSelectingPiece = false;
                    SwitchCameraToMainBoard();
                }
                Debug.Log(isNetworkWhiteTurn.Value + " " + whiteSelectingPiece + " " + blackSelectingPiece);
                UpdateTurnActionUI();
            }
            else
            {
                Debug.Log("fail 3");
                Debug.Log("Moving to " + x1 + ":" + y1);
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

        client.Send(msg);

        selectedPiece = null;
        startDrag = Vector2.zero;
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        if (isNetworkWhiteTurn.Value)
            whiteSelectingPiece = true;
        else
            blackSelectingPiece = true;
        isWhiteTurn = !isWhiteTurn;
        isNetworkWhiteTurn.Value = isWhiteTurn;
        Debug.Log("Checking Victory");
        CheckVictory(x, y);
        UpdateTurnActionUI();
    }

    public void GivePieceToOpponent()
    {
        DestoryUIPiece();
        Debug.Log("Switch Turns");
        Debug.Log(isWhiteTurn);
        if (selectedPiece != null)
        {
            Debug.Log($"[GivePiece] Giving piece at sideBoard[{selectedPiece.x},{selectedPiece.y}] which is '{selectedPiece.name}'");
            sideBoard[selectedPiece.x, selectedPiece.y] = null;
            Collider col = selectedPiece.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            selectedPiece.gameObject.SetActive(false);
        }
        // if (client != null)
        // {
        //     // client.SendGivePiece(selectedPiece.x, selectedPiece.y);
        // }
        GivePieceToOpponentServerRpc(selectedPiece.x, selectedPiece.y);
        if (IsServer)
        {
            isNetworkWhiteTurn.Value = !isNetworkWhiteTurn.Value;
        }
        whiteSelectingPiece = false;
        blackSelectingPiece = false;
        whitePlacingPiece = false;
        blackPlacingPiece = false;
        Debug.Log(isWhiteTurn);
        UpdateTurnActionUI();
    }

    public void CancelGivePiece()
    {
        selectedPiece = null;
        if (isNetworkWhiteTurn.Value)
            whiteSelectingPiece = true;
        else
            blackSelectingPiece = true;
        DestoryUIPiece();
        UpdateTurnActionUI();
    }

    public void ReceiveGivenPiece(int x, int y)
    {
        selectedPiece = sideBoard[x, y];
        pendingGivenPiece = selectedPiece;
        if (selectedPiece != null)
        {
            Debug.Log($"[ReceiveGivenPiece] Was given X: {x}, Y: {y} which is piece '{selectedPiece.name}' to place");
            selectedPieceOrigin = new Vector2(x, y);
            selectedPiece.gameObject.SetActive(true);
        }
        Debug.Log("Is White: " + isWhite);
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
        Debug.Log(blackPlacingPiece + " black placing piece and has a selectedPiece?" + selectedPiece != null);

        // Remove from sideboard so it can't be selected again
        sideBoard[x, y] = null;

        Collider col = selectedPiece.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        // Move the piece to the cursor position (or a default "floating" position)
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
        Debug.Log("Received piece to place: " + x + "," + y);
        UpdateTurnActionUI();
    }

    public void DestoryUIPiece()
    {
        Destroy(GameObject.Find("UIPiece"));
    }

    // --- Board and Piece Generation ---
    private void GenerateBoard()
    {
        int x = 0;
        for (var y = 0; y < 16; y++)
        {
            if (y == 8)
                x++;
            switch (y)
            {
                case 0: GeneratePieces("quarto_white_tall_square_solid", x, y); break;
                case 1: GeneratePieces("quarto_white_short_square_solid", x, y); break;
                case 2: GeneratePieces("quarto_black_tall_square_solid", x, y); break;
                case 3: GeneratePieces("quarto_black_short_square_solid", x, y); break;
                case 4: GeneratePieces("quarto_white_tall_circle_solid", x, y); break;
                case 5: GeneratePieces("quarto_white_short_circle_solid", x, y); break;
                case 6: GeneratePieces("quarto_black_tall_circle_solid", x, y); break;
                case 7: GeneratePieces("quarto_black_short_circle_solid", x, y); break;
                case 8: GeneratePieces("quarto_white_tall_square_hollow", x, y); break;
                case 9: GeneratePieces("quarto_white_short_square_hollow", x, y); break;
                case 10: GeneratePieces("quarto_black_tall_square_hollow", x, y); break;
                case 11: GeneratePieces("quarto_black_short_square_hollow", x, y); break;
                case 12: GeneratePieces("quarto_white_tall_circle_hollow", x, y); break;
                case 13: GeneratePieces("quarto_white_short_circle_hollow", x, y); break;
                case 14: GeneratePieces("quarto_black_tall_circle_hollow", x, y); break;
                case 15: GeneratePieces("quarto_black_short_circle_hollow", x, y); break;
            }
        }
    }

    private void GeneratePieces(string name, int x, int y)
    {
        if (y >= 8)
            y = y - 8;

        GameObject pf = InstantiatePrefabFromName(name, Vector3.zero, null);
        pf.transform.SetParent(transform);

        BoxCollider collider = pf.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.018f, 0.018f, 0.021f);
        Piece p = pf.GetComponent<Piece>();
        sideBoard[x, y] = p;
        p.x = x;
        p.y = y;

        Vector3 startPieceOffset = pieceOffset;
        if (name.IndexOf("short") > -1)
            startPieceOffset = pieceOffset + shortPieceHeightOffset;

        if (x > 8)
            MovePiece(p, x - 9, y - 8, startPieceOffset, sideBoardOffset);
        else
            MovePiece(p, x - 10, y, startPieceOffset, sideBoardOffset);
    }

    public GameObject InstantiatePrefabFromName(string name, Vector3 pos, Transform transformObj)
    {
        GameObject foundPiece;
        switch (name)
        {
            case "quarto_black_tall_square_solid":
                return foundPiece = (transformObj != null) ? Instantiate(blackTallSquareSolid, pos, Quaternion.identity, transformObj) : Instantiate(blackTallSquareSolid);
            case "quarto_black_short_square_solid":
                return foundPiece = (transformObj != null) ? Instantiate(blackShortSquareSolid, pos, Quaternion.identity, transformObj) : Instantiate(blackShortSquareSolid);
            case "quarto_black_tall_circle_solid":
                return foundPiece = (transformObj != null) ? Instantiate(blackTallCircleSolid, pos, Quaternion.identity, transformObj) : Instantiate(blackTallCircleSolid);
            case "quarto_black_short_circle_solid":
                return foundPiece = (transformObj != null) ? Instantiate(blackShortCircleSolid, pos, Quaternion.identity, transformObj) : Instantiate(blackShortCircleSolid);
            case "quarto_black_tall_square_hollow":
                return foundPiece = (transformObj != null) ? Instantiate(blackTallSquareHollow, pos, Quaternion.identity, transformObj) : Instantiate(blackTallSquareHollow);
            case "quarto_black_short_square_hollow":
                return foundPiece = (transformObj != null) ? Instantiate(blackShortSquareHollow, pos, Quaternion.identity, transformObj) : Instantiate(blackShortSquareHollow);
            case "quarto_black_tall_circle_hollow":
                return foundPiece = (transformObj != null) ? Instantiate(blackTallCircleHollow, pos, Quaternion.identity, transformObj) : Instantiate(blackTallCircleHollow);
            case "quarto_black_short_circle_hollow":
                return foundPiece = (transformObj != null) ? Instantiate(blackShortCircleHollow, pos, Quaternion.identity, transformObj) : Instantiate(blackShortCircleHollow);
            case "quarto_white_tall_square_solid":
                return foundPiece = (transformObj != null) ? Instantiate(whiteTallSquareSolid, pos, Quaternion.identity, transformObj) : Instantiate(whiteTallSquareSolid);
            case "quarto_white_short_square_solid":
                return foundPiece = (transformObj != null) ? Instantiate(whiteShortSquareSolid, pos, Quaternion.identity, transformObj) : Instantiate(whiteShortSquareSolid);
            case "quarto_white_tall_circle_solid":
                return foundPiece = (transformObj != null) ? Instantiate(whiteTallCircleSolid, pos, Quaternion.identity, transformObj) : Instantiate(whiteTallCircleSolid);
            case "quarto_white_short_circle_solid":
                return foundPiece = (transformObj != null) ? Instantiate(whiteShortCircleSolid, pos, Quaternion.identity, transformObj) : Instantiate(whiteShortCircleSolid);
            case "quarto_white_tall_square_hollow":
                return foundPiece = (transformObj != null) ? Instantiate(whiteTallSquareHollow, pos, Quaternion.identity, transformObj) : Instantiate(whiteTallSquareHollow);
            case "quarto_white_short_square_hollow":
                return foundPiece = (transformObj != null) ? Instantiate(whiteShortSquareHollow, pos, Quaternion.identity, transformObj) : Instantiate(whiteShortSquareHollow);
            case "quarto_white_tall_circle_hollow":
                return foundPiece = (transformObj != null) ? Instantiate(whiteTallCircleHollow, pos, Quaternion.identity, transformObj) : Instantiate(whiteTallCircleHollow);
            case "quarto_white_short_circle_hollow":
                return foundPiece = (transformObj != null) ? Instantiate(whiteShortCircleHollow, pos, Quaternion.identity, transformObj) : Instantiate(whiteShortCircleHollow);
        }
        Debug.Log("Tried to Find: " + name);
        return Instantiate(whitePiecePrefab);
    }

    private void MovePiece(Piece p, int x, int y, Vector3 offset, Vector3 boardOffset)
    {
        // p.transform.position = (Vector3.right * x * 2) + ((Vector3.forward * y * 2) / 1.5F) + boardOffset + offset;
        // p.transform.position = new Vector3(x * 2, 0, y * 2) + offset + boardOffset;
        if (boardOffset == sideBoardOffset)
        {
            // Place in a 2-row, 8-column grid, with 1 unit spacing
            p.transform.position = (Vector3.right * x * 2) + ((Vector3.forward * y * 2) / 1.5F) + boardOffset + offset;
        }
        else
        {
            // Main board: 4x4, use your normal spacing (likely 2 units)
            p.transform.position = new Vector3(x * 2.0f, 0, y * 2.0f) + offset + boardOffset;
        }
    }

    // --- Victory Checking ---
    private void CheckVictory(int x, int y)
    {
        Debug.Log($"[CheckVictory] Called for position ({x},{y})");
        bool win = checkRowColumnDiagBox(x, y);
        Debug.Log($"[CheckVictory] checkRowColumnDiagBox returned: {win}");
        if (win)
            {
                Debug.Log($"[CheckVictory] Victory detected for {(isWhiteTurn ? "White" : "Black")}");
                Victory(isNetworkWhiteTurn.Value);
            }
    }

    private bool checkRowColumnDiagBox(int x, int y)
    {
        Debug.Log($"[checkRowColumnDiagBox] Checking for victory at ({x},{y})");
        var allMatch = false;
        if (x < 0 || y < 0 || x > 4 || y > 4)
            return false;

        //ROW CHECK
        if (x == 0 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y], pieces[x + 1, y], pieces[x + 2, y], pieces[x + 3, y]);
        else if (x == 3 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y], pieces[x - 1, y], pieces[x - 2, y], pieces[x - 3, y]);
        else if (x == 2 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x - 2, y], pieces[x - 1, y], pieces[x, y], pieces[x + 1, y]);
        else if (!allMatch)
            allMatch = haveTheSameAttributes(pieces[x - 1, y], pieces[x, y], pieces[x + 1, y], pieces[x + 2, y]);

        //COLUMN CHECK
        if (y == 0 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y], pieces[x, y + 1], pieces[x, y + 2], pieces[x, y + 3]);
        else if (y == 3 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y], pieces[x, y - 1], pieces[x, y - 2], pieces[x, y - 3]);
        else if (y == 2 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y - 2], pieces[x, y - 1], pieces[x, y], pieces[x, y + 1]);
        else if (!allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y - 1], pieces[x, y], pieces[x, y + 1], pieces[x, y + 2]);

        //DIAGONALS
        if (((x == 0 && y == 0) || (x == 1 && y == 1) || (x == 2 && y == 2) || (x == 3 && y == 3)) && !allMatch)
            allMatch = haveTheSameAttributes(pieces[0, 0], pieces[1, 1], pieces[2, 2], pieces[3, 3]);
        else if (((x == 0 && y == 3) || (x == 1 && y == 2) || (x == 2 && y == 1) || (x == 0 && y == 3)) && !allMatch)
            allMatch = haveTheSameAttributes(pieces[0, 3], pieces[1, 2], pieces[2, 1], pieces[1, 3]);

        //CHECK SQUARE
        if (x < 2 && y <= 2 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y], pieces[x, y + 1], pieces[x + 1, y], pieces[x + 1, y + 1]);
        if (x > 0 && y <= 2 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y], pieces[x, y + 1], pieces[x - 1, y], pieces[x - 1, y + 1]);
        if (x <= 2 && y > 0 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y], pieces[x, y - 1], pieces[x + 1, y], pieces[x + 1, y - 1]);
        if (x > 0 && y > 0 && !allMatch)
            allMatch = haveTheSameAttributes(pieces[x, y], pieces[x, y - 1], pieces[x - 1, y], pieces[x - 1, y - 1]);
        return allMatch;
    }

    public bool haveTheSameAttributes(Piece p1, Piece p2, Piece p3, Piece p4)
    {
        if (p1 == null || p2 == null || p3 == null || p4 == null)
            return false;

        if ((p1.isSolid && p2.isSolid && p3.isSolid && p4.isSolid) ||
            (p1.isWhite && p2.isWhite && p3.isWhite && p4.isWhite) ||
            (p1.isSquare && p2.isSquare && p3.isSquare && p4.isSquare) ||
            p1.isTall && p2.isTall && p3.isTall && p4.isTall)
            return true;
        return false;
    }

    private void Victory(bool isWhite)
    {
        // Implement victory logic here
    }

    public void ChatMessage(string message)
    {
        // Implement chat message logic here
        GameObject go = Instantiate(messagePrefab) as GameObject;
        go.transform.SetParent(chatMessageContainer);

        go.GetComponentInChildren<TextMeshProUGUI>().text = message;
        Debug.Log("Chat Message: " + message);
    }

    public void SendChatMessage()
    {
        string i = GameObject.Find("MessageInput").GetComponent<TMP_InputField>().text;
        if (i == "")
        {
            return;
        }
        client.Send("CMSG|" + i);
        // InputField i = GameObject.Find("MessageInput").GetComponent<InputField>();
    }
}
