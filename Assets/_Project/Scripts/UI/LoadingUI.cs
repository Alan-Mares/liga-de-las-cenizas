using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pantalla de carga entre el menú y la ruleta de personajes.
// Carga la escena destino en segundo plano y muestra el avance
// con una barra y el texto "CARGANDO...".
public class LoadingUI : MonoBehaviour
{
    // Escena a la que se va al terminar de cargar. La pone quien
    // abre la pantalla de carga (Jugar en el menú o en resultados).
    public static string targetScene = "CharacterSelect";

    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text loadingText;

    private float elapsed;

    void Start()
    {
        StartCoroutine(LoadTarget());
    }

    IEnumerator LoadTarget()
    {
        AsyncOperation op = SceneManager.LoadSceneAsync(targetScene);
        op.allowSceneActivation = false;
        while (true)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(op.progress / 0.9f);
            // La barra avanza con la carga real, pero con un mínimo
            // de tiempo para que la pantalla se alcance a ver.
            float shown = Mathf.Min(progress, elapsed / 1.2f);
            if (progressBar != null) progressBar.value = shown;
            if (loadingText != null)
                loadingText.text = "CARGANDO" + new string('.', 1 + (int)(elapsed * 2f) % 3);
            if (op.progress >= 0.9f && elapsed >= 1.2f)
            {
                if (progressBar != null) progressBar.value = 1f;
                op.allowSceneActivation = true;
                yield break;
            }
            yield return null;
        }
    }
}
