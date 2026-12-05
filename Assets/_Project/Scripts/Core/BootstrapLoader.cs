using UnityEngine;
using UnityEngine.SceneManagement;

// Carga MainMenu al arrancar Bootstrap.
// Se añade al GameObject Managers de la escena Bootstrap.
// Sin esto, Bootstrap se queda en una pantalla vacía con solo la cámara.
public class BootstrapLoader : MonoBehaviour
{
    void Start() { SceneManager.LoadScene("MainMenu"); }
}
