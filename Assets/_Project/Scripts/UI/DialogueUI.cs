using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Muestra un StoryNode en la escena Dialogue.
// StoryManager lo busca con FindObjectOfType<DialogueUI>()?.ShowNode(node)
public class DialogueUI : MonoBehaviour
{
    [Header("Referencias UI")]
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Image speakerPortrait;
    [SerializeField] private Transform choicesParent;
    [SerializeField] private Button choiceButtonPrefab;

    [Header("Retratos por speakerId")]
    [SerializeField] private List<PortraitEntry> portraits = new List<PortraitEntry>();

    [System.Serializable]
    public class PortraitEntry
    {
        public string speakerId;
        public Sprite portrait;
    }

    private StoryNode currentNode;

    // Si se entra a la escena Dialogue sin pasar por MainMenuUI
    // (o si el StartNode inmediato de MainMenu falló), muestra el
    // nodo actual guardado en GameManager.
    void Start()
    {
        if (currentNode == null && StoryManager.Instance != null)
        {
            string nodeId = GameManager.Instance != null
                ? GameManager.Instance.currentNodeId : "Intro_01";
            if (string.IsNullOrEmpty(nodeId)) nodeId = "Intro_01";
            StoryManager.Instance.StartNode(nodeId);
        }
    }

    public void ShowNode(StoryNode node)
    {
        currentNode = node;
        if (node == null) return;

        speakerText.text = node.speakerId;
        dialogueText.text = node.dialogueText;

        // Retrato: usa el Sprite del nodo si viene, si no busca por speakerId
        if (node.speakerPortrait != null)
        {
            speakerPortrait.sprite = node.speakerPortrait;
            speakerPortrait.gameObject.SetActive(true);
        }
        else
        {
            var entry = portraits.Find(p => p.speakerId == node.speakerId);
            speakerPortrait.sprite = entry != null ? entry.portrait : null;
            speakerPortrait.gameObject.SetActive(entry != null && entry.portrait != null);
        }

        // Limpia botones anteriores
        foreach (Transform child in choicesParent)
            Destroy(child.gameObject);

        // Crea un botón por opción, filtrando por requiredFlag
        foreach (var choice in node.choices)
        {
            if (!string.IsNullOrEmpty(choice.requiredFlag)
                && !GameManager.Instance.HasFlag(choice.requiredFlag))
                continue;

            var btn = Instantiate(choiceButtonPrefab, choicesParent);
            btn.GetComponentInChildren<TMP_Text>().text = choice.buttonText;
            var captured = choice;
            btn.onClick.AddListener(() => StoryManager.Instance.ChooseOption(captured));
        }

        // Si no hay opciones, es fin de nodo: vuelve al mapa
        if (node.choices.Count == 0)
        {
            Debug.Log("Fin de nodo " + node.nodeId);
        }
    }
}
