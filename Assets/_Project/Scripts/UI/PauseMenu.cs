using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pausa de la batalla con Escape: congela el juego y muestra
// Continuar, ruleta de personajes o menú. WASD mueve la opción,
// Enter la elige y el mouse sigue funcionando.
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;

    private readonly List<Button> menuButtons = new List<Button>();
    private readonly List<Vector3> originalScales = new List<Vector3>();
    private int selectedIndex;
    private bool paused;

    void Start()
    {
        CollectButtons();
        CreateKeyboardHint();
        if (pausePanel != null) pausePanel.SetActive(false);
        RefreshSelection();
    }

    void CollectButtons()
    {
        menuButtons.Clear();
        originalScales.Clear();
        if (pausePanel == null) return;

        foreach (var button in pausePanel.GetComponentsInChildren<Button>(true))
        {
            if (button != null) menuButtons.Add(button);
        }

        menuButtons.Sort((a, b) =>
        {
            var aRect = a.GetComponent<RectTransform>();
            var bRect = b.GetComponent<RectTransform>();
            float ay = aRect != null ? aRect.anchoredPosition.y : a.transform.position.y;
            float by = bRect != null ? bRect.anchoredPosition.y : b.transform.position.y;
            return by.CompareTo(ay);
        });

        foreach (var button in menuButtons)
        {
            originalScales.Add(button.transform.localScale);

            // WASD + Enter lo maneja este script; el EventSystem no
            // debe activar también el botón y duplicar la acción.
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (paused) OnResume();
            else Pause();
        }
        else if (paused)
        {
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A))
                MoveSelection(-1);
            else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D))
                MoveSelection(1);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                ActivateSelected();
        }

        // El hitstop pone timeScale en 1 al terminar; si estamos
        // en pausa, se vuelve a congelar.
        if (paused && Time.timeScale != 0f) Time.timeScale = 0f;
    }

    void MoveSelection(int direction)
    {
        if (menuButtons.Count == 0) return;

        int next = selectedIndex;
        for (int i = 0; i < menuButtons.Count; i++)
        {
            next = (next + direction + menuButtons.Count) % menuButtons.Count;
            if (menuButtons[next] != null && menuButtons[next].interactable)
                break;
        }

        selectedIndex = next;
        RefreshSelection();
    }

    void ActivateSelected()
    {
        if (selectedIndex < 0 || selectedIndex >= menuButtons.Count) return;
        var button = menuButtons[selectedIndex];
        if (button != null && button.interactable)
            button.onClick.Invoke();
    }

    void RefreshSelection()
    {
        for (int i = 0; i < menuButtons.Count; i++)
        {
            var button = menuButtons[i];
            if (button == null) continue;

            bool selected = i == selectedIndex;
            button.transform.localScale = originalScales[i] * (selected ? 1.06f : 1f);

            var colors = button.colors;
            colors.normalColor = selected ? new Color(1f, 0.82f, 0.25f, 1f) : Color.white;
            colors.highlightedColor = selected ? new Color(1f, 0.9f, 0.45f, 1f) : new Color(1f, 0.95f, 0.8f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(1f, 0.7f, 0.15f, 1f);
            button.colors = colors;

            var graphic = button.targetGraphic;
            if (graphic != null)
            {
                var outline = graphic.GetComponent<Outline>();
                if (outline == null) outline = graphic.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.85f, 0.2f, 1f);
                outline.effectDistance = new Vector2(4f, -4f);
                outline.enabled = selected;
            }
        }
    }

    void CreateKeyboardHint()
    {
        if (pausePanel == null || pausePanel.transform.Find("KeyboardHint") != null) return;

        var go = new GameObject("KeyboardHint", typeof(RectTransform));
        go.transform.SetParent(pausePanel.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -230f);
        rect.sizeDelta = new Vector2(1100f, 36f);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = "WASD: moverte   ·   Enter: elegir   ·   Mouse también funciona";
        text.fontSize = 24;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    void Pause()
    {
        paused = true;
        Time.timeScale = 0f;
        selectedIndex = 0;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        if (pausePanel != null) pausePanel.SetActive(true);
        RefreshSelection();
    }

    public void OnResume()
    {
        paused = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void OnBackToSelect()
    {
        Time.timeScale = 1f;
        LoadingUI.targetScene = "CharacterSelect";
        SceneManager.LoadScene("Loading");
    }

    public void OnBackToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
