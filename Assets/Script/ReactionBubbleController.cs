using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ReactionBubbleController : MonoBehaviour
{
    private RawImage characterImage;
    private TMP_Text reactionText;
    public float floatUpDistance = 100f;
    public float bubbleLifetime = 6f; // Auto-destroy after 6 seconds
    public float bubbleStartYOffset = -80f; // Start lower (adjust as needed)

    private Vector3 startPos;
    private Vector3 endPos;
    private float timer;
    private bool animating = false;
    private int categoryIndex = -1;

    void Awake()
    {
        // Delay component finding to allow hierarchy to initialize
        FindComponents();
    }
    
    private void FindComponents()
    {
        // Debug: Log the entire hierarchy
        Debug.Log($"[ReactionBubbleController] Searching for components in '{gameObject.name}'");
        Debug.Log($"[ReactionBubbleController] Hierarchy: {GetFullHierarchy(transform)}");
        
        // Always find the top-most RawImage in children (for character image)
        if (characterImage == null)
        {
            var allRawImages = GetComponentsInChildren<RawImage>(true);
            Debug.Log($"[ReactionBubbleController] Found {allRawImages.Length} RawImage components");
            
            if (allRawImages != null && allRawImages.Length > 0)
            {
                characterImage = allRawImages[0];
                Debug.Log($"[ReactionBubbleController] Using RawImage object: '{characterImage.gameObject.name}' (path: {GetTransformPath(characterImage.transform)})");
            }
            else
            {
                characterImage = null;
                Debug.LogWarning("[ReactionBubbleController] CharImage not found in ReactionBubble prefab!");
            }
        }
        
        if (reactionText == null)
        {
            // Try finding by name first
            Transform textTransform = transform.Find("Text (TMP)");
            if (textTransform != null)
            {
                reactionText = textTransform.GetComponent<TMP_Text>();
                Debug.Log($"[ReactionBubbleController] Found 'Text (TMP)' by name");
            }
            
            // If not found, find any TMP_Text component in children
            if (reactionText == null)
            {
                var allTexts = GetComponentsInChildren<TMP_Text>(true);
                Debug.Log($"[ReactionBubbleController] Found {allTexts.Length} TMP_Text components");
                
                if (allTexts.Length > 0)
                {
                    reactionText = allTexts[0];
                }
            }
            
            if (reactionText == null)
            {
                Debug.LogWarning("[ReactionBubbleController] Text (TMP) not found in ReactionBubble prefab!");
            }
            else
            {
                Debug.Log($"[ReactionBubbleController] Found TMP_Text: '{reactionText.gameObject.name}'");
            }
        }
    }
    
    // Helper to get full hierarchy for debugging
    private string GetFullHierarchy(Transform t, int depth = 0)
    {
        string result = new string(' ', depth * 2) + t.name;
        result += $" (Components: {string.Join(", ", System.Array.ConvertAll(t.GetComponents<Component>(), c => c.GetType().Name))})";
        result += "\n";
        
        foreach (Transform child in t)
        {
            result += GetFullHierarchy(child, depth + 1);
        }
        
        return result;
    }

    // Helper to get the full transform path for debug
    private string GetTransformPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null && t.parent != transform.root)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }

    public void Setup(Texture image, string text, int category)
    {
        categoryIndex = category;
        
        // Retry finding components if they're null (in case Awake ran too early)
        if (characterImage == null || reactionText == null)
        {
            Debug.Log("[ReactionBubbleController] Components null during Setup - retrying FindComponents");
            FindComponents();
        }
        
        if (characterImage != null)
        {
            Debug.Log($"[ReactionBubbleController] Setting texture on RawImage '{characterImage.gameObject.name}' (path: {GetTransformPath(characterImage.transform)})");
            characterImage.texture = image;
            characterImage.enabled = true;
            Debug.Log($"[ReactionBubbleController] Set characterImage.texture: {(image != null ? image.name : "null")}");
        }
        else
        {
            Debug.LogWarning("[ReactionBubbleController] characterImage is null!");
        }
        if (reactionText != null)
        {
            reactionText.text = text;
            reactionText.enabled = true;
            Debug.Log($"[ReactionBubbleController] Set reactionText.text: '{text}'");
        }
        else
        {
            Debug.LogWarning("[ReactionBubbleController] reactionText is null!");
        }
        
        // Category -1 = static display (arcade mode opponent), don't animate or auto-destroy
        if (category == -1)
        {
            animating = false;
            return;
        }
        
        // Start lower
        transform.localPosition += Vector3.up * bubbleStartYOffset;
        startPos = transform.localPosition;
        endPos = startPos + Vector3.up * floatUpDistance;
        timer = 0f;
        animating = true;
        // No coroutine needed; Update handles timing and fade
    }

    public int GetCategoryIndex() => categoryIndex;

    void Update()
    {
        if (animating)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / bubbleLifetime);
            transform.localPosition = Vector3.Lerp(startPos, endPos, t);
            // Fade out in last second
            float fadeTime = 1.0f;
            float alpha = 1f;
            if (timer > bubbleLifetime - fadeTime)
            {
                float fadeT = (timer - (bubbleLifetime - fadeTime)) / fadeTime;
                alpha = Mathf.Lerp(1f, 0f, fadeT);
                CanvasGroup cg = GetComponent<CanvasGroup>();
                if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
                cg.alpha = alpha;
            }
            if (timer >= bubbleLifetime)
            {
                animating = false;
                Destroy(gameObject);
            }
        }
    }
}
