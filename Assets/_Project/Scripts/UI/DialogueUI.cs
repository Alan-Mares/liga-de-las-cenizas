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

            Button btn;
            if (choiceButtonPrefab != null)
            {
                btn = Instantiate(choiceButtonPrefab, choicesParent);
            }
            else
            {
                // El prefab del botón no quedó asignado en la escena
                // Dialogue (mismo problema de serialización del setup):
                // se crea el botón por código para que las opciones
                // aparezcan igual.
                btn = CreateChoiceButton(choicesParent);
            }
            btn.GetComponentInChildren<TMP_Text>().text = choice.buttonText;
            var captured = choice;
            btn.onClick.AddListener(() => StoryManager.Instance.ChooseOption(captured));
        }

        // Si no hay opciones, es fin de nodo: botón para ir a la batalla.
        // Jefe_Final es el único nodo sin opciones; antes solo se
        // escribía "Fin de nodo" en consola y no había combate.
        if (node.choices.Count == 0)
        {
            Debug.Log("Fin de nodo " + node.nodeId);
            Button battleBtn;
            if (choiceButtonPrefab != null)
            {
                battleBtn = Instantiate(choiceButtonPrefab, choicesParent);
            }
            else
            {
                battleBtn = CreateChoiceButton(choicesParent);
            }
            battleBtn.GetComponentInChildren<TMP_Text>().text = "Ir a la batalla";
            battleBtn.onClick.AddListener(() =>
                UnityEngine.SceneManagement.SceneManager.LoadScene("CharacterSelect"));
        }
    }

    Button CreateChoiceButton(Transform parent)
    {
        var go = new GameObject("ChoiceButton", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(300f, 60f);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.6f, 0.15f, 0.15f, 1f);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(go.transform, false);
        var textRT = textGO.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;
        var tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 24;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.color = Color.white;
        return btn;
    }
}
