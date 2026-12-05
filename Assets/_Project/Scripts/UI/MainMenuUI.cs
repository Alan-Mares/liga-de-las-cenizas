using UnityEngine;
using UnityEngine.SceneManagement;

// Botones del menú principal. Escena MainMenu.
public class MainMenuUI : MonoBehaviour
{
    public void OnNewGame()
    {
        // Borra el guardado anterior y empieza en Intro_01
        GameManager.Instance.NewGame();
        SceneManager.LoadScene("Dialogue");
        StoryManager.Instance.StartNode("Intro_01");
    }

    public void OnContinue()
    {
        GameManager.Instance.LoadGame();
        SceneManager.LoadScene("WorldMap");
    }

    public void OnQuit()
    {
        Application.Quit();
    }
}
