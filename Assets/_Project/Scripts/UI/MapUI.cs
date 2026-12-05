using UnityEngine;
using UnityEngine.SceneManagement;

// Mapa de nodos entre combates. Escena WorldMap.
// Cada nodo es un botón que se desbloquea según flags de la historia.
public class MapUI : MonoBehaviour
{
    [System.Serializable]
    public class MapNodeButton
    {
        public string nodeId; // Ej: "Nodo_Batalla_01" o "Intro_02"
        public string requiredFlag; // Vacío = siempre visible
        public GameObject buttonObject;
        public bool isBattle; // true = carga Battle, false = carga Dialogue
    }

    [SerializeField] private MapNodeButton[] nodes;

    void Start()
    {
        foreach (var n in nodes)
        {
            bool unlocked = string.IsNullOrEmpty(n.requiredFlag)
                || GameManager.Instance.HasFlag(n.requiredFlag);
            n.buttonObject.SetActive(unlocked);
        }
    }

    public void OnNodeClicked(string nodeId, bool isBattle)
    {
        if (isBattle)
        {
            SceneManager.LoadScene("CharacterSelect");
        }
        else
        {
            SceneManager.LoadScene("Dialogue");
            StoryManager.Instance.StartNode(nodeId);
        }
    }
}
