using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;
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

    [Header("Prefabs")]
    public GameObject serverPrefab;
    public GameObject clientPrefab;

    [Header("Cameras")]
    public Camera mainCamera;
    public Camera sideboardCamera;

    [Header("Game Objects")]
    public GameObject quartoBoard;

    [Header("UI Inputs")]
    public InputField nameInput;

    private Vector2 mouseOver;
    public Animator cameraAnimator;
    private int menuObjectLayerInt;

    public bool dialogueIsReady = false;

    public Image transparentPanel; // Assign the transparent panel's Image in the Inspector
    public float fadeDuration = 2.0f;

    // public RelayManager relayManager;

    // Unity Start method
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
                string objName = hit.collider.gameObject.name;

                if (objName == "joinsign")
                {
                    // ConnectButton();
                    cameraAnimator.SetBool("CameraZoom", true);
                }
                else if (objName == "hostsign")
                {
                    Debug.Log("Host sign clicked.");
                    RelayManager.Instance.CreateRelay();
                    // HostButton();
                    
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
                    BackButton();
                    cameraAnimator.SetBool("CameraZoom", false);
                }
                else if (objName == "join_button")
                {
                    ConnectToServerButton();
                }
                else if (objName == "howtoplay")
                {
                    cameraAnimator.SetBool("CameraHelp", true);
                    HowToPlayButton();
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
    /// Hosts a new server and connects as host client.
    /// </summary>
    public async void HostButton()
    {
        // RelayManager relay = GetComponent<RelayManager>();
        // string joinCode = await RelayManager.Instance.StartHostWithRelayAsync();
        try
        {
            Server s = Instantiate(serverPrefab).GetComponent<Server>();
            s.init();

            Client c = Instantiate(clientPrefab).GetComponent<Client>();
            c.clientName = nameInput.text;
            c.isHost = true;
            if (c.clientName == "")
                c.clientName = "Host";
            c.ConnectToServer("127.0.0.1", 6321);
        }
        catch (Exception e)
        {
            Debug.Log(e.Message);
        }

        mainMenu.SetActive(false);
        serverMenu.SetActive(true);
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
    /// Connects to a server using the address from the input field.
    /// </summary>
    public void ConnectToServerButton()
    {
        string hostAddress = GameObject.Find("HostInput").GetComponent<TMP_InputField>().text;
        if (hostAddress == "")
            hostAddress = "127.0.0.1";

        try
        {
            Client c = Instantiate(clientPrefab).GetComponent<Client>();
            c.clientName = nameInput.text;
            if (c.clientName == "")
                c.clientName = "Client";
            c.ConnectToServer(hostAddress, 6321);
            connectMenu.SetActive(false);
        }
        catch (Exception e)
        {
            Debug.Log(e.Message);
        }
    }

    /// <summary>
    /// Returns to the main menu and destroys any server/client objects.
    /// </summary>
    public void BackButton()
    {
        mainMenu.SetActive(true);
        serverMenu.SetActive(false);
        connectMenu.SetActive(false);

        Server s = FindObjectOfType<Server>();
        if (s != null)
            Destroy(s.gameObject);

        Client c = FindObjectOfType<Client>();
        if (c != null)
            Destroy(c.gameObject);
    }

    /// <summary>
    /// Loads the main game scene.
    /// </summary>
    public void StartGame()
    {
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
