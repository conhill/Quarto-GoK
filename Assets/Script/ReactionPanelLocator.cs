using UnityEngine;

public class ReactionPanelLocator : MonoBehaviour
{
    public static ReactionPanelController Instance { get; private set; }
    public ReactionPanelController panel;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = panel;
        }
    }
}
