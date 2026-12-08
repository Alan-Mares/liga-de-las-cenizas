using System.Collections.Generic;
using UnityEngine;

public class StoryManager : MonoBehaviour
{
    public static StoryManager Instance;

    [SerializeField] private List<StoryNode> allNodes = new List<StoryNode>(); // Arrastrar en Inspector o cargar de Resources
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
        nodesById.Clear();
        if (allNodes == null)
        {
            Debug.LogWarning("[StoryManager] allNodes es null, no hay nodos de historia asignados. Corre Liga de las Cenizas > Setup Completo.");
            allNodes = new List<StoryNode>();
            return;
        }
        foreach (var node in allNodes)
        {
            if (node == null) continue;
            if (!nodesById.ContainsKey(node.nodeId))
                nodesById.Add(node.nodeId, node);
        }
    }

    public void StartNode(string nodeId)
    {
        if (nodesById.TryGetValue(nodeId, out var node))
        {
            currentNode = node;
            // DialogueUI lo muestra
            var dialogueUI = FindObjectOfType<DialogueUI>();
            if (dialogueUI != null) dialogueUI.ShowNode(node);
            else Debug.LogWarning("[StoryManager] No hay DialogueUI en la escena para mostrar " + nodeId);
        }
        else
        {
            Debug.LogWarning("[StoryManager] Nodo no encontrado: " + nodeId + ". Nodos cargados: " + nodesById.Count);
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
