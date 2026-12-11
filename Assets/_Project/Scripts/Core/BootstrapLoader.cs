using UnityEngine;
using UnityEngine.SceneManagement;

// Carga MainMenu al arrancar Bootstrap.
// Se añade al GameObject Managers de la escena Bootstrap.
// Sin esto, Bootstrap se queda en una pantalla vacía con solo la cámara.
public class BootstrapLoader : MonoBehaviour
{
    // El juego corre a 30 FPS estables: en la laptop del usuario
    // el CPU va al límite en el Editor, y fijar el ritmo evita
    // los tirones y la cámara lenta. La física va al mismo ritmo
    // (30 pasos por segundo en vez de 50) para gastar menos CPU.
    public static void ApplyFrameRate()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 30;
        Time.fixedDeltaTime = 1f / 30f;
    }

    void Awake() { ApplyFrameRate(); }

    void Start() { SceneManager.LoadScene("MainMenu"); }
}
