using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Botones del menú principal y de la pantalla de resultados.
// El juego es solo peleas: Jugar pasa por la pantalla de carga
// y va directo a la ruleta de personajes.
//
// También se puede jugar como juego de puros botones: WASD mueve
// la opción marcada y Enter la elige. El mouse sigue funcionando.
public class MainMenuUI : MonoBehaviour
{
    private readonly List<Button> menuButtons = new List<Button>();
    private readonly List<Vector3> originalScales = new List<Vector3>();
    private int selectedIndex;

    void Start()
    {
        menuButtons.Clear();
        originalScales.Clear();

        // Los botones ya existen en la escena; solo se ordenan de
        // arriba hacia abajo para recorrerlos con WASD.
        var found = FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var button in found)
        {
            if (button == null || !button.gameObject.activeInHierarchy) continue;
            menuButtons.Add(button);
        }

        menuButtons.Sort((a, b) =>
        {
            var aRect = a.GetComponent<RectTransform>();
            var bRect = b.GetComponent<RectTransform>();
            float ay = aRect != null ? aRect.anchoredPosition.y : a.transform.position.y;
            float by = bRect != null ? bRect.anchoredPosition.y : b.transform.position.y;
            int byY = by.CompareTo(ay);
            if (byY != 0) return byY;

            float ax = aRect != null ? aRect.anchoredPosition.x : a.transform.position.x;
            float bx = bRect != null ? bRect.anchoredPosition.x : b.transform.position.x;
            return ax.CompareTo(bx);
        });

        foreach (var button in menuButtons)
        {
            originalScales.Add(button.transform.localScale);

            // La navegación la hace este script con WASD + Enter.
            // Sin esto, el EventSystem también podría activar el
            // botón con Enter y la opción se ejecutaría dos veces.
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
        }

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        CreateKeyboardHint();
        selectedIndex = 0;
        RefreshSelection();
    }

    void Update()
    {
        if (menuButtons.Count == 0) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A))
            MoveSelection(-1);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D))
            MoveSelection(1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            ActivateSelected();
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
        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null || canvas.transform.Find("KeyboardHint") != null) return;

        var go = new GameObject("KeyboardHint", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 45f);
        rect.sizeDelta = new Vector2(1100f, 36f);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = "WASD: moverte   ·   Enter: elegir   ·   Mouse también funciona";
        text.fontSize = 24;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    public void OnPlay()
    {
        LoadingUI.targetScene = "CharacterSelect";
        SceneManager.LoadScene("Loading");
    }

    public void OnBackToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void OnQuit()
    {
        Application.Quit();
    }
}
