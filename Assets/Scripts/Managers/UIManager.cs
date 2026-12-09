using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Interfaz del nivel: HUD (corazones, frutos, avisos), pausa y paneles de Game Over y Victoria.
/// El HUD ocupa solo las esquinas superiores para no tapar el juego.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Referencias")]
    public PlayerHealth player;

    [Header("HUD")]
    public Image[] hearts;
    public Sprite heartFull;
    public Sprite heartEmpty;
    public TMP_Text fruitText;
    public CanvasGroup toastGroup;
    public TMP_Text toastText;
    public float toastDuration = 2f;

    [Header("Paneles")]
    public GameObject gameOverPanel;
    public GameObject victoryPanel;
    public GameObject pausePanel;
    public TMP_Text victoryStatsText;
    public Button respawnButton;
    public Button victoryFirstButton;
    public Button pauseFirstButton;

    [Header("Escenas")]
    public string menuSceneName = "MainMenu";

    Coroutine toastRoutine;
    float levelStartTime;
    bool finished;

    void Awake()
    {
        Instance = this;
        Collectible.ResetCount();
        Time.timeScale = 1f;
        SetPanel(gameOverPanel, false);
        SetPanel(victoryPanel, false);
        SetPanel(pausePanel, false);
        if (toastGroup != null) toastGroup.alpha = 0f;
    }

    void OnEnable()
    {
        if (player == null) return;
        player.OnHealthChanged += UpdateHearts;
        player.OnDied += ShowGameOver;
        player.OnRespawned += HideGameOver;
    }

    void OnDisable()
    {
        if (player == null) return;
        player.OnHealthChanged -= UpdateHearts;
        player.OnDied -= ShowGameOver;
        player.OnRespawned -= HideGameOver;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    void Start()
    {
        levelStartTime = Time.time;
        UpdateFruits(Collectible.Collected, Collectible.TotalInLevel);
        ShowToast("Lleva al pudú hasta su refugio");
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // Atajo de teclado para reaparecer desde la pantalla de Game Over.
        if (gameOverPanel != null && gameOverPanel.activeSelf &&
            (kb.enterKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame))
        {
            OnRespawnButton();
        }

        if (kb.escapeKey.wasPressedThisFrame && !finished && (player == null || !player.IsDead))
        {
            TogglePause();
        }
    }

    // ---------- HUD ----------

    public void UpdateHearts(int current, int max)
    {
        if (hearts == null) return;
        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;
            hearts[i].gameObject.SetActive(i < max);
            hearts[i].sprite = i < current ? heartFull : heartEmpty;
        }
    }

    public void UpdateFruits(int collected, int total)
    {
        if (fruitText != null) fruitText.text = total > 0 ? $"{collected} / {total}" : collected.ToString();
    }

    public void ShowToast(string message)
    {
        if (toastGroup == null || toastText == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(message));
    }

    public void HideToast()
    {
        if (toastRoutine != null)
        {
            StopCoroutine(toastRoutine);
            toastRoutine = null;
        }
        if (toastGroup != null) toastGroup.alpha = 0f;
    }

    IEnumerator ToastRoutine(string message)
    {
        toastText.text = message;
        yield return Fade(toastGroup, 0f, 1f, 0.2f);
        yield return new WaitForSecondsRealtime(toastDuration);
        yield return Fade(toastGroup, 1f, 0f, 0.4f);
    }

    static IEnumerator Fade(CanvasGroup group, float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, t / time);
            yield return null;
        }
        group.alpha = to;
    }

    // ---------- Game Over / Reaparición ----------

    void ShowGameOver()
    {
        HideToast();
        SetPanel(gameOverPanel, true);
        Select(respawnButton);
    }

    void HideGameOver()
    {
        SetPanel(gameOverPanel, false);
    }

    public void OnRespawnButton()
    {
        AudioManager.Play(SfxType.UiClick);
        if (player != null) player.Respawn();
    }

    // ---------- Victoria ----------

    public void ShowVictory()
    {
        finished = true;
        HideToast();
        float seconds = Time.time - levelStartTime;
        if (victoryStatsText != null)
        {
            victoryStatsText.text =
                $"Tiempo: {Mathf.FloorToInt(seconds / 60f):0}:{Mathf.FloorToInt(seconds % 60f):00}\n" +
                $"Frutos de maqui: {Collectible.Collected} / {Collectible.TotalInLevel}";
        }
        SetPanel(victoryPanel, true);
        Select(victoryFirstButton);
    }

    // ---------- Pausa ----------

    public void TogglePause()
    {
        bool paused = pausePanel != null && !pausePanel.activeSelf;
        SetPanel(pausePanel, paused);
        Time.timeScale = paused ? 0f : 1f;
        if (paused) Select(pauseFirstButton);
    }

    // ---------- Botones de escena ----------

    public void OnRestartButton()
    {
        AudioManager.Play(SfxType.UiClick);
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnMenuButton()
    {
        AudioManager.Play(SfxType.UiClick);
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    static void SetPanel(GameObject panel, bool active)
    {
        if (panel != null) panel.SetActive(active);
    }

    static void Select(Button button)
    {
        if (button != null && UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
