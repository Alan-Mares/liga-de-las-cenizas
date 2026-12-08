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
        // No se llama a StartNode aquí: DialogueUI.Start() muestra
        // el nodo actual (Intro_01) al entrar a la escena. Llamarlo
        // justo después de LoadScene fallaba porque DialogueUI aún
        // no estaba listo ("No hay DialogueUI en la escena").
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
