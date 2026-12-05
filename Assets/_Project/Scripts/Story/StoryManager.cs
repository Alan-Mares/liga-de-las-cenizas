using System.Collections.Generic;
using UnityEngine;

public class StoryManager : MonoBehaviour
{
    public static StoryManager Instance;

    [SerializeField] private List<StoryNode> allNodes; // Arrastrar en Inspector o cargar de Resources
    private Dictionary<string, StoryNode> nodesById = new Dictionary<string, StoryNode>();

    public StoryNode currentNode;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildDictionary();
        }
        else Destroy(gameObject);
    }

    void BuildDictionary()
    {
        foreach (var node in allNodes)
            if (!nodesById.ContainsKey(node.nodeId))
                nodesById.Add(node.nodeId, node);
    }

    public void StartNode(string nodeId)
    {
        if (nodesById.TryGetValue(nodeId, out var node))
        {
            currentNode = node;
            // DialogueUI lo muestra
            FindObjectOfType<DialogueUI>()?.ShowNode(node);
        }
    }

    public void ChooseOption(StoryChoice choice)
    {
        // 1. Guardar flag
        if (!string.IsNullOrEmpty(choice.flagToSet))
            GameManager.Instance.AddFlag(choice.flagToSet);

        // 2. Desbloquear perk
        if (!string.IsNullOrEmpty(choice.perkToUnlock))
            GameManager.Instance.UnlockPerk(choice.perkToUnlock);

        // 3. Saltar al siguiente nodo
        GameManager.Instance.SaveGame();
        StartNode(choice.nextNodeId);
    }
}
