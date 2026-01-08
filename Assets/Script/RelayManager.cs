using UnityEngine;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Services.Core;
using System.Threading.Tasks;

public class RelayManager : MonoBehaviour
{
    public static RelayManager Instance { get; private set; }
    [SerializeField] private UnityEngine.UI.Button hostButton;
    [SerializeField] private UnityEngine.UI.Button joinButton;

    public async Task Start()
    {
        await UnityServices.InitializeAsync();

        await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }
    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public async void CreateRelay()
    {
        Debug.Log("Creating Relay...");
        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(3);
        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        Debug.Log("Relay Join Code: " + joinCode);

        // Set up Unity Transport with Relay data
        var transport = NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
        var relayServerData = new Unity.Netcode.Transports.UTP.RelayServerData(allocation, "dtls");
        transport.SetRelayServerData(relayServerData);

        // Start the host
        NetworkManager.Singleton.StartHost();
    }

    public async void JoinRelay(string joinCode)
    {
        Debug.Log("Joining Relay with code: " + joinCode);
        JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

        // Set up Unity Transport with Relay data
        var transport = NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
        var relayServerData = new Unity.Netcode.Transports.UTP.RelayServerData(joinAllocation, "dtls");
        transport.SetRelayServerData(relayServerData);

        // Start the client
        NetworkManager.Singleton.StartClient();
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