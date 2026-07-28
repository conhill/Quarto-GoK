using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles NetworkManager connection callbacks and game initialization.
/// Create a SEPARATE GameObject for this (not on NetworkManager itself).
/// Add this to a GameObject called "NetworkCallbacksHandler" in your scene.
/// </summary>
public class NetworkCallbacks : NetworkBehaviour
{
    public static NetworkCallbacks Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[NetworkCallbacks] Instance created and set to DontDestroyOnLoad");
        }
        else
        {
            Debug.Log("[NetworkCallbacks] Instance already exists, destroying duplicate");
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        Debug.Log("[NetworkCallbacks] Start called");
        RegisterCallbacks();
    }

    private void OnEnable()
    {
        RegisterCallbacks();
    }

    private void RegisterCallbacks()
    {
        if (NetworkManager.Singleton != null)
        {
            // Unsubscribe first to avoid double subscription
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            NetworkManager.Singleton.OnServerStarted -= OnServerStarted;
            NetworkManager.Singleton.OnClientStarted -= OnClientStarted;
            
            // Subscribe
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            NetworkManager.Singleton.OnServerStarted += OnServerStarted;
            NetworkManager.Singleton.OnClientStarted += OnClientStarted;
            Debug.Log("[NetworkCallbacks] Subscribed to network events");
        }
        // Note: NetworkManager is null in single-player mode, this is expected
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            NetworkManager.Singleton.OnServerStarted -= OnServerStarted;
            NetworkManager.Singleton.OnClientStarted -= OnClientStarted;
            Debug.Log("[NetworkCallbacks] Unsubscribed from network events");
        }
    }

    private void OnServerStarted()
    {
        Debug.Log("[NetworkCallbacks] Server started!");
    }

    private void OnClientStarted()
    {
        Debug.Log("[NetworkCallbacks] Client started!");
    }

    private void OnClientConnected(ulong clientId)
    {
        Debug.Log($"[NetworkCallbacks] Client {clientId} connected!");
        
        // If we're the server and we have 2 clients (host + 1 client), start the game
        if (NetworkManager.Singleton.IsServer)
        {
            int connectedClients = NetworkManager.Singleton.ConnectedClientsList.Count;
            Debug.Log($"[NetworkCallbacks] Total connected clients: {connectedClients}");
            
            // List all connected client IDs
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                Debug.Log($"[NetworkCallbacks] - Client ID: {client.ClientId}");
            }
            
            if (connectedClients >= 2)
            {
                Debug.Log("[NetworkCallbacks] Both players connected! Starting game...");
                // Start the game
                StartGameForAllClients();
            }
            else
            {
                Debug.Log($"[NetworkCallbacks] Waiting for more players... ({connectedClients}/2)");
            }
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        Debug.Log($"[NetworkCallbacks] Client {clientId} disconnected!");
        
        // Handle disconnection (e.g., show a message, return to menu)
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && SceneManager.GetActiveScene().name == "Game")
        {
            int remainingClients = NetworkManager.Singleton.ConnectedClientsList.Count;
            Debug.LogWarning($"[NetworkCallbacks] A player disconnected during the game. Remaining clients: {remainingClients}");
        }
    }

    private void StartGameForAllClients()
    {
        Debug.Log("[NetworkCallbacks] StartGameForAllClients called!");
        
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("[NetworkCallbacks] NetworkManager.Singleton is null in StartGameForAllClients!");
            return;
        }
        
        // Use ClientRpc to tell ALL clients (including host) to load the scene
        if (IsServer)
        {
            Debug.Log("[NetworkCallbacks] Sending StartGameClientRpc to all clients...");
            StartGameClientRpc();
        }
    }
    
    [ClientRpc]
    private void StartGameClientRpc()
    {
        Debug.Log("[NetworkCallbacks] StartGameClientRpc received!");
        Debug.Log($"[NetworkCallbacks] IsHost: {IsHost}, IsClient: {IsClient}, IsServer: {IsServer}");
        
        // This will be called on ALL clients (including the host)
        if (GameManager.Instance != null)
        {
            Debug.Log("[NetworkCallbacks] Calling GameManager.Instance.StartGame()");
            GameManager.Instance.StartGame();
        }
        else
        {
            Debug.Log("[NetworkCallbacks] GameManager not found, loading Game scene directly");
            SceneManager.LoadScene("Game");
        }
    }
}
