using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Net.Sockets;
using System.IO;
using System;

public class Client : MonoBehaviour
{
    // Start is called before the first frame update

    public string clientName;
    private bool socketReady;
    private TcpClient socket;
    private NetworkStream stream;
    private StreamWriter writer;
    private StreamReader reader;

    public bool isHost;
    private List<GameClient> players = new List<GameClient>();

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
    }

    public bool ConnectToServer(string host, int port)
    {
        if (socketReady)
        {
            return false;
        }

        try
        {
            socket = new TcpClient(host, port);
            stream = socket.GetStream();
            writer = new StreamWriter(stream);
            reader = new StreamReader(stream);
            socketReady = true;
        }
        catch (Exception e)
        {
            Debug.Log("Socket error: " + e.Message);
        }

        return socketReady;
    }

    private void Update()
    {
        if (socketReady)
        {
            if (stream.DataAvailable)
            {
                string data = reader.ReadLine();
                if (data != null)
                {
                    OnIncomingData(data);
                }
            }
        }
    }

    //Send messages to server
    public void Send(string data)
    {
        if (!socketReady)
        {
            return;
        }

        writer.WriteLine(data);
        writer.Flush();
    }

    //Read messages from the server
    private void OnIncomingData(string data)
    {
        string[] aData = data.Split('|');

        switch (aData[0])
        {
            case "SWHO":
                for (int i = 1; i < aData.Length - 1; i++)
                {
                    UserConnected(aData[i], false);
                }
                Send("CWHO|" + clientName + "|" + ((isHost) ? 1 : 0).ToString());
                break;
            case "SCNN":
                UserConnected(aData[1], false);
                break;
            case "SMOV":
                Debug.Log($"[CLIENT] Received SMOV: {aData[1]}, {aData[2]}, {aData[3]}, {aData[4]}");
                CheckersBoard.Instance.TryMove(
                    int.Parse(aData[1]), int.Parse(aData[2]), int.Parse(aData[3]), int.Parse(aData[4]), true
                );
                break;
            case "GIVE":
                int pieceX = int.Parse(aData[1]);
                int pieceY = int.Parse(aData[2]);
                // Legacy TCP code - try to get pieceId from sideboard
                int pieceId = -1;
                if (CheckersBoard.Instance.sideBoard[pieceX, pieceY] != null)
                {
                    pieceId = CheckersBoard.Instance.sideBoard[pieceX, pieceY].GetPieceId();
                }
                // Tell CheckersBoard to set selectedPiece for placing
                CheckersBoard.Instance.ReceiveGivenPiece(pieceX, pieceY, pieceId);
                break;
            case "SMSG":
                CheckersBoard.Instance.ChatMessage(aData[1]);
                break;
        }
    }

    public void SendGivePiece(int x, int y)
    {
        string msg = $"GIVE|{x}|{y}";
        Send(msg);
    }

    private void UserConnected(string name, bool host)
    {
        GameClient c = new GameClient();
        c.name = name;

        players.Add(c);

        if (players.Count == 2)
        {
            GameManager.Instance.StartGame();
        }

    }
    private void OnDisable()
    {
        CloseSocket();
    }

    private void OnApplicationQuit()
    {
        CloseSocket();
    }

    private void CloseSocket()
    {
        if (!socketReady)
        {
            return;
        }
        writer.Close();
        reader.Close();
        socket.Close();
        socketReady = false;
    }
}

public class GameClient
{
    public string name;
    public bool isHost;

}