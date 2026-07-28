using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class ReactionPanelController : MonoBehaviour
{
    [Header("Bubble Prefab & Stack")]
    public GameObject reactionBubblePrefab;
    public Transform bubbleParent;
    public float bubbleSpacing = 30f;
    private readonly List<GameObject> activeBubbles = new List<GameObject>();
    private readonly List<int> activeCategories = new List<int>();

    public void ShowReaction(Texture image, string text, int categoryIndex)
    {
        if (reactionBubblePrefab == null || bubbleParent == null)
        {
            Debug.LogWarning("[ReactionPanelController] Prefab or parent not assigned!");
            return;
        }
        // Prevent two of the same category in a row
        if (activeCategories.Count > 0 && activeCategories[activeCategories.Count - 1] == categoryIndex)
        {
            Debug.Log("[ReactionPanelController] Skipping bubble: same category as last bubble");
            return;
        }
        // Limit to 2 bubbles at a time
        if (activeBubbles.Count >= 2)
        {
            Destroy(activeBubbles[0]);
            activeBubbles.RemoveAt(0);
            activeCategories.RemoveAt(0);
        }
        // Instantiate bubble
        GameObject bubbleObj = Instantiate(reactionBubblePrefab, bubbleParent);
        bubbleObj.SetActive(true); // Ensure enabled
        // Set position for stacking
        int stackIndex = activeBubbles.Count;
        bubbleObj.transform.localPosition = Vector3.up * (stackIndex * bubbleSpacing);
        // Setup bubble
        var bubble = bubbleObj.GetComponent<ReactionBubbleController>();
        if (bubble != null)
        {
            Debug.Log($"[ReactionPanelController] Setting bubble image: {(image != null ? image.name : "null")} and text: '{text}' (category {categoryIndex})");
            bubble.Setup(image, text, categoryIndex);
        }
        else
        {
            Debug.LogWarning("[ReactionPanelController] ReactionBubbleController not found on prefab!");
        }
        activeBubbles.Add(bubbleObj);
        activeCategories.Add(categoryIndex);
        // Remove from list when destroyed
        StartCoroutine(RemoveBubbleWhenDestroyed(bubbleObj));
    }

    private System.Collections.IEnumerator RemoveBubbleWhenDestroyed(GameObject bubbleObj)
    {
        while (bubbleObj != null)
            yield return null;
        int idx = activeBubbles.IndexOf(bubbleObj);
        if (idx >= 0)
        {
            activeBubbles.RemoveAt(idx);
            activeCategories.RemoveAt(idx);
        }
        // Re-stack remaining bubbles
        for (int i = 0; i < activeBubbles.Count; i++)
        {
            if (activeBubbles[i] != null)
                activeBubbles[i].transform.localPosition = Vector3.up * (i * bubbleSpacing);
        }
    }
}
