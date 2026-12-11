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

    public void UpdateAssist(FighterController fighter, FighterData nextAssist = null)
    {
        if (fighter == null) return;

        // El apoyo siempre es el siguiente en entrar. Si ya es el
        // último personaje, no hay apoyo aunque queden cargas.
        bool hasAssist = nextAssist != null;
        var bar = assistBarP1 != null ? assistBarP1 : ashBarP1;
        if (bar != null)
            bar.value = hasAssist ? fighter.assistMeter : 0f;

        string label = hasAssist
            ? "Apoyo " + nextAssist.displayName + " " +
              new string('●', fighter.assistCharges) +
              new string('○', 3 - fighter.assistCharges)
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
}
