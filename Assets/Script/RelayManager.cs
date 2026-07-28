using UnityEngine;
using Unity.Netcode;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Netcode.Transports.UTP;
using System;
using System.Threading.Tasks;

public class RelayManager : MonoBehaviour
{
    public static RelayManager Instance { get; private set; }
    [SerializeField] private UnityEngine.UI.Button hostButton;
    [SerializeField] private UnityEngine.UI.Button joinButton;
    [SerializeField] private GameObject networkCallbacksPrefab; // Assign in Inspector
    
    private bool isCreatingRelay = false; // Prevent double-clicking
    private GameObject spawnedCallbacks;

    public async void Start()
    {
        try
        {
            Debug.Log("[RelayManager] Initializing Unity Services...");
            await UnityServices.InitializeAsync();
            Debug.Log("[RelayManager] Unity Services initialized");

            Debug.Log("[RelayManager] Signing in anonymously...");
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"[RelayManager] Signed in as: {AuthenticationService.Instance.PlayerId}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[RelayManager] Failed to initialize Unity Services: {e.Message}");
            Debug.LogError("[RelayManager] Make sure you have linked your project to Unity Services in Project Settings > Services");
        }
    }
    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public async Task<string> CreateRelay()
    {
        if (isCreatingRelay)
        {
            Debug.LogWarning("[RelayManager] CreateRelay already in progress - ignoring duplicate call");
            return null;
        }
        
        isCreatingRelay = true;
        Debug.Log("[RelayManager] Creating Relay...");
        
        try
        {
            // Check if NetworkManager exists
            if (NetworkManager.Singleton == null)
            {
                Debug.LogError("[RelayManager] NetworkManager.Singleton is NULL! You need to add a NetworkManager to your scene.");
                Debug.LogError("[RelayManager] GameObject → Create Empty → Add Component → NetworkManager");
                isCreatingRelay = false;
                return null;
            }

            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(3);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            Debug.Log($"[RelayManager] Relay Join Code Generated: {joinCode}");

            // Set up Unity Transport with Relay data
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport == null)
            {
                Debug.LogError("[RelayManager] UnityTransport component not found on NetworkManager!");
                Debug.LogError("[RelayManager] Add UnityTransport component to your NetworkManager GameObject");
                isCreatingRelay = false;
                return null;
            }

            // Use "wss" for WebSocket connection (required by newer Relay service)
            var relayServerData = AllocationUtils.ToRelayServerData(allocation, "wss");
            transport.SetRelayServerData(relayServerData);

            // Start the host
            NetworkManager.Singleton.StartHost();
            Debug.Log("[RelayManager] Host started successfully");
            
            // Spawn NetworkCallbacks handler if it exists
            SpawnNetworkCallbacks();
            
            return joinCode;
        }
        catch (Exception e)
        {
            Debug.LogError($"[RelayManager] Error creating relay: {e.Message}");
            Debug.LogError($"[RelayManager] Stack trace: {e.StackTrace}");
            return null;
        }
        finally
        {
            isCreatingRelay = false;
        }
    }

    public async void JoinRelay(string joinCode)
    {
        Debug.Log($"[RelayManager] Joining Relay with code: {joinCode}");
        
        try
        {
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
            Debug.Log("[RelayManager] Successfully joined relay allocation");

            // Set up Unity Transport with Relay data
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport == null)
            {
                Debug.LogError("[RelayManager] UnityTransport component not found on NetworkManager!");
                return;
            }
            
            // Use "wss" for WebSocket connection (required by newer Relay service)
            var relayServerData = AllocationUtils.ToRelayServerData(joinAllocation, "wss");
            transport.SetRelayServerData(relayServerData);
            Debug.Log("[RelayManager] Relay server data configured for client");

            // Start the client
            bool started = NetworkManager.Singleton.StartClient();
            Debug.Log($"[RelayManager] Client start result: {started}");
            
            if (started)
            {
                Debug.Log("[RelayManager] Client started successfully - waiting for connection...");
                
                // Add a check to monitor connection status
                StartCoroutine(MonitorClientConnection());
            }
            else
            {
                Debug.LogError("[RelayManager] Failed to start client!");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[RelayManager] Error joining relay: {e.Message}");
            Debug.LogError($"[RelayManager] Stack trace: {e.StackTrace}");
        }
    }
    
    private System.Collections.IEnumerator MonitorClientConnection()
    {
        float timeout = 10f;
        float elapsed = 0f;
        
        while (elapsed < timeout)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
            {
                Debug.Log($"[RelayManager] Client connected! IsConnectedClient={NetworkManager.Singleton.IsConnectedClient}");
                yield break;
            }
            
            yield return new WaitForSeconds(0.5f);
            elapsed += 0.5f;
            Debug.Log($"[RelayManager] Still waiting for connection... ({elapsed}s)");
        }
        
        Debug.LogError("[RelayManager] Client connection timeout!");
    }
    
    private void SpawnNetworkCallbacks()
    {
        // Only the server/host spawns network objects
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            // Find the NetworkCallbacks in the scene
            GameObject callbacksObj = GameObject.Find("NetworkCallbacksHandler");
            if (callbacksObj != null && callbacksObj.TryGetComponent<NetworkObject>(out var netObj))
            {
                if (!netObj.IsSpawned)
                {
                    Debug.Log("[RelayManager] Spawning NetworkCallbacks handler...");
                    netObj.Spawn();
                    Debug.Log("[RelayManager] NetworkCallbacks spawned successfully");
                }
                else
                {
                    Debug.Log("[RelayManager] NetworkCallbacks already spawned");
                }
            }
            else
            {
                Debug.LogWarning("[RelayManager] NetworkCallbacksHandler GameObject not found in scene. Make sure it's in your menu scene!");
            }
        }
    }
    // public async Task<string> StartHostWithRelayAsync(int maxConnections = 2)
    // {
    //     await UnityServices.InitializeAsync();

    //     await AuthenticationService.Instance.SignInAnonymouslyAsync();

    //     Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);
    //     string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

    //     var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
    //     var relayServerData = new RelayServerData(allocation, "dtls");
    //     transport.SetRelayServerData(relayServerData);

    //     NetworkManager.Singleton.StartHost();
    //     Debug.Log("Relay Join Code: " + joinCode);
    //     return joinCode;
    // }

    // public async Task JoinWithRelayAsync(string joinCode)
    // {
    //     await UnityServices.InitializeAsync();

    //     JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

    //     var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
    //     var relayServerData = AllocationUtils.ToRelayServerData(allocation, "dtls");
        
    //     transport.SetRelayServerData(relayServerData);

    //     NetworkManager.Singleton.StartClient();
    // }
}