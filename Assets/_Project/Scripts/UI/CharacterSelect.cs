using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Selector de equipo estilo KOF: parrilla con los 20 luchadores.
// Se puede usar con mouse o como juego de puros botones:
// WASD mueve el cursor y Enter elige. Al completar los 3 sale
// la pantalla de orden para decidir quién pelea primero, segundo
// y tercero; al final Enter confirma que estás de acuerdo.
// La primera tercia rival sale al azar de los 20 personajes
// (también pueden salir los de tu equipo) y
// de ahí sigue el ciclo arcade de GameManager: si ganas, esta
// misma pantalla se abre directo en el orden de tu equipo contra
// la siguiente tercia, sin repetir personajes hasta agotar el
// roster; si pierdes y reintentas, es contra los mismos tres.
public class CharacterSelect : MonoBehaviour
{
    [SerializeField] private Transform gridParent;
    [SerializeField] private TMP_Text slotsText;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private Button fightButton;
    [SerializeField] private Button backButton;

    private enum Phase
    {
        Selecting,
        Ordering,
        ConfirmOrder
    }

    private sealed class OrderCard
    {
        public RectTransform rect;
        public Button button;
        public Image background;
        public Image portrait;
        public TMP_Text badgeText;
        public TMP_Text nameText;
        public TMP_Text detailsText;
        public Outline outline;
    }

    private const int Columns = 5;

    private List<FighterData> allFighters = new List<FighterData>();
    private List<FighterData> selected = new List<FighterData>();
    private List<FighterData> orderCandidates = new List<FighterData>();
    private List<FighterData> orderedTeam = new List<FighterData>();
    private Dictionary<FighterData, Button> buttons = new Dictionary<FighterData, Button>();
    private Dictionary<FighterData, TMP_Text> labels = new Dictionary<FighterData, TMP_Text>();
    private Phase phase = Phase.Selecting;
    // true cuando se entra solo a reordenar el equipo que ya traías
    // (ganaste y sigue otra tercia, o perdiste y reintentas contra
    // los mismos tres): la tercia rival ya está sorteada y no se
    // vuelve a sortear al confirmar.
    private bool orderOnlyMode;
    private int cursorIndex;
    private int orderCursorIndex;
    // Opciones de abajo al confirmar el orden, de izquierda a
    // derecha: 0 Cambiar orden, 1 Estoy de acuerdo, 2 Volver a elegir.
    private int confirmButtonIndex = 1;
    private readonly List<Button> confirmButtons = new List<Button>();

    private GameObject orderPanel;
    private TMP_Text orderTitleText;
    private TMP_Text orderInstructionText;
    private readonly List<OrderCard> orderCards = new List<OrderCard>();
    private Button agreeButton;
    private Button changeOrderButton;
    private Button backToSelectionButton;

