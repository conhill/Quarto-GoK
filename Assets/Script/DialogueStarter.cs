using System.Collections;
using System.Collections.Generic; // Required for List
using UnityEngine;

public class DialogueStarter : MonoBehaviour
{
    // The dialogue lines you want to display
    public Camera mainCamera;
    public List<string> rules = new List<string>()
    {
        "The goal is get four pieces in a row (horizontal, vertical, box or diagonal) that share at least one common feature.",
        "If all 16 pieces are played and no one has won, it's a draw.",
    };

    public List<string> pieces = new List<string>()
    {
        "The goal is get four pieces in a row (horizontal, vertical, box or diagonal) that share at least one common feature.",
        "If all 16 pieces are played and no one has won, it's a draw.",
    };

    public List<string> turn = new List<string>()
    {
        "Players take turns doing two things",
        "Give a Piece: Choose one of the unplayed pieces and hand it to your opponent.",
        "Place a Piece: Your opponent then takes the piece you gave them and places it on any empty spot on the board."
    };

    void Update()
    {
        // Press the 'Space'  key to start the dialogue
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (GameManager.Instance != null && GameManager.Instance.dialogueIsReady)
            {
                Debug.Log("DialogueManager: GameManager is ready. Processing dialogue input.");
            }
            if (DialogueManager.Instance != null)
            {
                // Start the dialogue with the provided conversation
                //// DialogueManager.Instance.StartDialogue(conversation);
                /////
            }
            else
            {
                Debug.LogError("DialogueManager instance not found! Is the _DialogueManager GameObject in the scene?");
            }
        }
        if (Input.GetMouseButtonDown(0)){
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 1000f);
            foreach (var h in hits)
            {
                Debug.Log("Hit object: " + h.collider.gameObject.name + " on layer " + LayerMask.LayerToName(h.collider.gameObject.layer));
            }
                        // --- Increased Debug Draw Ray Length ---
            float debugRayLength = 1000f; // Significantly increased length
            RaycastHit hit;

            // --- Increased Raycast Distance and Added Layer Mask ---
            float raycastDistance = Mathf.Infinity; // Casts infinitely, or use a very large number like 1000f
            if (Physics.Raycast(ray, out hit, raycastDistance, LayerMask.GetMask("MenuHelp"))) // USE THE LAYER MASK!
            {
                Debug.Log("Hit: " + hit.collider.gameObject.name + " on layer " + LayerMask.LayerToName(hit.collider.gameObject.layer));

                string objName = hit.collider.gameObject.name;
                if (objName == "turn")
                {
                    DialogueManager.Instance.StartDialogue(turn);
                }
                else if (objName == "pieces")
                {
                    // ConnectButton();
                    DialogueManager.Instance.StartDialogue(pieces);
                    // cameraAnimator.SetBool("CameraZoom", true);
                }
                else if (objName == "rules")
                {
                    DialogueManager.Instance.StartDialogue(rules);

                }
            }
            else
            {
                Debug.Log("Raycast did not hit any object in the 'MenuObject' layer.");
            }
            // Check if the DialogueManager instance exists before trying to use it

        }
    }
}