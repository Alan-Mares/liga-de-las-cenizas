using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Selector de equipo estilo KOF: parrilla con los 20 luchadores,
// eliges 3 en orden (1º, 2º y 3º) y vas a la pelea. El rival, que
// lo pelea el bot, recibe 3 al azar de los que no elegiste.
// La parrilla se arma sola con los FighterData de Resources.
public class CharacterSelect : MonoBehaviour
{
    [SerializeField] private Transform gridParent;
    [SerializeField] private TMP_Text slotsText;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private Button fightButton;
    [SerializeField] private Button backButton;

    private List<FighterData> allFighters = new List<FighterData>();
    private List<FighterData> selected = new List<FighterData>();
    private Dictionary<FighterData, Button> buttons = new Dictionary<FighterData, Button>();

    void Start()
    {
        allFighters = Resources.LoadAll<FighterData>("Fighters")
            .Where(f => f != null).OrderBy(f => f.displayName).ToList();
        if (allFighters.Count == 0)
            Debug.LogWarning("[CharacterSelect] No hay FighterData en Resources/Fighters. Corre Setup Completo.");

        foreach (var fighter in allFighters)
            CreateFighterButton(fighter);

        if (fightButton != null) fightButton.onClick.AddListener(OnFight);
        if (backButton != null) backButton.onClick.AddListener(() => SceneManager.LoadScene("WorldMap"));
        UpdateUI(null);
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

        var f = fighter; // copia local para el listener
        btn.onClick.AddListener(() => OnFighterClicked(f));
        buttons[fighter] = btn;
    }

    static Sprite FighterSprite(FighterData fighter)
    {
        if (fighter.prefab == null) return null;
        var sr = fighter.prefab.GetComponent<SpriteRenderer>();
        return sr != null ? sr.sprite : null;
    }

    void OnFighterClicked(FighterData fighter)
    {
        if (selected.Contains(fighter)) selected.Remove(fighter);
        else if (selected.Count < 3) selected.Add(fighter);
        else return;
        UpdateUI(fighter);
    }

    void UpdateUI(FighterData lastClicked)
    {
        string slots = "";
        for (int i = 0; i < 3; i++)
            slots += (i + 1) + ". " + (i < selected.Count ? selected[i].displayName : "—") + "   ";
        if (slotsText != null) slotsText.text = slots;

        if (infoText != null)
        {
            var f = lastClicked ?? (selected.Count > 0 ? selected[selected.Count - 1] : null);
            infoText.text = f != null
                ? $"{f.displayName}  —  {(string.IsNullOrEmpty(f.element) ? "Sin elemento" : f.element)}  ·  Vida {f.maxHealth}  ·  Fuerza {f.fuerza}  ·  Técnica {f.tecnica}  ·  Aguante {f.aguante}"
                : "Toca un luchador para ver sus stats. Elige 3 en orden.";
        }

        foreach (var kv in buttons)
        {
            int idx = selected.IndexOf(kv.Key);
            var colors = kv.Value.colors;
            colors.normalColor = idx >= 0 ? new Color(1f, 0.8f, 0.2f) : Color.white;
            colors.selectedColor = colors.normalColor;
            kv.Value.colors = colors;
            var img = kv.Value.GetComponent<Image>();
            if (img != null) img.color = idx >= 0 ? new Color(1f, 0.85f, 0.4f) : Color.white;
        }

        if (fightButton != null) fightButton.interactable = selected.Count == 3;
    }

    void OnFight()
    {
        if (selected.Count != 3) return;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetParty(new List<FighterData>(selected));
            // El rival (bot) recibe 3 al azar de los que no elegiste.
            var pool = allFighters.Where(f => !selected.Contains(f)).ToList();
            var enemy = new List<FighterData>();
            while (pool.Count > 0 && enemy.Count < 3)
            {
                int i = Random.Range(0, pool.Count);
                enemy.Add(pool[i]);
                pool.RemoveAt(i);
            }
            GameManager.Instance.SetEnemyParty(enemy);
        }
        SceneManager.LoadScene("Battle");
    }
}
