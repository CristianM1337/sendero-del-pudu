using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menú principal: botón Jugar (carga el nivel) y botón Salir.
/// Se asigna al Canvas del menú y se conecta a los botones con OnClick().
/// </summary>
public class MainMenu : MonoBehaviour
{
    public string levelSceneName = "Level1_Bosque";
    public GameObject controlsPanel;

    void Start()
    {
        Time.timeScale = 1f;
        if (controlsPanel != null) controlsPanel.SetActive(false);
    }

    public void Jugar()
    {
        AudioManager.Play(SfxType.UiClick);
        SceneManager.LoadScene(levelSceneName);
    }

    public void MostrarControles(bool mostrar)
    {
        AudioManager.Play(SfxType.UiClick);
        if (controlsPanel != null) controlsPanel.SetActive(mostrar);
    }

    public void Salir()
    {
        AudioManager.Play(SfxType.UiClick);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
