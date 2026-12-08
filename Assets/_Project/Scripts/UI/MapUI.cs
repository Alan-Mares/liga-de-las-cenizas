using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mapa de nodos entre combates. Escena WorldMap.
// Cada nodo es un botón que se desbloquea según flags de la historia.
// El onClick se conecta aquí mismo en Start: antes no estaba
// conectado y el mapa no avanzaba a ningún lado.
public class MapUI : MonoBehaviour
{
    [System.Serializable]
    public class MapNodeButton
    {
        public string nodeId; // Ej: "Intro_02" o "Decision_Rival"
        public string requiredFlag; // Vacío = siempre visible
        public GameObject buttonObject;
        public bool isBattle; // true = carga Battle, false = carga Dialogue
    }

    [SerializeField] private MapNodeButton[] nodes;

    void Start()
    {
        if (nodes == null || nodes.Length == 0) BuildDefaultNodes();
        foreach (var n in nodes)
        {
            if (n == null || n.buttonObject == null) continue;
            bool unlocked = string.IsNullOrEmpty(n.requiredFlag)
                || (GameManager.Instance != null && GameManager.Instance.HasFlag(n.requiredFlag));
            n.buttonObject.SetActive(unlocked);
            var node = n; // copia local para el listener
            var btn = n.buttonObject.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnNodeClicked(node.nodeId));
            }
        }
    }

    // Si el setup no guardó el array de nodos, se reconstruye
    // buscando los botones por su nombre en la escena.
    void BuildDefaultNodes()
    {
        nodes = new[]
        {
            new MapNodeButton { nodeId = "Intro_02", requiredFlag = "", buttonObject = GameObject.Find("NodeIntro02"), isBattle = false },
            new MapNodeButton { nodeId = "Decision_Rival", requiredFlag = "Llego_A_La_Arena", buttonObject = GameObject.Find("NodeDecision"), isBattle = false },
            new MapNodeButton { nodeId = "Decision_Rival", requiredFlag = "Llego_A_La_Arena", buttonObject = GameObject.Find("NodeBattle"), isBattle = true },
        };
    }

    public void OnNodeClicked(string nodeId)
    {
        var node = System.Array.Find(nodes, n => n != null && n.nodeId == nodeId);
        if (node == null)
        {
            Debug.LogWarning("[MapUI] Nodo sin registrar: " + nodeId);
            return;
        }
        OnNodeClicked(node.nodeId, node.isBattle);
    }

    public void OnNodeClicked(string nodeId, bool isBattle)
    {
        if (isBattle)
        {
            // La selección de personajes ya existe: la batalla
            // carga después de elegir equipo.
            SceneManager.LoadScene("CharacterSelect");
            return;
        }
        // El nodo se guarda ANTES de cargar Dialogue, porque
        // DialogueUI.Start lee GameManager.currentNodeId.
        if (GameManager.Instance != null) GameManager.Instance.currentNodeId = nodeId;
        SceneManager.LoadScene("Dialogue");
    }
}
