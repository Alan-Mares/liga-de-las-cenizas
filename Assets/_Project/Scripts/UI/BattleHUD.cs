using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD de combate: vida, barras de súper (0-3), medidor de Ceniza y Súper de Equipo.
// BattleManager lo usa para reflejar el estado de FighterController.
public class BattleHUD : MonoBehaviour
{
    [Header("Jugador 1")]
    [SerializeField] private Slider healthBarP1;
    [SerializeField] private TMP_Text superBarsTextP1;
    [SerializeField] private Slider ashBarP1;
    [SerializeField] private Slider assistBarP1;
    [SerializeField] private TMP_Text assistTextP1;
    [SerializeField] private GameObject teamSuperIconP1;

    [Header("Jugador 2")]
    [SerializeField] private Slider healthBarP2;
    [SerializeField] private TMP_Text superBarsTextP2;

    [Header("General")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text koText;

    // Últimos valores mostrados: el texto solo se reescribe cuando
    // cambia. Reescribirlo cada frame obliga a TextMeshPro a
    // reconstruir la malla del texto y eso hace lento el juego.
    private int lastSuperP1 = -1;
    private int lastSuperP2 = -1;
    private int lastAssistCharges = -1;
    private string lastAssistLabel;
    private int lastTimerSeconds = -1;
    private int lastRound = -1;


    private Slider superBarP1;
    private bool barsResized;

    // Barras mas grandes para que se aprecien, sin abarcar mucha
    // pantalla, y barra de definitiva bajo la vida. Se hace en
    // runtime para no depender de correr el Setup otra vez.
    void EnsureBigBars()
    {
        if (barsResized) return;
        barsResized = true;
        ResizeBar(healthBarP1, 560f, 52f);
        ResizeBar(healthBarP2, 560f, 52f);
        var assist = assistBarP1 != null ? assistBarP1 : ashBarP1;
        ResizeBar(assist, 460f, 34f);
        if (assistTextP1 != null)
            assistTextP1.fontSize = 24f;
        if (superBarsTextP1 != null) superBarsTextP1.fontSize = 30f;
        if (superBarsTextP2 != null) superBarsTextP2.fontSize = 30f;

        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null || healthBarP1 == null) return;
        var go = new GameObject("SuperBarP1", typeof(RectTransform),
            typeof(Image), typeof(Slider));
        go.transform.SetParent(canvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, -108f);
        rt.sizeDelta = new Vector2(560f, 18f);
        go.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.08f, 0.8f);
        var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGO.transform.SetParent(go.transform, false);
        var frt = fillGO.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(2f, 2f); frt.offsetMax = new Vector2(-2f, -2f);
        fillGO.GetComponent<Image>().color = new Color(1f, 0.62f, 0.1f);
        superBarP1 = go.GetComponent<Slider>();
        superBarP1.minValue = 0f; superBarP1.maxValue = 3f;
        superBarP1.fillRect = frt;
        superBarP1.targetGraphic = fillGO.GetComponent<Image>();
        superBarP1.interactable = false;
    }

    static void ResizeBar(Slider bar, float w, float h)
    {
        if (bar == null) return;
        var rt = bar.GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(w, h);
    }

    public void ShowKO(string text)
    {
        if (koText != null)
        {
            koText.text = text;
            koText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }
    }

    public void SetMaxHealth(FighterController fighter, bool isP1)
    {
        if (fighter == null || fighter.data == null) return;
        var bar = isP1 ? healthBarP1 : healthBarP2;
        if (bar == null) return;
        bar.maxValue = fighter.data.maxHealth;
        bar.value = fighter.currentHealth;
    }

    public void UpdateFighter(FighterController fighter, bool isP1)
    {
        if (fighter == null) return;
        EnsureBigBars();
        if (isP1 && superBarP1 != null)
        {
            superBarP1.value = fighter.superBars + fighter.superMeter;
            var fill = superBarP1.fillRect.GetComponent<Image>();
            if (fill != null)
                fill.color = fighter.superBars >= 3
                    ? new Color(0.95f, 0.15f, 0.1f)
                    : new Color(1f, 0.62f, 0.1f);
        }
        var bar = isP1 ? healthBarP1 : healthBarP2;
        if (bar != null)
            bar.value = fighter.currentHealth;

        var superText = isP1 ? superBarsTextP1 : superBarsTextP2;
        int lastSuper = isP1 ? lastSuperP1 : lastSuperP2;
        if (superText != null && fighter.superBars != lastSuper)
        {
            superText.text = new string('●', fighter.superBars) + new string('○', 3 - fighter.superBars);
            if (isP1) lastSuperP1 = fighter.superBars;
            else lastSuperP2 = fighter.superBars;
        }

        if (isP1 && ashBarP1 != null)
            ashBarP1.value = fighter.ashMeter / 100f;
    }

    public void UpdateAssist(FighterController fighter, FighterData nextAssist = null,
        float cooldownRemaining = 0f)
    {
        if (fighter == null) return;

        // El apoyo siempre es el siguiente en entrar. Si ya es el
        // último personaje, no hay apoyo aunque queden cargas.
        bool hasAssist = nextAssist != null;
        var bar = assistBarP1 != null ? assistBarP1 : ashBarP1;
        bool full = fighter.assistCharges >= 3;
        if (bar != null)
        {
            bar.value = !hasAssist ? 0f : full ? 1f : fighter.assistMeter;
            // Llenas las 3 cargas, el llenado azul pasa a rojo.
            if (bar.fillRect != null)
            {
                var fill = bar.fillRect.GetComponent<Image>();
                if (fill != null)
                    fill.color = full
                        ? new Color(0.9f, 0.12f, 0.1f)
                        : new Color(0.15f, 0.45f, 1f);
            }
        }

        string circles = full
            ? "<color=#E61F1A>●●●</color>"
            : new string('●', fighter.assistCharges) +
              new string('○', 3 - fighter.assistCharges);
        string label = hasAssist
            ? "Apoyo " + nextAssist.displayName + " " + circles +
              (cooldownRemaining > 0f
                  ? $" (espera {Mathf.CeilToInt(cooldownRemaining)} s)"
                  : "")
            : "Apoyo: ninguno (último)";

        if (assistTextP1 != null &&
            (fighter.assistCharges != lastAssistCharges || label != lastAssistLabel))
        {
            assistTextP1.text = label;
            lastAssistCharges = fighter.assistCharges;
            lastAssistLabel = label;
        }
    }

    public void SetTeamSuperAvailable(bool available)
    {
        if (teamSuperIconP1 != null)
            teamSuperIconP1.SetActive(available);
    }

    public void SetTimer(float seconds)
    {
        int s = Mathf.CeilToInt(seconds);
        if (timerText != null && s != lastTimerSeconds)
        {
            timerText.text = s.ToString();
            lastTimerSeconds = s;
        }
    }

    public void SetRound(int round)
    {
        if (roundText != null && round != lastRound)
        {
            roundText.text = "ROUND " + round;
            lastRound = round;
        }
    }

    // --- Cola del equipo bajo la barra de vida ---
    // Cara y nombre de los que aun no pelean, en orden. El
    // primero del jugador lleva marco dorado: es el apoyo y el
    // siguiente en entrar.
    private readonly List<GameObject> queueSlotsP1 = new List<GameObject>();
    private readonly List<GameObject> queueSlotsP2 = new List<GameObject>();
    private string lastQueueKey;

    public void SetTeamQueue(List<FighterData> restP1, List<FighterData> restP2)
    {
        string key = QueueKey(restP1) + "|" + QueueKey(restP2);
        if (key == lastQueueKey) return;
        lastQueueKey = key;
        BuildQueue(queueSlotsP1, restP1, true);
        BuildQueue(queueSlotsP2, restP2, false);
    }

    private static string QueueKey(List<FighterData> rest)
    {
        if (rest == null) return "";
        var names = new List<string>();
        foreach (var f in rest) names.Add(f != null ? f.fighterId : "?");
        return string.Join(",", names);
    }

    private void BuildQueue(List<GameObject> slots, List<FighterData> rest, bool isP1)
    {
        foreach (var go in slots) if (go != null) Destroy(go);
        slots.Clear();
        if (rest == null || rest.Count == 0) return;
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        for (int i = 0; i < rest.Count; i++)
        {
            var data = rest[i];
            bool isNext = i == 0;
            var slot = new GameObject(
                (isP1 ? "QueueP1_" : "QueueP2_") + i,
                typeof(RectTransform), typeof(Image));
            slot.transform.SetParent(canvas.transform, false);
            var rt = slot.GetComponent<RectTransform>();
            // Bajo la barra de vida: P1 a la izquierda, P2 a la derecha.
            rt.anchorMin = rt.anchorMax = isP1
                ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            rt.pivot = isP1 ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            float x = isP1 ? 24f + i * 92f : -24f - i * 92f;
            rt.anchoredPosition = new Vector2(x, -118f);
            rt.sizeDelta = new Vector2(84f, 84f);
            var frame = slot.GetComponent<Image>();
            frame.color = isNext && isP1
                ? new Color(1f, 0.78f, 0.25f, 0.95f)
                : new Color(0.08f, 0.06f, 0.08f, 0.75f);

            var faceGO = new GameObject("Face",
                typeof(RectTransform), typeof(Image));
            faceGO.transform.SetParent(slot.transform, false);
            var frt = faceGO.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(4f, 22f);
            frt.offsetMax = new Vector2(-4f, -4f);
            var face = faceGO.GetComponent<Image>();
            face.sprite = data.portrait;
            face.preserveAspect = true;
            face.color = data.portrait != null
                ? Color.white : data.elementColor;

            var nameGO = new GameObject("Name",
                typeof(RectTransform), typeof(TextMeshProUGUI));
            nameGO.transform.SetParent(slot.transform, false);
            var nrt = nameGO.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0f, 0f);
            nrt.anchorMax = new Vector2(1f, 0f);
            nrt.pivot = new Vector2(0.5f, 0f);
            nrt.anchoredPosition = Vector2.zero;
            nrt.sizeDelta = new Vector2(0f, 22f);
            var nameText = nameGO.GetComponent<TextMeshProUGUI>();
            nameText.text = (isNext && isP1 ? "APOYO " : "") + data.displayName;
            nameText.fontSize = 13f;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.overflowMode = TextOverflowModes.Overflow;
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.color = isNext && isP1
                ? new Color(0.1f, 0.05f, 0f) : Color.white;
            slots.Add(slot);
        }
    }
}
