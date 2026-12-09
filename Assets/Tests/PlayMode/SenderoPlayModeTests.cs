using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Pruebas automáticas (Play Mode) que verifican cada indicador de la pauta de evaluación
/// directamente en el nivel real: movimiento, colisiones, cámara, HUD, salud y Game Over,
/// reaparición, checkpoints, obstáculos, enemigos, meta y audio.
/// También guardan capturas del juego en ejecución para el informe.
/// </summary>
public class SenderoPlayModeTests
{
    const string CaptureDir = "../_capturas/juego";

    Keyboard kb;
    PlayerHealth player;
    PlayerController controller;
    Rigidbody2D rb;
    UIManager ui;
    InputSettings.BackgroundBehavior oldBackground;
    InputSettings.EditorInputBehaviorInPlayMode oldEditorBehavior;

    // ------------------------------------------------------------------
    // Preparación
    // ------------------------------------------------------------------
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        oldBackground = InputSystem.settings.backgroundBehavior;
        oldEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>("TecladoDePrueba");
        kb.MakeCurrent();

        SceneManager.LoadScene("Level1_Bosque");
        yield return null;
        yield return null;

        player = Object.FindAnyObjectByType<PlayerHealth>();
        controller = player.GetComponent<PlayerController>();
        rb = player.GetComponent<Rigidbody2D>();
        ui = Object.FindAnyObjectByType<UIManager>();
        yield return new WaitForSeconds(0.6f); // el pudú cae y se asienta en el suelo
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Release();
        yield return null;
        InputSystem.RemoveDevice(kb);
        InputSystem.settings.backgroundBehavior = oldBackground;
        InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorBehavior;
        Time.timeScale = 1f;
    }

    void Press(params Key[] keys) => InputSystem.QueueStateEvent(kb, new KeyboardState(keys));
    void Release() => InputSystem.QueueStateEvent(kb, new KeyboardState());

    void Teleport(Vector2 p)
    {
        rb.position = p;
        player.transform.position = p;
        rb.linearVelocity = Vector2.zero;
    }

    // ------------------------------------------------------------------
    // 1. Movimientos
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Movimiento_CaminaGiraYSalta()
    {
        float x0 = player.transform.position.x;
        Press(Key.D);
        yield return new WaitForSeconds(1f);
        Release();
        Assert.Greater(player.transform.position.x, x0 + 4f, "El pudú debe avanzar a la derecha al mantener D.");
        Assert.IsFalse(controller.spriteRenderer.flipX, "Mirando a la derecha el sprite no se invierte.");

        Press(Key.LeftArrow);
        yield return new WaitForSeconds(0.3f);
        Release();
        Assert.IsTrue(controller.spriteRenderer.flipX, "Al caminar a la izquierda el sprite se invierte.");
        yield return new WaitForSeconds(0.4f);

        float y0 = player.transform.position.y;
        float maxY = y0;
        Press(Key.Space);
        for (float t = 0; t < 0.9f; t += Time.deltaTime)
        {
            if (t > 0.35f) Release();
            maxY = Mathf.Max(maxY, player.transform.position.y);
            yield return null;
        }
        Release();
        Assert.Greater(maxY, y0 + 2f, "El salto debe superar 2 tiles de altura.");
        yield return new WaitForSeconds(1f);
        Assert.IsTrue(controller.IsGrounded, "Después del salto vuelve a tocar el suelo.");
        Assert.AreEqual(y0, player.transform.position.y, 0.15f);
    }

    // ------------------------------------------------------------------
    // 4. Colisiones
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Colisiones_SueloYMuroSinAtravesar()
    {
        Assert.AreEqual(4f, player.transform.position.y, 0.1f, "El pudú se apoya en el suelo (superficie y = 4).");
        Press(Key.A);
        yield return new WaitForSeconds(3f);
        Release();
        Assert.Greater(player.transform.position.x, -11.6f, "El muro del inicio detiene al pudú.");
        Assert.AreEqual(4f, player.transform.position.y, 0.1f, "No se hunde ni queda atascado.");
    }

    // ------------------------------------------------------------------
    // 7. Sistema de salud y Game Over (+ 6. Interfaz)
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Salud_DanoInvulnerabilidadYGameOver()
    {
        Assert.AreEqual(3, player.CurrentHealth);
        Assert.IsTrue(player.TakeDamage(1, player.transform.position + Vector3.right));
        Assert.AreEqual(2, player.CurrentHealth);
        Assert.AreEqual(ui.heartEmpty, ui.hearts[2].sprite, "El HUD muestra un corazón vacío.");
        Assert.IsFalse(player.TakeDamage(1, player.transform.position), "Durante la invulnerabilidad no recibe daño.");
        Assert.AreEqual(2, player.CurrentHealth);

        yield return new WaitForSeconds(1.1f);
        player.TakeDamage(1, player.transform.position + Vector3.left);
        yield return new WaitForSeconds(1.1f);
        player.TakeDamage(1, player.transform.position + Vector3.left);
        yield return null;

        Assert.AreEqual(0, player.CurrentHealth);
        Assert.IsTrue(player.IsDead);
        Assert.IsTrue(ui.gameOverPanel.activeSelf, "Con salud 0 aparece el Game Over.");
        Assert.IsFalse(controller.ControlEnabled, "Muerto no se puede mover.");
        yield return new WaitForSeconds(0.3f);
        Capture("04_game_over.png");
    }

    // ------------------------------------------------------------------
    // 10. Checkpoints + 8. Reaparición
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Checkpoint_ActivaYReapareceAlMorir()
    {
        var cp = Object.FindObjectsByType<Checkpoint>().First(c => c.checkpointName == "Fogata del Sendero");
        Teleport(cp.transform.position + new Vector3(-0.5f, 0.3f));
        yield return new WaitForSeconds(0.4f);
        Assert.IsTrue(cp.IsLit, "La fogata se enciende al pasar.");
        Assert.AreEqual(cp, CheckpointManager.Instance.CurrentCheckpoint);
        Capture("03_checkpoint_activado.png");

        Teleport(new Vector2(62f, 4.3f));
        yield return new WaitForSeconds(0.3f);
        player.Kill();
        yield return null;
        Assert.IsTrue(ui.gameOverPanel.activeSelf);

        Press(Key.Enter);
        yield return null;
        yield return null;
        Release();
        yield return new WaitForSeconds(0.2f);

        Assert.IsFalse(player.IsDead);
        Assert.IsFalse(ui.gameOverPanel.activeSelf);
        Assert.AreEqual(3, player.CurrentHealth, "Reaparece con salud completa.");
        Assert.IsTrue(controller.ControlEnabled);
        Assert.Less(Vector2.Distance(player.transform.position, cp.SpawnPosition), 0.6f, "Reaparece en la fogata activa.");
    }

    // ------------------------------------------------------------------
    // Obstáculos: zarzamoras y quebrada
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Obstaculos_ZarzamorasRestanVida()
    {
        // Caminar desde la izquierda hacia las zarzamoras (x = 28..29, y = 6): debe restar vida y empujar hacia atrás (izquierda).
        Teleport(new Vector2(27.0f, 6.1f));
        yield return new WaitForSeconds(0.15f);
        Press(Key.D);
        float hitX = 0f;
        for (float t = 0f; t < 1.2f && player.CurrentHealth == 3; t += Time.deltaTime)
        {
            hitX = player.transform.position.x;
            yield return null;
        }
        Release();
        Assert.Less(player.CurrentHealth, 3, "Las zarzamoras restan un corazón.");
        Assert.IsFalse(player.IsDead);
        yield return new WaitForSeconds(0.2f);
        Assert.Less(player.transform.position.x, hitX, "El empujón de las zarzamoras repele hacia atrás (izquierda), no sobre ellas.");
    }

    [UnityTest]
    public IEnumerator Obstaculos_QuebradaMataYReapareceEnPuntoA()
    {
        var start = CheckpointManager.Instance.CurrentSpawnPoint;
        Teleport(new Vector2(46.5f, 5f));
        yield return new WaitForSeconds(2f);
        Assert.IsTrue(player.IsDead, "Caer a la quebrada es muerte inmediata.");
        ui.OnRespawnButton();
        yield return new WaitForSeconds(0.2f);
        Assert.Less(Vector2.Distance(player.transform.position, start), 0.6f, "Sin checkpoints reaparece en el Punto A.");
    }

    // ------------------------------------------------------------------
    // Enemigos
    // ------------------------------------------------------------------
    static EnemyPatrol NearestEnemy(float x, bool guardian) =>
        Object.FindObjectsByType<EnemyPatrol>()
              .Where(e => e.canBeStomped != guardian)
              .OrderBy(e => Mathf.Abs(e.transform.position.x - x)).First();

    [UnityTest]
    public IEnumerator Enemigo_DanaAlContactoLateral()
    {
        var enemy = NearestEnemy(41.5f, false);
        enemy.speed = 0f;
        Teleport(enemy.transform.position + new Vector3(-0.4f, 0.05f));
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(2, player.CurrentHealth, "Tocar al enemigo resta un corazón.");
    }

    [UnityTest]
    public IEnumerator Enemigo_SeAturdeAlPisarlo()
    {
        var enemy = NearestEnemy(41.5f, false);
        enemy.speed = 0f;
        float h0 = enemy.transform.localScale.y;
        Teleport(enemy.transform.position + new Vector3(0f, 2.5f));
        float minY = float.MaxValue;
        float bouncePeakY = 0f;
        bool stomped = false;
        for (float t = 0f; t < 1.0f; t += Time.deltaTime)
        {
            if (!stomped && enemy.transform.localScale.y < h0)
            {
                stomped = true;
                minY = player.transform.position.y;
            }
            if (stomped) bouncePeakY = Mathf.Max(bouncePeakY, player.transform.position.y);
            yield return null;
        }
        Assert.AreEqual(3, player.CurrentHealth, "Pisar al enemigo no hace daño.");
        Assert.IsTrue(stomped, "El enemigo queda aturdido (aplastado).");
        Assert.Greater(bouncePeakY, minY + 1.0f, "Al pisar un enemigo, el pudú rebota hacia arriba sin que el corte de salto lo anule.");
    }

    [UnityTest]
    public IEnumerator Enemigo_GuardianConPuasNoSePuedePisar()
    {
        var guardian = NearestEnemy(181.5f, true);
        guardian.speed = 0f;
        Teleport(guardian.transform.position + new Vector3(0f, 2.5f));
        yield return new WaitForSeconds(0.8f);
        Assert.Less(player.CurrentHealth, 3, "El guardián con púas daña aunque se le salte encima.");
    }

    // ------------------------------------------------------------------
    // Diseño de niveles: frutos, plataforma móvil y meta (Punto B)
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Nivel_FrutoDeMaquiSumaEnHUD()
    {
        int total = Collectible.TotalInLevel;
        Assert.Greater(total, 5, "El nivel tiene frutos opcionales para explorar.");
        var firstFruit = Object.FindAnyObjectByType<Collectible>();
        Assert.IsNotNull(firstFruit);
        Teleport(firstFruit.transform.position);
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(1, Collectible.Collected);
        Assert.AreEqual($"1 / {total}", ui.fruitText.text);
    }

    [UnityTest]
    public IEnumerator Nivel_PlataformaMovilTransportaAlPudu()
    {
        var platform = Object.FindAnyObjectByType<MovingPlatform>();
        Teleport((Vector2)platform.transform.position + new Vector2(1.5f, 1.2f));
        yield return new WaitForSeconds(0.4f);
        float offset0 = player.transform.position.x - platform.transform.position.x;
        float px0 = platform.transform.position.x;
        yield return new WaitForSeconds(1.5f);
        Assert.IsFalse(player.IsDead, "El pudú se mantiene sobre la plataforma.");
        Assert.Greater(Mathf.Abs(platform.transform.position.x - px0), 0.5f, "La plataforma se mueve.");
        Assert.AreEqual(offset0, player.transform.position.x - platform.transform.position.x, 0.4f, "El pudú viaja con la plataforma.");
    }

    [UnityTest]
    public IEnumerator Nivel_LlegarAlRefugioMuestraVictoria()
    {
        // Recolecta un fruto previo para reflejar el contador y ocultar el aviso inicial al ganar.
        Teleport(new Vector2(167.5f, 8.2f));
        yield return new WaitForSeconds(0.5f);
        var goal = Object.FindAnyObjectByType<GoalTrigger>();
        Teleport(goal.transform.position + new Vector3(-0.3f, 0.5f));
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(ui.victoryPanel.activeSelf, "Al llegar al Punto B aparece la pantalla de victoria.");
        Assert.IsFalse(controller.ControlEnabled);
        Assert.AreEqual(0f, ui.toastGroup.alpha, 0.01f, "El aviso superior se oculta al mostrar el panel de victoria.");
        Capture("05_victoria.png");
    }

    // ------------------------------------------------------------------
    // 5. Cámara inteligente
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Camara_SigueAlPuduYRespetaLimites()
    {
        var cam = Camera.main;
        Teleport(new Vector2(100f, 4f));
        yield return new WaitForSeconds(2.5f);
        Assert.AreEqual(100f, cam.transform.position.x, 3.5f, "La cámara sigue al pudú.");

        Teleport(new Vector2(-10f, 4.2f));
        yield return new WaitForSeconds(3f);
        float halfWidth = cam.orthographicSize * cam.aspect;
        Assert.GreaterOrEqual(cam.transform.position.x - halfWidth, -11.2f, "La cámara no muestra fuera del bosque.");
    }

    // ------------------------------------------------------------------
    // 6. Interfaz gráfica + 9. Elementos visuales (capturas para el informe)
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Interfaz_HUDEnEsquinasYPausa()
    {
        yield return new WaitForSeconds(0.5f);
        Teleport(new Vector2(36.0f, 4.3f));
        yield return new WaitForSeconds(1.5f);
        Capture("01_hud_juego.png");

        var heartsRt = ui.hearts[0].rectTransform;
        Assert.AreEqual(new Vector2(0, 1), heartsRt.parent.GetComponent<RectTransform>().anchorMin, "Corazones anclados arriba a la izquierda.");
        Assert.AreEqual(new Vector2(1, 1), ui.fruitText.transform.parent.GetComponent<RectTransform>().anchorMin, "Frutos anclados arriba a la derecha.");

        Press(Key.Escape);
        yield return null;
        yield return null;
        Release();
        Assert.IsTrue(ui.pausePanel.activeSelf);
        Assert.AreEqual(0f, Time.timeScale);
        Capture("06_pausa.png");
        ui.TogglePause();
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator Interfaz_ZonaBifurcadaRutaAlta()
    {
        Teleport(new Vector2(90.5f, 9.4f));
        yield return new WaitForSeconds(2.5f);
        Capture("02_ruta_alta.png");
        Assert.IsFalse(player.IsDead);
        // Puente en la fila 8: la superficie de la viga está 6 px bajo el borde del tile (9 - 6/18).
        Assert.AreEqual(9f - 6f / 18f, player.transform.position.y, 0.08f, "El pudú se apoya sobre la viga del puente, sin flotar.");
    }

    // ------------------------------------------------------------------
    // 11. Elementos auditivos
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Audio_MusicaYEfectosConfigurados()
    {
        var audio = AudioManager.Instance;
        Assert.IsNotNull(audio);
        Assert.IsNotNull(audio.music, "Música ambiental asignada.");
        Assert.IsTrue(audio.musicSource.loop, "La música se reproduce en bucle.");
        Assert.AreEqual(audio.music, audio.musicSource.clip);
        foreach (var clip in new[] { audio.jump, audio.hurt, audio.checkpoint, audio.collect, audio.stomp,
                                     audio.fall, audio.gameOver, audio.respawn, audio.victory, audio.uiClick })
        {
            Assert.IsNotNull(clip, "Todos los efectos de sonido están asignados.");
        }
        yield return null;
    }

    // ------------------------------------------------------------------
    // Menú principal
    // ------------------------------------------------------------------
    [UnityTest]
    public IEnumerator Menu_JugarCargaElNivel()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;
        var menu = Object.FindAnyObjectByType<MainMenu>();
        Assert.IsNotNull(menu);
        yield return new WaitForSeconds(0.3f);
        Capture("00_menu_principal.png");
        menu.Jugar();
        yield return null;
        yield return null;
        Assert.AreEqual("Level1_Bosque", SceneManager.GetActiveScene().name);
    }

    // ------------------------------------------------------------------
    // Captura de la cámara con la interfaz (solo si hay gráficos disponibles)
    // ------------------------------------------------------------------
    static void Capture(string file)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var cam = Camera.main;
        if (cam == null) return;

        const int w = 1920, h = 1080;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;

        var canvases = Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas).ToArray();
        var modes = canvases.Select(c => c.renderMode).ToArray();
        foreach (var c in canvases)
        {
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 1f;
            // Con el renderizador 2D, un Canvas en modo cámara se ordena por Sorting Layer: va al frente.
            c.sortingLayerName = "Frente";
            c.sortingOrder = 100;
        }
        Canvas.ForceUpdateCanvases();
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        Directory.CreateDirectory(CaptureDir);
        File.WriteAllBytes(Path.Combine(CaptureDir, file), tex.EncodeToPNG());

        RenderTexture.active = null;
        cam.targetTexture = null;
        for (int i = 0; i < canvases.Length; i++) canvases[i].renderMode = modes[i];
        Object.Destroy(tex);
        rt.Release();
        Object.Destroy(rt);
    }
}
