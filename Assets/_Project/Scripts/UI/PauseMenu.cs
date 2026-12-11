using UnityEngine;
using UnityEngine.SceneManagement;

// Pausa de la batalla con Escape: congela el juego y muestra
// Continuar, ruleta de personajes o menú.
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;

    private bool paused;

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (paused) OnResume();
            else Pause();
        }
        // El hitstop pone timeScale en 1 al terminar; si estamos
        // en pausa, se vuelve a congelar.
        if (paused && Time.timeScale != 0f) Time.timeScale = 0f;
    }

    void Pause()
    {
        paused = true;
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(true);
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
