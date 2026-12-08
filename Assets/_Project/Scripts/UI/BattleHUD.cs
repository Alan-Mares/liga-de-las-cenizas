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
        if (superText != null)
            superText.text = new string('●', fighter.superBars) + new string('○', 3 - fighter.superBars);

        if (isP1 && ashBarP1 != null)
            ashBarP1.value = fighter.ashMeter / 100f;
    }

    public void UpdateAssist(FighterController fighter)
    {
        if (fighter == null) return;
        // La barra azul es la de ceniza reutilizada: 6 golpes = 1 carga.
        var bar = assistBarP1 != null ? assistBarP1 : ashBarP1;
        if (bar != null)
            bar.value = fighter.assistMeter;
        if (assistTextP1 != null)
            assistTextP1.text = "Asistencia " + new string('●', fighter.assistCharges) + new string('○', 3 - fighter.assistCharges);
    }

    public void SetTeamSuperAvailable(bool available)
    {
        if (teamSuperIconP1 != null)
            teamSuperIconP1.SetActive(available);
    }

    public void SetTimer(float seconds)
    {
        if (timerText != null)
            timerText.text = Mathf.CeilToInt(seconds).ToString();
    }

    public void SetRound(int round)
    {
        if (roundText != null)
            roundText.text = "ROUND " + round;
    }
}
