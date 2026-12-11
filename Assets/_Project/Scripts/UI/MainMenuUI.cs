using UnityEngine;
using UnityEngine.SceneManagement;

// Botones del menú principal y de la pantalla de resultados.
// El juego es solo peleas: Jugar pasa por la pantalla de carga
// y va directo a la ruleta de personajes.
public class MainMenuUI : MonoBehaviour
{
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
