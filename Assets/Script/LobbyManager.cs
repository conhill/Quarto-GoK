using UnityEngine;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

/// <summary>
/// Manages public/private lobbies for quick matchmaking.
/// Works alongside RelayManager for connection handling.
/// </summary>
public class LobbyManager : MonoBehaviour
{
    public static LobbyManager Instance { get; private set; }
    
    private Lobby currentLobby;
    private float heartbeatTimer = 0f;
    private float lobbyUpdateTimer = 0f;
    private const float HEARTBEAT_INTERVAL = 15f; // Keep lobby alive
    private const float LOBBY_UPDATE_INTERVAL = 5f; // Poll for updates (reduced from 1.1s to avoid rate limiting)

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        HandleLobbyHeartbeat();
        HandleLobbyPolling();
    }

    /// <summary>
    /// Creates a public lobby that anyone can join via Quick Join
    /// </summary>
    public async Task<string> CreatePublicLobby(string lobbyName = "Public Game")
    {
        try
        {
            Debug.Log("[LobbyManager] Creating public lobby...");
            
            // First create the Relay allocation
            string relayCode = await RelayManager.Instance.CreateRelay();
            if (string.IsNullOrEmpty(relayCode))
            {
                Debug.LogError("[LobbyManager] Failed to create relay - cannot create lobby");
                return null;
            }
            
            Debug.Log($"[LobbyManager] Relay code created: {relayCode}");
            
            // Wait a moment for relay to fully register
            await System.Threading.Tasks.Task.Delay(500);
            
            // Create lobby with relay code stored
            CreateLobbyOptions options = new CreateLobbyOptions
            {
                IsPrivate = false, // Public lobby for quick join
                Data = new Dictionary<string, DataObject>
                {
                    { "RelayCode", new DataObject(DataObject.VisibilityOptions.Public, relayCode) }
                }
            };
            
            currentLobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, 2, options);
            Debug.Log($"[LobbyManager] ✅ Public lobby created: {currentLobby.Name} (ID: {currentLobby.Id}, IsPrivate: {currentLobby.IsPrivate})");
            Debug.Log($"[LobbyManager] AvailableSlots: {currentLobby.AvailableSlots}, MaxPlayers: {currentLobby.MaxPlayers}");
            Debug.Log($"[LobbyManager] Lobby code for manual join: {currentLobby.LobbyCode}");
            
            return relayCode;
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError($"[LobbyManager] Failed to create public lobby: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Creates a private lobby that requires lobby code
    /// </summary>
    public async Task<string> CreatePrivateLobby(string lobbyName = "Private Game")
    {
        try
        {
            Debug.Log("[LobbyManager] Creating private lobby...");
            
            // First create the Relay allocation
            string relayCode = await RelayManager.Instance.CreateRelay();
            if (string.IsNullOrEmpty(relayCode))
            {
                Debug.LogError("[LobbyManager] Failed to create relay - cannot create lobby");
                return null;
            }
            
            Debug.Log($"[LobbyManager] Relay code created: {relayCode}");
            
            // Create lobby with relay code stored
            CreateLobbyOptions options = new CreateLobbyOptions
            {
                IsPrivate = true, // Private lobby requires code
                Data = new Dictionary<string, DataObject>
                {
                    { "RelayCode", new DataObject(DataObject.VisibilityOptions.Member, relayCode) }
                }
            };
            
            currentLobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, 2, options);
            Debug.Log($"[LobbyManager] Private lobby created: {currentLobby.Name} (ID: {currentLobby.Id})");
            Debug.Log($"[LobbyManager] Lobby code: {currentLobby.LobbyCode}");
            
            return currentLobby.LobbyCode; // Return lobby code for sharing
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError($"[LobbyManager] Failed to create private lobby: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Quick Join - finds and joins the first available public lobby
    /// </summary>
    public async Task<bool> QuickJoinLobby()
    {
        try
        {
            Debug.Log("[LobbyManager] Searching for available public lobbies...");
            
            QuickJoinLobbyOptions options = new QuickJoinLobbyOptions
            {
                Filter = new List<QueryFilter>
                {
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                }
            };
            
            currentLobby = await LobbyService.Instance.QuickJoinLobbyAsync(options);
            Debug.Log($"[LobbyManager] ✅ Joined lobby: {currentLobby.Name} (ID: {currentLobby.Id}, Players: {currentLobby.Players.Count}/{currentLobby.MaxPlayers})");
            
            // Get the relay code from lobby data
            if (currentLobby.Data.TryGetValue("RelayCode", out DataObject relayCodeData))
            {
                string relayCode = relayCodeData.Value;
                Debug.Log($"[LobbyManager] Retrieved relay code: {relayCode}");
                
                // Join the relay with the code
                RelayManager.Instance.JoinRelay(relayCode);
                return true;
            }
            else
            {
                Debug.LogError("[LobbyManager] Lobby doesn't have relay code!");
                await LeaveLobby();
                return false;
            }
        }
        catch (LobbyServiceException e)
        {
            Debug.Log($"[LobbyManager] Quick join failed - Reason: {e.Reason}, Message: {e.Message}");
            
            if (e.Reason == LobbyExceptionReason.NoOpenLobbies)
            {
                Debug.Log("[LobbyManager] ❌ No available lobbies found - will create new one");
            }
            else if (e.Reason == LobbyExceptionReason.RateLimited)
            {
                Debug.LogWarning("[LobbyManager] ⚠️ Rate limited - too many requests");
            }
            
            return false;
        }
    }

    /// <summary>
    /// Join a lobby using a lobby code
    /// </summary>
    public async Task<bool> JoinLobbyByCode(string lobbyCode)
    {
        try
        {
            Debug.Log($"[LobbyManager] Joining lobby with code: {lobbyCode}");
            
            currentLobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode);
            Debug.Log($"[LobbyManager] Joined lobby: {currentLobby.Name}");
            
            // Get the relay code from lobby data
            if (currentLobby.Data.TryGetValue("RelayCode", out DataObject relayCodeData))
            {
                string relayCode = relayCodeData.Value;
                Debug.Log($"[LobbyManager] Retrieved relay code: {relayCode}");
                
                // Join the relay with the code
                RelayManager.Instance.JoinRelay(relayCode);
                return true;
            }
            else
            {
                Debug.LogError("[LobbyManager] Lobby doesn't have relay code!");
                await LeaveLobby();
                return false;
            }
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError($"[LobbyManager] Failed to join lobby: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Leave the current lobby
    /// </summary>
    public async Task LeaveLobby()
    {
        if (currentLobby == null) return;
        
        try
        {
            Debug.Log($"[LobbyManager] Leaving lobby: {currentLobby.Name}");
            await LobbyService.Instance.RemovePlayerAsync(currentLobby.Id, Unity.Services.Authentication.AuthenticationService.Instance.PlayerId);
            currentLobby = null;
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError($"[LobbyManager] Failed to leave lobby: {e.Message}");
        }
    }

    /// <summary>
    /// Delete the current lobby (host only)
    /// </summary>
    public async Task DeleteLobby()
    {
        if (currentLobby == null) return;
        
        try
        {
            Debug.Log($"[LobbyManager] Deleting lobby: {currentLobby.Name}");
            await LobbyService.Instance.DeleteLobbyAsync(currentLobby.Id);
            currentLobby = null;
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError($"[LobbyManager] Failed to delete lobby: {e.Message}");
        }
    }

    /// <summary>
    /// Sends heartbeat to keep lobby alive (host only)
    /// </summary>
    private async void HandleLobbyHeartbeat()
    {
        if (currentLobby == null) return;
        if (currentLobby.HostId != Unity.Services.Authentication.AuthenticationService.Instance.PlayerId) return;
        
        heartbeatTimer += Time.deltaTime;
        if (heartbeatTimer >= HEARTBEAT_INTERVAL)
        {
            heartbeatTimer = 0f;
            try
            {
                await LobbyService.Instance.SendHeartbeatPingAsync(currentLobby.Id);
            }
            catch (LobbyServiceException e)
            {
                Debug.LogError($"[LobbyManager] Heartbeat failed: {e.Message}");
            }
        }
    }

    /// <summary>
    /// Polls lobby for updates (player join/leave)
    /// </summary>
    private async void HandleLobbyPolling()
    {
        if (currentLobby == null) return;
        
        lobbyUpdateTimer += Time.deltaTime;
        if (lobbyUpdateTimer >= LOBBY_UPDATE_INTERVAL)
        {
            lobbyUpdateTimer = 0f;
            try
            {
                currentLobby = await LobbyService.Instance.GetLobbyAsync(currentLobby.Id);
            }
            catch (LobbyServiceException e)
            {
                Debug.LogError($"[LobbyManager] Failed to update lobby: {e.Message}");
            }
        }
    }

    void OnApplicationQuit()
    {
        if (currentLobby != null)
        {
            LeaveLobby();
        }
    }
}
