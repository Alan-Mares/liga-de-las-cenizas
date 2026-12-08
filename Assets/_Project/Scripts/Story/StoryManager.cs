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
            // Si el setup no logró asignar allNodes en la escena
            // Bootstrap (ha pasado varias veces: 0 nodos cargados),
            // se crean los nodos en memoria para que el diálogo
            // funcione sin depender del setup.
            if (nodesById.Count == 0)
            {
                Debug.LogWarning("[StoryManager] allNodes vacío en Bootstrap, creando nodos en memoria.");
                CreateFallbackNodes();
                BuildDictionary();
                Debug.Log("[StoryManager] Nodos en memoria: " + nodesById.Count);
            }
        }
        else Destroy(gameObject);
    }

    StoryNode MakeNode(string nodeId, string speakerId, string text, params StoryChoice[] choices)
    {
        var node = ScriptableObject.CreateInstance<StoryNode>();
        node.nodeId = nodeId;
        node.speakerId = speakerId;
        node.dialogueText = text;
        node.choices = new List<StoryChoice>(choices);
        if (allNodes == null) allNodes = new List<StoryNode>();
        allNodes.Add(node);
        return node;
    }

    static StoryChoice Choice(string buttonText, string nextNodeId,
        string flagToSet = "", string perkToUnlock = "")
    {
        return new StoryChoice
        {
            buttonText = buttonText,
            nextNodeId = nextNodeId,
            flagToSet = flagToSet,
            requiredFlag = "",
            perkToUnlock = perkToUnlock,
            requiredPerk = ""
        };
    }

    void CreateFallbackNodes()
    {
        MakeNode("Intro_01", "Narrador",
            "La arena los esperaba. La ceniza también. Kael, Mira y Ren cruzan las puertas por primera vez, con el rugido del público encima y el polvo flotando en el aire.",
            Choice("Entrar en la arena", "Intro_02"));
        MakeNode("Intro_02", "Kael",
            "Tres luchadores, un equipo. Si caigo yo, entra Mira. Si cae Mira, entra Ren. Así se gana la Liga de las Cenizas.",
            Choice("Ir a la arena", "Decision_Rival", "Llego_A_La_Arena"),
            Choice("Buscar a Ren en el callejón", "Vinculo_Kael_Ren"));
        MakeNode("Decision_Rival", "Mira",
            "El rival está herido en el suelo de la arena. No puede seguir. La multitud grita, pero la decisión es nuestra.",
            Choice("Perdonar al rival", "Vinculo_Kael_Mira", "Perdono_A_Rival"),
            Choice("Rematar al rival", "Vinculo_Mira_Ren", "Remato_A_Rival"));
        MakeNode("Vinculo_Kael_Mira", "Kael",
            "De noche, sentados en el borde de la arena, Kael y Mira comparten una manta junto a la hoguera. Hablan de lo que dejaron atrás.",
            Choice("Descansar junto a la hoguera", "Jefe_Final", "", "Vinculo_Kael_Mira_Nivel1"),
            Choice("Jurarse luchar juntos hasta el final", "Jefe_Final", "", "Vinculo_Kael_Mira_Nivel3"));
        MakeNode("Vinculo_Mira_Ren", "Mira",
            "Al amanecer, Mira ataca y Ren bloquea con su guantelete. Entrenan juntos, sonriendo, porque confían el uno en el otro.",
            Choice("Entrenar juntos", "Jefe_Final", "", "Vinculo_Mira_Ren_Nivel1"));
        MakeNode("Vinculo_Kael_Ren", "Ren",
            "Apoyados contra una pared del callejón, Kael y Ren comparten una bebida. Sin arena y sin público: solo camaradería.",
            Choice("Compartir una bebida", "Jefe_Final", "", "Vinculo_Kael_Ren_Nivel1"));
        MakeNode("Jefe_Final", "Narrador",
            "La arena destruida tiembla. Una figura envuelta en llamas negras y ceniza se alza en el centro. Los tres héroes se ponen de pie, juntos, una última vez.");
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
            // DialogueUI.Start lee este id al cargar la escena.
            if (GameManager.Instance != null) GameManager.Instance.currentNodeId = nodeId;
            // DialogueUI lo muestra
            var dialogueUI = FindAnyObjectByType<DialogueUI>();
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