    void Start()
    {
        allFighters = Resources.LoadAll<FighterData>("Fighters")
            .Where(f => f != null).OrderBy(f => f.displayName).ToList();
        if (allFighters.Count == 0)
            Debug.LogWarning("[CharacterSelect] No hay FighterData en Resources/Fighters. Corre Setup Completo.");

        foreach (var fighter in allFighters)
            CreateFighterButton(fighter);

        ConfigureButton(fightButton);
        ConfigureButton(backButton);
        if (fightButton != null)
        {
            SetButtonLabel(fightButton, "Orden de pelea");
            fightButton.onClick.AddListener(OpenOrder);
        }
        if (backButton != null)
            backButton.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));

        if (slotsText != null) slotsText.fontSize = 26;
        if (infoText != null) infoText.fontSize = 20;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        BuildOrderPanel();
        cursorIndex = 0;
        UpdateUI(CurrentCursorFighter());

        // Ciclo arcade: tras ganar (siguiente tercia) o al reintentar
        // tras perder (los mismos tres), se entra directo a elegir
        // el orden de tu equipo, sin pasar por la ruleta.
        var gm = GameManager.Instance;
        if (gm != null && gm.pendingOrderSelection && gm.arcadeActive
            && gm.currentParty.Count == 3 && gm.enemyParty.Count == 3)
        {
            // Se consume la petición: si sales de aquí a la ruleta,
            // la próxima vez que entres será elección normal.
            gm.pendingOrderSelection = false;
            selected.Clear();
            foreach (var member in gm.currentParty)
            {
                // La misma instancia que usa la ruleta, buscada por id.
                var fighter = member != null
                    ? allFighters.Find(f => f.fighterId == member.fighterId)
                    : null;
                if (fighter != null && !selected.Contains(fighter))
                    selected.Add(fighter);
            }
            if (selected.Count == 3)
            {
                orderOnlyMode = true;
                OpenOrder();
            }
        }
    }

    void Update()
    {
        if (phase == Phase.Selecting)
            UpdateSelectingInput();
        else if (phase == Phase.Ordering)
            UpdateOrderingInput();
        else
            UpdateConfirmOrderInput();
    }

    void UpdateSelectingInput()
    {
        if (Input.GetKeyDown(KeyCode.A))
            MoveCursor(-1, 0);
        else if (Input.GetKeyDown(KeyCode.D))
            MoveCursor(1, 0);
        else if (Input.GetKeyDown(KeyCode.W))
            MoveCursor(0, -1);
        else if (Input.GetKeyDown(KeyCode.S))
            MoveCursor(0, 1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            var fighter = CurrentCursorFighter();
            if (fighter != null) OnFighterClicked(fighter);
        }
        else if (Input.GetKeyDown(KeyCode.Backspace))
        {
            if (selected.Count > 0)
            {
                selected.RemoveAt(selected.Count - 1);
                UpdateUI(CurrentCursorFighter());
            }
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            SceneManager.LoadScene("MainMenu");
        }
    }

    void UpdateOrderingInput()
    {
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.W))
            MoveOrderCursor(-1);
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.S))
            MoveOrderCursor(1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            AssignOrderCandidate(orderCursorIndex);
        else if (Input.GetKeyDown(KeyCode.Backspace))
            UndoLastOrder();
        else if (Input.GetKeyDown(KeyCode.Escape))
            ReturnToSelection();
    }

    void UpdateConfirmOrderInput()
    {
        // Ya con el orden elegido, WASD se mueve entre las tres
        // opciones de abajo y Enter activa la que esté marcada.
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.W))
            MoveConfirmButton(-1);
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.S))
            MoveConfirmButton(1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            ActivateConfirmButton();
        else if (Input.GetKeyDown(KeyCode.Backspace))
            ChangeOrder();
        else if (Input.GetKeyDown(KeyCode.Escape))
            ReturnToSelection();
    }

    void MoveConfirmButton(int direction)
    {
        if (confirmButtons.Count == 0) return;

        int next = confirmButtonIndex;
        for (int i = 0; i < confirmButtons.Count; i++)
        {
            next = (next + direction + confirmButtons.Count) % confirmButtons.Count;
            if (confirmButtons[next] != null && confirmButtons[next].interactable)
                break;
        }

        confirmButtonIndex = next;
        RefreshOrderUI();
    }

    void ActivateConfirmButton()
    {
        if (confirmButtonIndex < 0 || confirmButtonIndex >= confirmButtons.Count) return;
        var button = confirmButtons[confirmButtonIndex];
        if (button != null && button.interactable)
            button.onClick.Invoke();
    }

    FighterData CurrentCursorFighter()
    {
        if (allFighters.Count == 0) return null;
        cursorIndex = Mathf.Clamp(cursorIndex, 0, allFighters.Count - 1);
        return allFighters[cursorIndex];
    }

    void MoveCursor(int dx, int dy)
    {
        if (allFighters.Count == 0) return;

        int columns = Mathf.Min(Columns, allFighters.Count);
        int rows = Mathf.CeilToInt(allFighters.Count / (float)columns);
        int row = cursorIndex / columns;
        int col = cursorIndex % columns;

        if (dx != 0)
            col = (col + dx + columns) % columns;
        if (dy != 0)
            row = (row + dy + rows) % rows;

        cursorIndex = Mathf.Min(row * columns + col, allFighters.Count - 1);
        UpdateUI(CurrentCursorFighter());
    }

    void CreateFighterButton(FighterData fighter)
    {
        var go = new GameObject("Btn_" + fighter.fighterId, typeof(RectTransform));
        go.transform.SetParent(gridParent, false);
        var img = go.AddComponent<Image>();
        img.sprite = fighter.portrait != null ? fighter.portrait : FighterSprite(fighter);
        img.color = Color.white;
        img.preserveAspect = true;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        ConfigureButton(btn);

        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.85f, 0.2f, 1f);
        outline.effectDistance = new Vector2(5f, -5f);
        outline.enabled = false;

        var labelGO = new GameObject("Name", typeof(RectTransform));
        labelGO.transform.SetParent(go.transform, false);
        var labelRT = labelGO.GetComponent<RectTransform>();
        labelRT.anchorMin = new Vector2(0f, 0f);
        labelRT.anchorMax = new Vector2(1f, 0f);
        labelRT.anchoredPosition = new Vector2(0f, 8f);
        labelRT.sizeDelta = new Vector2(0f, 24f);
        var label = labelGO.AddComponent<TextMeshProUGUI>();
        label.text = fighter.displayName;
        label.fontSize = 18;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;

        var f = fighter; // copia local para el listener
        btn.onClick.AddListener(() => OnFighterClicked(f));
        buttons[fighter] = btn;
        labels[fighter] = label;
    }

    static Sprite FighterSprite(FighterData fighter)
    {
        if (fighter.prefab == null) return null;
        var sr = fighter.prefab.GetComponent<SpriteRenderer>();
        return sr != null ? sr.sprite : null;
    }

    void OnFighterClicked(FighterData fighter)
    {
        if (phase != Phase.Selecting || fighter == null) return;

        // El mouse también mueve el cursor de teclado al luchador
        // tocado, para que ambos controles queden sincronizados.
        int index = allFighters.IndexOf(fighter);
        if (index >= 0) cursorIndex = index;

        if (selected.Contains(fighter))
        {
            selected.Remove(fighter);
        }
        else if (selected.Count < 3)
        {
            selected.Add(fighter);
            if (selected.Count == 3)
            {
                // Al completar el equipo sale el orden de pelea.
                // Este Enter/clic no confirma nada más en el mismo frame.
                OpenOrder();
                return;
            }
        }

        UpdateUI(fighter);
    }

    void UpdateUI(FighterData focusedFighter)
    {
        string slots = "Equipo:  ";
        for (int i = 0; i < 3; i++)
            slots += (i + 1) + ". " + (i < selected.Count ? selected[i].displayName : "—") + "   ";
        if (slotsText != null) slotsText.text = slots;

        if (infoText != null)
        {
            var f = focusedFighter ?? CurrentCursorFighter();
            infoText.text = f != null
                ? $"{f.displayName} — {(string.IsNullOrEmpty(f.element) ? "Sin elemento" : f.element)} · Vida {f.maxHealth} · Fuerza {f.fuerza} · Técnica {f.tecnica} · Aguante {f.aguante}   |   WASD + Enter · Mouse también"
                : "WASD para moverte, Enter para elegir. El mouse también funciona.";
        }

        for (int i = 0; i < allFighters.Count; i++)
        {
            var fighter = allFighters[i];
            if (!buttons.TryGetValue(fighter, out var button) || button == null) continue;

            int selectedIndex = selected.IndexOf(fighter);
            bool isSelected = selectedIndex >= 0;
            bool isCursor = i == cursorIndex && phase == Phase.Selecting;

            var colors = button.colors;
            colors.normalColor = isSelected ? new Color(1f, 0.8f, 0.2f, 1f) : Color.white;
            colors.highlightedColor = isSelected
                ? new Color(1f, 0.88f, 0.4f, 1f)
                : new Color(1f, 0.95f, 0.8f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(1f, 0.7f, 0.15f, 1f);
            button.colors = colors;

            var img = button.GetComponent<Image>();
            if (img != null)
                img.color = isSelected ? new Color(1f, 0.85f, 0.4f, 1f) : Color.white;

            var outline = button.GetComponent<Outline>();
            if (outline != null) outline.enabled = isCursor;

            button.transform.localScale = Vector3.one * (isCursor ? 1.05f : 1f);

            if (labels.TryGetValue(fighter, out var label) && label != null)
                label.text = isSelected ? (selectedIndex + 1) + ". " + fighter.displayName : fighter.displayName;
        }

        if (fightButton != null) fightButton.interactable = selected.Count == 3;
    }

    // ================================================================
    // Orden de pelea: primero, segundo y tercero
    // ================================================================

    void BuildOrderPanel()
    {
        Transform parent = null;
        if (gridParent != null) parent = gridParent.parent;
        if (parent == null && slotsText != null) parent = slotsText.transform.parent;
        if (parent == null) parent = transform;

        orderPanel = new GameObject("OrderPanel", typeof(RectTransform));
        orderPanel.transform.SetParent(parent, false);
        var panelRect = orderPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = Vector2.zero;

        var panelImage = orderPanel.AddComponent<Image>();
        panelImage.color = new Color(0.02f, 0.02f, 0.05f, 0.94f);
        panelImage.raycastTarget = true;

        orderTitleText = CreateOverlayText(
            "OrderTitle", "ORDEN DE PELEA", 58,
            new Vector2(0f, 390f), new Vector2(1400f, 80f));
        orderInstructionText = CreateOverlayText(
            "OrderInstruction", "", 25,
            new Vector2(0f, 312f), new Vector2(1600f, 100f));

        for (int i = 0; i < 3; i++)
            orderCards.Add(CreateOrderCard(i));

        agreeButton = CreateOverlayButton("ButtonAgreeOrder", "Estoy de acuerdo", 0f);
        agreeButton.onClick.AddListener(() =>
        {
            confirmButtonIndex = 1;
            ConfirmOrderAndFight();
        });

        changeOrderButton = CreateOverlayButton("ButtonChangeOrder", "Cambiar orden", -430f);
        changeOrderButton.onClick.AddListener(() =>
        {
            confirmButtonIndex = 0;
            ChangeOrder();
        });

        backToSelectionButton = CreateOverlayButton("ButtonBackToSelection", "Volver a elegir", 430f);
        backToSelectionButton.onClick.AddListener(() =>
        {
            confirmButtonIndex = 2;
            ReturnToSelection();
        });

        // Orden visual de izquierda a derecha para WASD.
        confirmButtons.Clear();
        confirmButtons.Add(changeOrderButton);
        confirmButtons.Add(agreeButton);
        confirmButtons.Add(backToSelectionButton);

        orderPanel.SetActive(false);
    }

    OrderCard CreateOrderCard(int index)
    {
        var go = new GameObject("OrderCard_" + (index + 1), typeof(RectTransform));
        go.transform.SetParent(orderPanel.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2((index - 1) * 410f, 35f);
        rect.sizeDelta = new Vector2(360f, 430f);

        var background = go.AddComponent<Image>();
        background.color = new Color(0.12f, 0.12f, 0.18f, 1f);

        var button = go.AddComponent<Button>();
        button.targetGraphic = background;
        ConfigureButton(button);

        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.85f, 0.2f, 1f);
        outline.effectDistance = new Vector2(6f, -6f);
        outline.enabled = false;

        var portraitGO = new GameObject("Portrait", typeof(RectTransform));
        portraitGO.transform.SetParent(go.transform, false);
        var portraitRect = portraitGO.GetComponent<RectTransform>();
        portraitRect.anchorMin = new Vector2(0.5f, 0.5f);
        portraitRect.anchorMax = new Vector2(0.5f, 0.5f);
        portraitRect.anchoredPosition = new Vector2(0f, 72f);
        portraitRect.sizeDelta = new Vector2(300f, 300f);
        var portrait = portraitGO.AddComponent<Image>();
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;

        var badgeText = CreateCardText(
            go.transform, "Badge", "—", 42,
            new Vector2(-132f, 168f), new Vector2(84f, 64f),
            new Color(1f, 0.85f, 0.2f, 1f));
        var nameText = CreateCardText(
            go.transform, "Name", "", 36,
            new Vector2(0f, -112f), new Vector2(330f, 48f), Color.white);
        var detailsText = CreateCardText(
            go.transform, "Details", "", 22,
            new Vector2(0f, -168f), new Vector2(330f, 72f), Color.white);

        int capturedIndex = index;
        button.onClick.AddListener(() => OnOrderCardClicked(capturedIndex));

        return new OrderCard
        {
            rect = rect,
            button = button,
            background = background,
            portrait = portrait,
            badgeText = badgeText,
            nameText = nameText,
            detailsText = detailsText,
            outline = outline
        };
    }

    TMP_Text CreateOverlayText(string name, string text, int fontSize, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(orderPanel.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    TMP_Text CreateCardText(
        Transform parent, string name, string text, int fontSize,
        Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    Button CreateOverlayButton(string name, string label, float x)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(orderPanel.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -300f);
        rect.sizeDelta = new Vector2(380f, 64f);

        var image = go.AddComponent<Image>();
        image.color = new Color(0.55f, 0.12f, 0.12f, 1f);

        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        ConfigureButton(button);

        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.85f, 0.2f, 1f);
        outline.effectDistance = new Vector2(5f, -5f);
        outline.enabled = false;

        var labelText = CreateCardText(
            go.transform, "Text", label, 28,
            Vector2.zero, new Vector2(360f, 52f), Color.white);
        labelText.alignment = TextAlignmentOptions.Center;
        return button;
    }

    void OpenOrder()
    {
        if (selected.Count != 3) return;

        orderCandidates = new List<FighterData>(selected);
        orderedTeam.Clear();
        phase = Phase.Ordering;
        orderCursorIndex = 0;

        PopulateOrderCards();
        if (orderPanel != null)
        {
            orderPanel.transform.SetAsLastSibling();
            orderPanel.SetActive(true);
        }
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        UpdateUI(CurrentCursorFighter());
        RefreshOrderUI();
    }

    void PopulateOrderCards()
    {
        for (int i = 0; i < orderCards.Count; i++)
        {
            var card = orderCards[i];
            var fighter = i < orderCandidates.Count ? orderCandidates[i] : null;
            card.portrait.sprite = fighter != null
                ? (fighter.portrait != null ? fighter.portrait : FighterSprite(fighter))
                : null;
            card.nameText.text = fighter != null ? fighter.displayName : "";
            card.detailsText.text = fighter != null
                ? $"{(string.IsNullOrEmpty(fighter.element) ? "Sin elemento" : fighter.element)}\nVida {fighter.maxHealth} · F {fighter.fuerza} · T {fighter.tecnica} · A {fighter.aguante}"
                : "";
        }
    }

    void MoveOrderCursor(int direction)
    {
        if (phase != Phase.Ordering || orderCandidates.Count == 0) return;

        int next = orderCursorIndex;
        for (int i = 0; i < orderCandidates.Count; i++)
        {
            next = (next + direction + orderCandidates.Count) % orderCandidates.Count;
            if (!orderedTeam.Contains(orderCandidates[next]))
                break;
        }

        orderCursorIndex = next;
        RefreshOrderUI();
    }

    void OnOrderCardClicked(int index)
    {
        if (phase != Phase.Ordering) return;
        if (index < 0 || index >= orderCandidates.Count) return;

        orderCursorIndex = index;
        var fighter = orderCandidates[index];
        if (!orderedTeam.Contains(fighter))
        {
            AssignOrderCandidate(index);
        }
        else if (orderedTeam.Count > 0 && orderedTeam[orderedTeam.Count - 1] == fighter)
        {
            // Clic en el último asignado lo deshace, igual que Retroceso.
            UndoLastOrder();
        }
        else
        {
            RefreshOrderUI();
        }
    }

    void AssignOrderCandidate(int index)
    {
        if (phase != Phase.Ordering) return;
        if (index < 0 || index >= orderCandidates.Count) return;

        var fighter = orderCandidates[index];
        if (orderedTeam.Contains(fighter)) return;

        orderedTeam.Add(fighter);
        if (orderedTeam.Count == 3)
        {
            phase = Phase.ConfirmOrder;
            // Al llegar a confirmar, la opción marcada empieza en
            // "Estoy de acuerdo"; con WASD se puede cambiar.
            confirmButtonIndex = 1;
        }
        else
        {
            orderCursorIndex = orderCandidates.FindIndex(f => !orderedTeam.Contains(f));
            if (orderCursorIndex < 0) orderCursorIndex = 0;
        }

        RefreshOrderUI();
    }

    void UndoLastOrder()
    {
        if (orderedTeam.Count == 0) return;

        var removed = orderedTeam[orderedTeam.Count - 1];
        orderedTeam.RemoveAt(orderedTeam.Count - 1);
        phase = Phase.Ordering;
        orderCursorIndex = Mathf.Max(0, orderCandidates.IndexOf(removed));
        RefreshOrderUI();
    }

    void ChangeOrder()
    {
        if (phase == Phase.Selecting) return;
        orderedTeam.Clear();
        phase = Phase.Ordering;
        orderCursorIndex = 0;
        RefreshOrderUI();
    }

    void ReturnToSelection()
    {
        // Volver a la ruleta cierra el ciclo arcade en curso: al
        // confirmar otro equipo, las tercias empiezan desde cero.
        orderOnlyMode = false;
        phase = Phase.Selecting;
        orderedTeam.Clear();
        if (orderPanel != null) orderPanel.SetActive(false);
        UpdateUI(CurrentCursorFighter());
    }

    // Línea con la tercia rival que sigue, para saber contra quién
    // vas antes de decidir tu orden.
    string RivalsLine()
    {
        // Solo cuando la tercia ya está sorteada (siguiente tercia o
        // revancha). En la elección inicial todavía no se sortea.
        var gm = GameManager.Instance;
        if (!orderOnlyMode || gm == null || !gm.arcadeActive || gm.enemyParty.Count != 3) return "";
        return $"Ciclo {gm.arcadeCycle} · Tercia {gm.arcadeStage} — Rivales: " +
               $"{gm.enemyParty[0].displayName}, {gm.enemyParty[1].displayName} y {gm.enemyParty[2].displayName}\n";
    }

    void RefreshOrderUI()
    {
        if (orderPanel == null) return;

        if (phase == Phase.ConfirmOrder && orderedTeam.Count == 3)
        {
            orderTitleText.text = "¿ASÍ QUIERES QUE PELEEN?";
            orderInstructionText.text = RivalsLine() +
                $"1º {orderedTeam[0].displayName}  ·  2º {orderedTeam[1].displayName}  ·  3º {orderedTeam[2].displayName}\n" +
                "WASD: moverte entre las opciones de abajo   ·   Enter: elegir la marcada   ·   Mouse también funciona";
        }
        else
        {
            string position = orderedTeam.Count == 0 ? "primero"
                : orderedTeam.Count == 1 ? "segundo" : "tercero";
            orderTitleText.text = "ORDEN DE PELEA";
            orderInstructionText.text = RivalsLine() +
                $"Elige quién pelea {position}: WASD para moverte y Enter para confirmar.\n" +
                "Retroceso deshace el último · Escape vuelve a elegir · Mouse también funciona";
        }

        for (int i = 0; i < orderCards.Count; i++)
        {
            var card = orderCards[i];
            var fighter = i < orderCandidates.Count ? orderCandidates[i] : null;
            int assignedIndex = fighter != null ? orderedTeam.IndexOf(fighter) : -1;
            bool assigned = assignedIndex >= 0;
            bool isCursor = phase == Phase.Ordering && i == orderCursorIndex && !assigned;

            // Al confirmar, las tarjetas se acomodan ya en el orden
            // final 1º, 2º y 3º para que se vea clarísimo.
            float x = phase == Phase.ConfirmOrder && assigned
                ? (assignedIndex - 1) * 410f
                : (i - 1) * 410f;
            card.rect.anchoredPosition = new Vector2(x, 35f);
            card.rect.localScale = Vector3.one * (isCursor ? 1.04f : 1f);
            card.background.color = assigned
                ? new Color(0.38f, 0.27f, 0.06f, 1f)
                : isCursor
                    ? new Color(0.2f, 0.2f, 0.3f, 1f)
                    : new Color(0.12f, 0.12f, 0.18f, 1f);
            card.outline.enabled = isCursor || phase == Phase.ConfirmOrder;
            card.badgeText.text = assigned ? (assignedIndex + 1) + "º" : "—";
            card.badgeText.color = assigned
                ? new Color(1f, 0.85f, 0.2f, 1f)
                : Color.white;
            card.button.interactable = phase == Phase.Ordering;
        }

        if (agreeButton != null)
            agreeButton.interactable = phase == Phase.ConfirmOrder && orderedTeam.Count == 3;
        if (changeOrderButton != null)
            changeOrderButton.interactable = orderedTeam.Count > 0;
        if (backToSelectionButton != null)
            backToSelectionButton.interactable = true;

        RefreshConfirmButtons();
    }

    void RefreshConfirmButtons()
    {
        string[] labels = { "Cambiar orden", "Estoy de acuerdo", "Volver a elegir" };

        for (int i = 0; i < confirmButtons.Count; i++)
        {
            var button = confirmButtons[i];
            if (button == null) continue;

            bool selected = phase == Phase.ConfirmOrder && i == confirmButtonIndex;
            button.transform.localScale = Vector3.one * (selected ? 1.06f : 1f);

            var colors = button.colors;
            colors.normalColor = selected ? new Color(1f, 0.82f, 0.25f, 1f) : Color.white;
            colors.highlightedColor = selected
                ? new Color(1f, 0.9f, 0.45f, 1f)
                : new Color(1f, 0.95f, 0.8f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(1f, 0.7f, 0.15f, 1f);
            button.colors = colors;

            var outline = button.GetComponent<Outline>();
            if (outline != null) outline.enabled = selected;

            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null && i < labels.Length)
                label.text = selected ? "> " + labels[i] : labels[i];
        }
    }

    void ConfirmOrderAndFight()
    {
        if (phase != Phase.ConfirmOrder || orderedTeam.Count != 3) return;
        StartBattle(new List<FighterData>(orderedTeam));
    }

    void StartBattle(List<FighterData> team)
    {
        if (team == null || team.Count != 3) return;

        var gm = GameManager.Instance;
        if (gm != null)
        {
            if (orderOnlyMode && gm.arcadeActive && gm.enemyParty.Count == 3)
            {
                // Siguiente tercia tras ganar, o revancha contra los
                // mismos tres tras perder: la tercia rival ya está
                // sorteada, solo cambia el orden de tu equipo.
                gm.SetParty(new List<FighterData>(team));
            }
            else
            {
                // Equipo recién elegido en la ruleta: empieza un ciclo
                // arcade nuevo y se sortea la primera tercia rival
                // de los 20 personajes, incluidos los de tu equipo.
                gm.StartArcadeRun(new List<FighterData>(team), allFighters);
            }
        }
        SceneManager.LoadScene("Battle");
    }

    static void ConfigureButton(Button button)
    {
        if (button == null) return;

        // La navegación con WASD + Enter la maneja este script.
        // Así el EventSystem no activa el mismo botón otra vez.
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
    }

    static void SetButtonLabel(Button button, string label)
    {
        if (button == null) return;
        var text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = label;
    }
}
