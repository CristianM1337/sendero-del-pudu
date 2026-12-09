using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Construye el proyecto "Sendero del Pudú" de forma reproducible:
/// importa sprites, crea Tiles y Prefabs, arma el nivel (Punto A → Punto B),
/// la cámara inteligente, el HUD, el menú principal y la configuración de Build.
/// Menú: Tools > Sendero del Pudú.
/// </summary>
public static partial class SenderoBuilder
{
    // ------------------------------------------------------------------
    // Rutas
    // ------------------------------------------------------------------
    const string ArtRoot = "Assets/Art";
    const string KenneyRoot = "Assets/Art/Kenney";
    const string TilesOut = "Assets/Art/Tiles";
    const string PrefabsOut = "Assets/Prefabs";
    const string ScenesOut = "Assets/Scenes";
    const string LevelScene = "Assets/Scenes/Level1_Bosque.unity";
    const string MenuScene = "Assets/Scenes/MainMenu.unity";
    const string TemplateScene = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";
    const int PPU = 18;
    const int GroundLayer = 6;

    // ------------------------------------------------------------------
    // Menú
    // ------------------------------------------------------------------
    [MenuItem("Tools/Sendero del Pudú/1. Importar recursos TextMeshPro")]
    public static void ImportTmpEssentials()
    {
        if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0)
        {
            Debug.Log("[Sendero] TMP Essentials ya están importados.");
            return;
        }
        string pkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
        AssetDatabase.ImportPackage(pkg, false);
        AssetDatabase.Refresh();
        Debug.Log("[Sendero] TMP Essentials importados desde " + pkg);
    }

    [MenuItem("Tools/Sendero del Pudú/2. Construir todo")]
    public static void BuildAll()
    {
        try
        {
            EnsureFolders();
            EnsureTagsAndLayers();
            ConfigureSprites();
            CreateTiles(LoadArt());
            CreatePrefabs(LoadArt());
            // Abrir una escena descarga los assets sin referencias, por eso cada escena
            // vuelve a cargar el arte, los tiles y los prefabs después de abrirse.
            BuildLevelScene();
            BuildMenuScene();
            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Sendero] Proyecto construido correctamente.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Sendero] Error al construir: " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw;
        }
    }

    // Puntos de entrada para línea de comandos (-executeMethod).
    public static void BatchImportTmp() => ImportTmpEssentials();
    public static void BatchBuildAll() => BuildAll();

    // ------------------------------------------------------------------
    // Carpetas, tags, capas y sorting layers
    // ------------------------------------------------------------------
    static void EnsureFolders()
    {
        foreach (var f in new[] { TilesOut, PrefabsOut, ScenesOut, "Assets/Art/Physics", "Assets/Art/Palettes" })
        {
            if (!AssetDatabase.IsValidFolder(f))
            {
                string parent = Path.GetDirectoryName(f).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(f));
            }
        }
    }

    static readonly string[] SortingLayers = { "Fondo", "Escenario", "Props", "Personajes", "Frente" };

    static void EnsureTagsAndLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        var tags = tagManager.FindProperty("tags");
        foreach (var tag in new[] { "Checkpoint", "Enemy" })
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == tag) exists = true;
            if (!exists)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }
        }

        var layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(GroundLayer).stringValue = "Ground";
        layers.GetArrayElementAtIndex(7).stringValue = "Player";
        layers.GetArrayElementAtIndex(8).stringValue = "Enemy";

        var sorting = tagManager.FindProperty("m_SortingLayers");
        foreach (var name in SortingLayers)
        {
            bool exists = false;
            for (int i = 0; i < sorting.arraySize; i++)
                if (sorting.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name) exists = true;
            if (exists) continue;
            sorting.InsertArrayElementAtIndex(sorting.arraySize);
            var el = sorting.GetArrayElementAtIndex(sorting.arraySize - 1);
            el.FindPropertyRelative("name").stringValue = name;
            el.FindPropertyRelative("uniqueID").intValue = (int)(Hash(name) & 0x7FFFFFFF);
            el.FindPropertyRelative("locked").boolValue = false;
        }
        tagManager.ApplyModifiedPropertiesWithoutUndo();

        // Jugador y enemigos deben interactuar: el daño y el pisotón se detectan con Triggers
        // (si la matriz de colisiones los ignora, los Triggers tampoco se disparan).
        Physics2D.IgnoreLayerCollision(7, 8, false);
    }

    static uint Hash(string s)
    {
        uint h = 2166136261;
        foreach (char c in s) { h ^= c; h *= 16777619; }
        return h;
    }

    // ------------------------------------------------------------------
    // Importación de sprites (pixel art: Point, sin compresión, PPU 18)
    // ------------------------------------------------------------------
    static void ConfigureSprites()
    {
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;

            bool changed = false;
            void Set<T>(T current, T value, Action<T> setter)
            {
                if (!EqualityComparer<T>.Default.Equals(current, value)) { setter(value); changed = true; }
            }

            Set(ti.textureType, TextureImporterType.Sprite, v => ti.textureType = v);
            Set(ti.spriteImportMode, SpriteImportMode.Single, v => ti.spriteImportMode = v);
            Set(ti.spritePixelsPerUnit, (float)PPU, v => ti.spritePixelsPerUnit = v);
            Set(ti.filterMode, FilterMode.Point, v => ti.filterMode = v);
            Set(ti.textureCompression, TextureImporterCompression.Uncompressed, v => ti.textureCompression = v);
            Set(ti.mipmapEnabled, false, v => ti.mipmapEnabled = v);
            Set(ti.alphaIsTransparency, true, v => ti.alphaIsTransparency = v);

            bool background = path.Contains("/Backgrounds/");
            bool singleLandmark = path.EndsWith("sol_atardecer.png") || path.EndsWith("volcan_austral.png");
            Set(ti.wrapMode, (background && !singleLandmark) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, v => ti.wrapMode = v);

            // Personajes y flora orgánica: pivote en la base para apoyarse a ras del suelo.
            Vector2? pivot = null;
            if (path.Contains("/Pudu/") || path.Contains("/Sprites/Enemies/")) pivot = new Vector2(0.5f, 3f / 24f);
            else if (path.Contains("/Environment/arbol_") || path.Contains("/Environment/arbusto_")) pivot = new Vector2(0.5f, 0f);
            else if (path.Contains(Art.EnemyFolderMarker)) pivot = new Vector2(0.5f, 0f);

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            if (pivot.HasValue)
            {
                if (settings.spriteAlignment != (int)SpriteAlignment.Custom || settings.spritePivot != pivot.Value)
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = pivot.Value;
                    ti.SetTextureSettings(settings);
                    changed = true;
                }
            }
            if (background && settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(settings);
                changed = true;
            }

            if (changed) ti.SaveAndReimport();
        }
        AssetDatabase.Refresh();
    }

    // ------------------------------------------------------------------
    // Carga de arte (propio + Kenney)
    // ------------------------------------------------------------------
    class ArtSet
    {
        public Sprite[] puduIdle, puduRun;
        public Sprite puduJump, puduFall;
        public Sprite fireOff;
        public Sprite[] fireOn;
        public Sprite maqui;
        public Sprite sky, sun, volcano, mountains, forest;

        public Sprite grassL, grassM, grassR, dirtL, dirtM, dirtR, grassSingle;
        public Sprite dirtAlt1, dirtAlt2, dirtAlt3;
        public Sprite plankL, plankM, plankR;
        public Sprite pillarTop, pillarMid;
        public Sprite[] trees, bushes;
        public Sprite spikes, water, waterTop;
        public Sprite heartFull, heartEmpty;
        public Sprite[] enemyA, enemyB;
        public Sprite[] decor; // arbustos, flores, hongos, etc.
        public Sprite signArrow, fence, treeTop, treeTrunk;
        public Sprite houseWall, houseRoof, houseDoor, flag;

        public AudioClip music, jump, hurt, checkpoint, collect, stomp, fall, gameOver, respawn, victory, click;
    }

    /// <summary>Rutas a los recursos de Kenney (CC0). Se completan según el contenido de cada pack.</summary>
    static class Art
    {
        public const string EnemyFolderMarker = "/Kenney/Characters/";
        public static string T(int i) => $"{KenneyRoot}/Tiles/tile_{i:0000}.png";
        public static string C(int i) => $"{KenneyRoot}/Characters/tile_{i:0000}.png";
    }

    static Sprite S(string path, bool required = true)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null && required) throw new FileNotFoundException("Sprite no encontrado: " + path);
        return s;
    }

    static AudioClip A(string path, bool required = true)
    {
        var a = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (a == null && required) throw new FileNotFoundException("Audio no encontrado: " + path);
        return a;
    }

    static ArtSet LoadArt()
    {
        string pudu = "Assets/Art/Sprites/Pudu/";
        string props = "Assets/Art/Sprites/Props/";
        string bg = "Assets/Art/Backgrounds/";
        var a = new ArtSet
        {
            puduIdle = new[] { S(pudu + "pudu_idle_0.png"), S(pudu + "pudu_idle_1.png") },
            puduRun = Enumerable.Range(0, 4).Select(i => S($"{pudu}pudu_run_{i}.png")).ToArray(),
            puduJump = S(pudu + "pudu_jump.png"),
            puduFall = S(pudu + "pudu_fall.png"),
            fireOff = S(props + "fogata_apagada.png"),
            fireOn = Enumerable.Range(0, 3).Select(i => S($"{props}fogata_{i}.png")).ToArray(),
            maqui = S(props + "maqui.png"),
            sky = S(bg + "cielo_atardecer.png"),
            sun = S(bg + "sol_atardecer.png"),
            volcano = S(bg + "volcan_austral.png"),
            mountains = S(bg + "cordillera_volcan.png"),
            forest = S(bg + "bosque_nativo.png"),
            music = A("Assets/Audio/Music/bosque_ambiente_loop.wav"),
        };
        KenneyArt.Fill(a);
        return a;
    }

    // ------------------------------------------------------------------
    // Tiles
    // ------------------------------------------------------------------
    class TileSet
    {
        public TileBase grassL, grassM, grassR, dirtL, dirtM, dirtR, grassSingle;
        public TileBase dirtAlt1, dirtAlt2, dirtAlt3;
        public TileBase plankL, plankM, plankR;
        public TileBase spikes, water, waterTop;
    }

    static Tile MakeTile(string name, Sprite sprite, Tile.ColliderType collider)
    {
        string path = $"{TilesOut}/{name}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.colliderType = collider;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    static TileSet CreateTiles(ArtSet a)
    {
        var t = new TileSet
        {
            grassL = MakeTile("Suelo_PastoIzq", a.grassL, Tile.ColliderType.Grid),
            grassM = MakeTile("Suelo_Pasto", a.grassM, Tile.ColliderType.Grid),
            grassR = MakeTile("Suelo_PastoDer", a.grassR, Tile.ColliderType.Grid),
            grassSingle = MakeTile("Suelo_PastoSolo", a.grassSingle, Tile.ColliderType.Grid),
            dirtL = MakeTile("Suelo_TierraIzq", a.dirtL, Tile.ColliderType.Grid),
            dirtM = MakeTile("Suelo_Tierra", a.dirtM, Tile.ColliderType.Grid),
            dirtR = MakeTile("Suelo_TierraDer", a.dirtR, Tile.ColliderType.Grid),
            dirtAlt1 = MakeTile("Suelo_TierraVar1", a.dirtAlt1, Tile.ColliderType.Grid),
            dirtAlt2 = MakeTile("Suelo_TierraVar2", a.dirtAlt2, Tile.ColliderType.Grid),
            dirtAlt3 = MakeTile("Suelo_TierraVar3", a.dirtAlt3, Tile.ColliderType.Grid),
            plankL = MakeTile("Puente_Izq", a.plankL, Tile.ColliderType.Grid),
            plankM = MakeTile("Puente", a.plankM, Tile.ColliderType.Grid),
            plankR = MakeTile("Puente_Der", a.plankR, Tile.ColliderType.Grid),
            spikes = MakeTile("Zarzamora", a.spikes, Tile.ColliderType.Sprite),
            water = MakeTile("Agua", a.water, Tile.ColliderType.None),
            waterTop = MakeTile("Agua_Superficie", a.waterTop, Tile.ColliderType.None),
        };
        AssetDatabase.SaveAssets();
        CreatePalette(t);
        return t;
    }

    /// <summary>Crea una Tile Palette para seguir editando el nivel a mano desde Unity.</summary>
    static void CreatePalette(TileSet t)
    {
        try
        {
            const string palettePath = "Assets/Art/Palettes/Paleta_Bosque.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) != null) return;

            var root = new GameObject("Paleta_Bosque");
            var grid = root.AddComponent<Grid>();
            grid.cellSize = Vector3.one;
            var layer = new GameObject("Layer1");
            layer.transform.SetParent(root.transform);
            var tm = layer.AddComponent<Tilemap>();
            layer.AddComponent<TilemapRenderer>();

            TileBase[] row1 = { t.grassL, t.grassM, t.grassR, t.grassSingle, t.plankL, t.plankM, t.plankR };
            TileBase[] row2 = { t.dirtL, t.dirtM, t.dirtR, t.spikes, t.waterTop, t.water };
            for (int i = 0; i < row1.Length; i++) tm.SetTile(new Vector3Int(i, 1, 0), row1[i]);
            for (int i = 0; i < row2.Length; i++) tm.SetTile(new Vector3Int(i, 0, 0), row2[i]);

            PrefabUtility.SaveAsPrefabAsset(root, palettePath);
            UnityEngine.Object.DestroyImmediate(root);

            // Marca el prefab como paleta para que aparezca en la ventana Tile Palette.
            var palette = ScriptableObject.CreateInstance<GridPalette>();
            palette.name = "Palette Settings";
            AssetDatabase.AddObjectToAsset(palette, palettePath);
            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Sendero] No se pudo crear la Tile Palette (opcional): " + e.Message);
        }
    }

    // ------------------------------------------------------------------
    // Prefabs
    // ------------------------------------------------------------------
    class PrefabSet
    {
        public GameObject player, enemyWalker, enemyGuardian, checkpoint, maqui, movingPlatform, goal;
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        string path = $"{PrefabsOut}/{name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    static SpriteRenderer AddSprite(GameObject parent, string name, Sprite sprite, string sortingLayer, int order = 0)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        var sr = child.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = order;
        return sr;
    }

    static PrefabSet CreatePrefabs(ArtSet a)
    {
        var p = new PrefabSet();

        // Material físico sin fricción para que el pudú no se pegue a las paredes.
        const string matPath = "Assets/Art/Physics/SinFriccion.physicsMaterial2D";
        var noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(matPath);
        if (noFriction == null)
        {
            noFriction = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(noFriction, matPath);
        }

        // ---------- Jugador: Pudú ----------
        {
            var go = new GameObject("Pudu");
            go.tag = "Player";
            go.layer = 7;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.mass = 3f;
            rb.gravityScale = 3f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.sharedMaterial = noFriction;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(0.95f, 0.78f);
            col.offset = new Vector2(0.02f, 0.4f);
            col.sharedMaterial = noFriction;

            var sr = AddSprite(go, "Sprite", a.puduIdle[0], "Personajes", 10);

            var gc = new GameObject("GroundCheck");
            gc.transform.SetParent(go.transform, false);
            gc.transform.localPosition = new Vector3(0f, 0f, 0f);

            var pc = go.AddComponent<PlayerController>();
            pc.groundCheck = gc.transform;
            pc.groundCheckSize = new Vector2(0.8f, 0.12f);
            pc.groundLayer = 1 << GroundLayer;
            pc.spriteRenderer = sr;
            pc.idleFrames = a.puduIdle;
            pc.runFrames = a.puduRun;
            pc.jumpSprite = a.puduJump;
            pc.fallSprite = a.puduFall;

            go.AddComponent<PlayerHealth>();
            p.player = SavePrefab(go, "Pudu");
        }

        // ---------- Enemigos ----------
        GameObject MakeEnemy(string name, Sprite[] frames, float speed, float halfRange, Vector2 size)
        {
            var go = new GameObject(name);
            go.tag = "Enemy";
            go.layer = 8;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            col.offset = new Vector2(0f, size.y * 0.5f);
            var sr = AddSprite(go, "Sprite", frames[0], "Personajes", 5);
            var ep = go.AddComponent<EnemyPatrol>();
            ep.spriteRenderer = sr;
            ep.walkFrames = frames;
            ep.speed = speed;
            ep.leftDistance = halfRange;
            ep.rightDistance = halfRange;
            ep.spriteFacesLeft = KenneyArt.EnemiesFaceLeft;
            return SavePrefab(go, name);
        }
        p.enemyWalker = MakeEnemy("Enemigo_Patrulla", a.enemyA, 2f, 3f, new Vector2(0.9f, 0.8f));
        p.enemyGuardian = MakeEnemy("Enemigo_Guardian", a.enemyB, 2.8f, 4f, new Vector2(0.9f, 0.9f));
        {
            // El guardián tiene púas: no se puede aturdir saltando encima, hay que esquivarlo.
            var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(p.enemyGuardian));
            root.GetComponent<EnemyPatrol>().canBeStomped = false;
            PrefabUtility.SaveAsPrefabAsset(root, AssetDatabase.GetAssetPath(p.enemyGuardian));
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------- Checkpoint (fogata) ----------
        {
            var go = new GameObject("Checkpoint_Fogata");
            go.tag = "Checkpoint";
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.4f, 3f);
            col.offset = new Vector2(0f, 1.5f);
            var sr = AddSprite(go, "Fuego", a.fireOff, "Props", 0);
            sr.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var cp = go.AddComponent<Checkpoint>();
            cp.fireRenderer = sr;
            cp.unlitSprite = a.fireOff;
            cp.litFrames = a.fireOn;
            cp.spawnOffset = new Vector2(0.9f, 0.2f);

            // Luz cálida 2D que se enciende al activar la fogata.
            cp.fireLight = AddWarmLight(go, new Color(1f, 0.66f, 0.30f), 1.05f, 4.6f, new Vector3(0f, 0.8f, 0f));
            cp.fireLight.enabled = false;
            p.checkpoint = SavePrefab(go, "Checkpoint_Fogata");
        }

        // ---------- Fruto de maqui ----------
        {
            var go = new GameObject("Fruto_Maqui");
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.4f;
            AddSprite(go, "Sprite", a.maqui, "Props", 2);
            go.AddComponent<Collectible>();
            p.maqui = SavePrefab(go, "Fruto_Maqui");
        }

        // ---------- Plataforma móvil (3 tablones) ----------
        {
            var go = new GameObject("Plataforma_Movil");
            go.layer = GroundLayer;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = go.AddComponent<BoxCollider2D>();
            // La superficie de la viga queda a 12/18 del tile.
            col.size = new Vector2(3f, 0.4f);
            col.offset = new Vector2(1.5f, 12f / PPU - 0.2f);
            AddSprite(go, "Izq", a.plankL, "Escenario", 0).transform.localPosition = new Vector3(0.5f, 0.5f);
            AddSprite(go, "Centro", a.plankM, "Escenario", 0).transform.localPosition = new Vector3(1.5f, 0.5f);
            AddSprite(go, "Der", a.plankR, "Escenario", 0).transform.localPosition = new Vector3(2.5f, 0.5f);
            go.AddComponent<MovingPlatform>();
            p.movingPlatform = SavePrefab(go, "Plataforma_Movil");
        }

        // ---------- Meta: Refugio del Pudú ----------
        {
            var go = new GameObject("Meta_Refugio");
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2f, 3f);
            col.offset = new Vector2(0f, 1.5f);
            KenneyArt.BuildRefuge(go, a);
            go.AddComponent<GoalTrigger>();
            p.goal = SavePrefab(go, "Meta_Refugio");
        }

        AssetDatabase.SaveAssets();
        return p;
    }

    // ------------------------------------------------------------------
    // Escena del nivel
    // ------------------------------------------------------------------
    static Scene NewSceneFromTemplate(string path)
    {
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TemplateScene) != null)
        {
            AssetDatabase.CopyAsset(TemplateScene, path);
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, path);
        return scene;
    }

    static PrefabSet LoadPrefabs()
    {
        GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsOut}/{n}.prefab");
        return new PrefabSet
        {
            player = P("Pudu"), enemyWalker = P("Enemigo_Patrulla"), enemyGuardian = P("Enemigo_Guardian"),
            checkpoint = P("Checkpoint_Fogata"), maqui = P("Fruto_Maqui"), movingPlatform = P("Plataforma_Movil"),
            goal = P("Meta_Refugio"),
        };
    }

    static void BuildLevelScene()
    {
        var scene = NewSceneFromTemplate(LevelScene);
        var a = LoadArt();
        var t = CreateTiles(a);
        var p = LoadPrefabs();
        var layout = LevelLayout.Create();

        // ---------- Organización de la jerarquía ----------
        GameObject Folder(string name) => new GameObject("--- " + name + " ---");
        var managers = Folder("Managers");
        var world = Folder("Escenario");
        var actors = Folder("Personajes");
        var props = Folder("Props");

        // ---------- Grid y Tilemaps ----------
        var gridGo = new GameObject("Grid");
        gridGo.transform.SetParent(world.transform);
        gridGo.AddComponent<Grid>();

        Tilemap MakeTilemap(string name, string sorting, int order, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gridGo.transform, false);
            go.layer = layer;
            var tm = go.AddComponent<Tilemap>();
            var r = go.AddComponent<TilemapRenderer>();
            r.sortingLayerName = sorting;
            r.sortingOrder = order;
            return tm;
        }

        var groundTm = MakeTilemap("Suelo", "Escenario", 0, GroundLayer);
        var platformTm = MakeTilemap("Plataformas", "Escenario", 1, GroundLayer);
        var hazardTm = MakeTilemap("Obstaculos", "Escenario", 2, 0);
        var waterTm = MakeTilemap("Agua", "Frente", 0, 0);
        var decorTm = MakeTilemap("Decoracion", "Props", -5, 0);
        var supportTm = MakeTilemap("Soportes", "Fondo", 12, 0);
        // Sube los pilares 6 px para que el travesaño superior calce a ras bajo el tablón de la pasarela.
        supportTm.transform.localPosition = new Vector3(0f, 6f / PPU, 0f);

        // Terreno húmedo valdiviano y pasarelas propias ya vienen armonizados en paleta.
        decorTm.color = new Color(0.86f, 0.92f, 0.84f, 1f);
        waterTm.color = new Color(0.72f, 0.88f, 0.96f, 0.90f);

        layout.Paint(groundTm, platformTm, hazardTm, waterTm, decorTm, supportTm, world.transform, t, a);

        // Colisiones del suelo: TilemapCollider2D + CompositeCollider2D (sin aristas internas).
        AddCompositeCollider(groundTm.gameObject, false);
        // Plataformas de madera de un solo sentido (se atraviesan desde abajo).
        AddCompositeCollider(platformTm.gameObject, true);
        // Zarzamoras: Trigger que resta vida.
        var hazardCol = hazardTm.gameObject.AddComponent<TilemapCollider2D>();
        hazardCol.isTrigger = true;
        hazardTm.gameObject.AddComponent<Hazard>().mode = Hazard.HazardMode.Damage;

        // Quebrada / agua: zona de caída con muerte inmediata.
        var fallZone = new GameObject("ZonaCaida_Quebrada");
        fallZone.transform.SetParent(world.transform);
        var fz = fallZone.AddComponent<BoxCollider2D>();
        fz.isTrigger = true;
        fz.size = new Vector2(layout.Width + 20, 6f);
        fz.offset = new Vector2(layout.Width / 2f, -1.3f);
        fallZone.AddComponent<Hazard>().mode = Hazard.HazardMode.InstantKill;

        // ---------- Fondo con parallax ----------
        BuildBackground(a, layout, world.transform);

        // ---------- Punto A, jugador y checkpoints ----------
        var start = new GameObject("PuntoA_Inicio");
        start.transform.SetParent(props.transform);
        start.transform.position = layout.StartPosition;

        var player = (GameObject)PrefabUtility.InstantiatePrefab(p.player);
        player.transform.SetParent(actors.transform);
        player.transform.position = layout.StartPosition;

        foreach (var (pos, name) in layout.Checkpoints)
        {
            var cp = (GameObject)PrefabUtility.InstantiatePrefab(p.checkpoint);
            cp.transform.SetParent(props.transform);
            cp.transform.position = pos;
            cp.name = "Checkpoint - " + name;
            cp.GetComponent<Checkpoint>().checkpointName = name;
        }

        foreach (var e in layout.Enemies)
        {
            var en = (GameObject)PrefabUtility.InstantiatePrefab(e.guardian ? p.enemyGuardian : p.enemyWalker);
            en.transform.SetParent(actors.transform);
            en.transform.position = e.position;
            var ep = en.GetComponent<EnemyPatrol>();
            ep.leftDistance = e.left;
            ep.rightDistance = e.right;
            if (e.guardian) en.name = "Guardian del Refugio";
        }

        foreach (var f in layout.Fruits)
        {
            var fr = (GameObject)PrefabUtility.InstantiatePrefab(p.maqui);
            fr.transform.SetParent(props.transform);
            fr.transform.position = f;
        }

        foreach (var mp in layout.MovingPlatforms)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p.movingPlatform);
            go.transform.SetParent(world.transform);
            go.transform.position = mp.position;
            go.GetComponent<MovingPlatform>().travel = mp.travel;
        }

        var goal = (GameObject)PrefabUtility.InstantiatePrefab(p.goal);
        goal.transform.SetParent(props.transform);
        goal.transform.position = layout.GoalPosition;
        goal.name = "PuntoB_Refugio";

        foreach (var s in layout.Signs) KenneyArt.PlaceSign(props.transform, s.position, s.text, a);

        // ---------- Managers ----------
        var cmGo = new GameObject("CheckpointManager");
        cmGo.transform.SetParent(managers.transform);
        cmGo.AddComponent<CheckpointManager>().startPoint = start.transform;

        var audio = CreateAudioManager(a, managers.transform);

        // ---------- Cámara inteligente (Cinemachine) ----------
        SetupCamera(player.transform, layout, world.transform);

        // ---------- Luz global 2D (atardecer cálido para que destaquen las fogatas) ----------
        EnsureGlobalLight(new Color(0.96f, 0.91f, 0.88f), 0.92f);

        // ---------- Interfaz ----------
        BuildLevelUI(a, player.GetComponent<PlayerHealth>());

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, LevelScene);
    }

    static void AddCompositeCollider(GameObject go, bool oneWay)
    {
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var tc = go.AddComponent<TilemapCollider2D>();
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        // La viga del puente de Kenney es más delgada que el tile: se baja el collider 6 px (6/18)
        // para que el pudú camine sobre la madera y no flote sobre ella.
        var cc = go.AddComponent<CompositeCollider2D>();
        cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
        if (oneWay)
        {
            // La viga del puente de Kenney es más delgada que el tile: se baja el collider 6 px (6/18)
            // para que el pudú camine sobre la madera y no flote sobre ella.
            cc.offset = new Vector2(0f, -6f / PPU);
            cc.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            eff.useColliderMask = false;
        }
    }

    static void BuildBackground(ArtSet a, LevelLayout layout, Transform parent)
    {
        var root = new GameObject("Fondo_Parallax");
        root.transform.SetParent(parent);

        void TiledLayer(string name, Sprite sprite, int order, float px, float py, float y, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(-20f, y, 0f);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            float w = sprite.rect.width / PPU;
            float h = sprite.rect.height / PPU;
            int repeats = Mathf.CeilToInt((layout.Width + 80f) / (w * scale)) + 1;
            sr.size = new Vector2(w * repeats, h);
            sr.sortingLayerName = "Fondo";
            sr.sortingOrder = order;
            go.transform.position += new Vector3(sr.size.x * scale / 2f, 0f, 0f);
            var pl = go.AddComponent<ParallaxLayer>();
            pl.parallaxX = px;
            pl.parallaxY = py;
        }

        void SingleLandmark(string name, Sprite sprite, int order, float px, float py, Vector3 pos, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Fondo";
            sr.sortingOrder = order;
            var pl = go.AddComponent<ParallaxLayer>();
            pl.parallaxX = px;
            pl.parallaxY = py;
        }

        TiledLayer("Cielo", a.sky, 0, 0.94f, 0.90f, 8.8f, 1.05f);
        SingleLandmark("Sol_Atardecer", a.sun, 1, 0.96f, 0.90f, new Vector3(11.5f, 8.2f, 0f), 1.15f);
        SingleLandmark("Volcan_Austral", a.volcano, 2, 0.86f, 0.72f, new Vector3(16.0f, 8.5f, 0f), 1.12f);
        TiledLayer("Cordillera", a.mountains, 3, 0.74f, 0.58f, 7.2f, 1.0f);
        TiledLayer("Bosque_Nativo", a.forest, 4, 0.48f, 0.35f, 6.2f, 1.0f);
    }

    static AudioManager CreateAudioManager(ArtSet a, Transform parent)
    {
        var go = new GameObject("AudioManager");
        go.transform.SetParent(parent);
        var am = go.AddComponent<AudioManager>();
        am.musicSource = go.AddComponent<AudioSource>();
        am.sfxSource = go.AddComponent<AudioSource>();
        am.musicSource.playOnAwake = false;
        am.sfxSource.playOnAwake = false;
        am.music = a.music;
        am.jump = a.jump;
        am.hurt = a.hurt;
        am.checkpoint = a.checkpoint;
        am.collect = a.collect;
        am.stomp = a.stomp;
        am.fall = a.fall;
        am.gameOver = a.gameOver;
        am.respawn = a.respawn;
        am.victory = a.victory;
        am.uiClick = a.click;
        return am;
    }

    static void SetupCamera(Transform target, LevelLayout layout, Transform worldParent)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = camGo.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 6.5f;
        cam.backgroundColor = new Color(0.21f, 0.24f, 0.45f);
        cam.transform.position = new Vector3(layout.StartPosition.x, layout.StartPosition.y + 2f, -10f);
        if (cam.GetComponent<CinemachineBrain>() == null) cam.gameObject.AddComponent<CinemachineBrain>();

        // Límites de la cámara (no muestra fuera del bosque).
        var bounds = new GameObject("LimitesCamara");
        bounds.transform.SetParent(worldParent);
        bounds.layer = 2; // Ignore Raycast
        var poly = bounds.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        var r = layout.CameraBounds;
        poly.SetPath(0, new[]
        {
            new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin),
            new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax)
        });

        var vcamGo = new GameObject("CM Camara Inteligente");
        vcamGo.transform.position = cam.transform.position;
        var vcam = vcamGo.AddComponent<CinemachineCamera>();
        vcam.Follow = target;
        var lens = vcam.Lens;
        lens.OrthographicSize = 6.5f;
        vcam.Lens = lens;

        var composer = vcamGo.AddComponent<CinemachinePositionComposer>();
        composer.CameraDistance = 10f;
        composer.Damping = new Vector3(0.6f, 0.8f, 0f);
        var look = composer.Lookahead;
        look.Enabled = true;
        look.Time = 0.4f;
        look.Smoothing = 10f;
        look.IgnoreY = true;
        composer.Lookahead = look;
        var comp = composer.Composition;
        comp.ScreenPosition = new Vector2(-0.12f, 0.18f);
        comp.DeadZone.Enabled = true;
        comp.DeadZone.Size = new Vector2(0.12f, 0.18f);
        composer.Composition = comp;
        composer.TargetOffset = new Vector3(0f, 1.8f, 0f);

        var confiner = vcamGo.AddComponent<CinemachineConfiner2D>();
        confiner.BoundingShape2D = poly;
        confiner.Damping = 0.3f;
    }

    static void EnsureGlobalLight(Color color, float intensity)
    {
        var lights = UnityEngine.Object.FindObjectsByType<Light2D>();
        var global = lights.FirstOrDefault(l => l.lightType == Light2D.LightType.Global);
        if (global == null)
        {
            var go = new GameObject("Global Light 2D");
            global = go.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
        }
        global.color = color;
        global.intensity = intensity;
        // La luz global debe afectar a todas las Sorting Layers (las nuevas no se incluyen por defecto).
        global.targetSortingLayers = SortingLayer.layers.Select(l => l.id).ToArray();
        EditorUtility.SetDirty(global);
    }

    static Light2D AddWarmLight(GameObject parent, Color color, float intensity, float outerRadius, Vector3 localOffset = default)
    {
        var lgo = new GameObject("Luz_Calida");
        lgo.transform.SetParent(parent.transform, false);
        lgo.transform.localPosition = localOffset;
        var light = lgo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightOuterRadius = outerRadius;
        light.pointLightInnerRadius = outerRadius * 0.25f;
        light.falloffIntensity = 0.65f;
        light.targetSortingLayers = SortingLayer.layers.Select(l => l.id).ToArray();
        return light;
    }

    // ------------------------------------------------------------------
    // Interfaz (UI)
    // ------------------------------------------------------------------
    static readonly Color PanelColor = new Color(0.12f, 0.09f, 0.14f, 0.82f);
    static readonly Color ButtonColor = new Color(0.36f, 0.22f, 0.14f, 1f);
    static readonly Color ButtonHighlight = new Color(0.55f, 0.36f, 0.2f, 1f);
    static readonly Color TextColor = new Color(1f, 0.95f, 0.85f);

    static GameObject CreateCanvas(string name)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
        return go;
    }

    static RectTransform SetRect(GameObject go, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 pos, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var go = new GameObject(name, typeof(RectTransform));
        SetRect(go, parent, anchor, anchor, new Vector2(0.5f, 0.5f), pos, box);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = TextColor;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.fontStyle = FontStyles.Bold;
        t.outlineWidth = 0.18f;
        t.outlineColor = new Color32(40, 24, 18, 255);
        return t;
    }

    static Button MakeButton(Transform parent, string name, string text, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(name, typeof(RectTransform));
        SetRect(go, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(420, 84));
        var img = go.AddComponent<Image>();
        img.color = Color.white;
        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = ButtonHighlight;
        colors.selectedColor = ButtonHighlight;
        colors.pressedColor = new Color(0.25f, 0.15f, 0.1f);
        btn.colors = colors;
        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.16f, 0.1f, 0.07f);
        outline.effectDistance = new Vector2(4, -4);
        Label(go.transform, "Texto", text, 38, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 80));
        if (action != null) UnityEventTools.AddPersistentListener(btn.onClick, action);
        return btn;
    }

    static GameObject Panel(Transform parent, string name, string title, Vector2 size)
    {
        var bg = new GameObject(name, typeof(RectTransform));
        SetRect(bg, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        bg.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);

        var box = new GameObject("Caja", typeof(RectTransform));
        SetRect(box, bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        box.AddComponent<Image>().color = PanelColor;
        var o = box.AddComponent<Outline>();
        o.effectColor = new Color(0.9f, 0.7f, 0.45f);
        o.effectDistance = new Vector2(5, -5);
        Label(box.transform, "Titulo", title, 72, new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(size.x - 40, 110));
        return bg;
    }

    static void BuildLevelUI(ArtSet a, PlayerHealth player)
    {
        var canvas = CreateCanvas("Canvas_HUD");
        var ui = canvas.AddComponent<UIManager>();
        ui.player = player;
        ui.heartFull = a.heartFull;
        ui.heartEmpty = a.heartEmpty;
        ui.menuSceneName = "MainMenu";

        // Corazones (arriba a la izquierda)
        var heartsRoot = new GameObject("Salud", typeof(RectTransform));
        SetRect(heartsRoot, canvas.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -30), new Vector2(320, 90));
        var hearts = new List<Image>();
        for (int i = 0; i < 3; i++)
        {
            var h = new GameObject("Corazon_" + (i + 1), typeof(RectTransform));
            SetRect(h, heartsRoot.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 86, 0), new Vector2(76, 76));
            var img = h.AddComponent<Image>();
            img.sprite = a.heartFull;
            img.preserveAspect = true;
            hearts.Add(img);
        }
        ui.hearts = hearts.ToArray();

        // Frutos (arriba a la derecha)
        var fruitRoot = new GameObject("Frutos", typeof(RectTransform));
        SetRect(fruitRoot, canvas.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(300, 80));
        var icon = new GameObject("IconoMaqui", typeof(RectTransform));
        SetRect(icon, fruitRoot.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(72, 72));
        var iconImg = icon.AddComponent<Image>();
        iconImg.sprite = a.maqui;
        iconImg.preserveAspect = true;
        ui.fruitText = Label(fruitRoot.transform, "Contador", "0 / 0", 54, new Vector2(1, 0.5f), new Vector2(-80, 0), new Vector2(170, 80), TextAlignmentOptions.Right);

        // Aviso breve (arriba al centro)
        var toast = new GameObject("Aviso", typeof(RectTransform));
        SetRect(toast, canvas.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(900, 80));
        toast.AddComponent<Image>().color = new Color(0.12f, 0.09f, 0.14f, 0.6f);
        ui.toastGroup = toast.AddComponent<CanvasGroup>();
        ui.toastGroup.blocksRaycasts = false;
        ui.toastText = Label(toast.transform, "Texto", "", 40, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 76));

        // Panel Game Over
        var go = Panel(canvas.transform, "Panel_GameOver", "GAME OVER", new Vector2(820, 620));
        var goBox = go.transform.Find("Caja");
        Label(goBox, "Mensaje", "El pudú se quedó sin corazones.\nVolverá a la última fogata encendida.", 34, new Vector2(0.5f, 1f), new Vector2(0, -215), new Vector2(740, 120));
        ui.respawnButton = MakeButton(goBox, "Btn_Reaparecer", "Reaparecer (Enter)", new Vector2(0, -50), ui.OnRespawnButton);
        MakeButton(goBox, "Btn_Reiniciar", "Reiniciar nivel", new Vector2(0, -150), ui.OnRestartButton);
        MakeButton(goBox, "Btn_Menu", "Menú principal", new Vector2(0, -250), ui.OnMenuButton);
        ui.gameOverPanel = go;

        // Panel Victoria
        var vic = Panel(canvas.transform, "Panel_Victoria", "¡LLEGASTE AL REFUGIO!", new Vector2(1160, 620));
        var vicBox = vic.transform.Find("Caja");
        ui.victoryStatsText = Label(vicBox, "Estadisticas", "", 40, new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(760, 140));
        ui.victoryFirstButton = MakeButton(vicBox, "Btn_JugarDeNuevo", "Jugar de nuevo", new Vector2(0, -90), ui.OnRestartButton);
        MakeButton(vicBox, "Btn_Menu", "Menú principal", new Vector2(0, -190), ui.OnMenuButton);
        ui.victoryPanel = vic;

        // Panel Pausa
        var pause = Panel(canvas.transform, "Panel_Pausa", "PAUSA", new Vector2(760, 560));
        var pauseBox = pause.transform.Find("Caja");
        ui.pauseFirstButton = MakeButton(pauseBox, "Btn_Continuar", "Continuar (Esc)", new Vector2(0, 40), ui.TogglePause);
        MakeButton(pauseBox, "Btn_Reiniciar", "Reiniciar nivel", new Vector2(0, -60), ui.OnRestartButton);
        MakeButton(pauseBox, "Btn_Menu", "Menú principal", new Vector2(0, -160), ui.OnMenuButton);
        ui.pausePanel = pause;

        go.SetActive(false);
        vic.SetActive(false);
        pause.SetActive(false);
    }

    // ------------------------------------------------------------------
    // Menú principal
    // ------------------------------------------------------------------
    static void BuildMenuScene()
    {
        var scene = NewSceneFromTemplate(MenuScene);
        var a = LoadArt();

        var cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.transform.position = new Vector3(0, 6f, -10f);
        cam.backgroundColor = new Color(0.21f, 0.24f, 0.45f);

        // Fondo panorámico orgánico: cielo sin costuras, sol único, volcán austral, cordillera y bosque nativo.
        void BgTiled(string name, Sprite s, int order, float y, float xOffset = 0f)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(xOffset, y, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(s.rect.width / PPU * 3f, s.rect.height / PPU);
            sr.sortingLayerName = "Fondo";
            sr.sortingOrder = order;
        }
        void BgSingle(string name, Sprite s, int order, Vector3 pos, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingLayerName = "Fondo";
            sr.sortingOrder = order;
        }
        BgTiled("Cielo", a.sky, 0, 5.4f, 4.2f);
        BgSingle("Sol_Atardecer", a.sun, 1, new Vector3(5.2f, 5.1f, 0f), 1.12f);
        BgSingle("Volcan_Austral", a.volcano, 2, new Vector3(-0.8f, 4.7f, 0f), 1.0f);
        BgTiled("Cordillera", a.mountains, 3, 5.6f, -6f);
        BgTiled("Bosque_Nativo", a.forest, 4, 5.7f, -4f);

        var pudu = new GameObject("Pudu_Menu");
        pudu.transform.position = new Vector3(-5.0f, 0.9f, 0f);
        pudu.transform.localScale = Vector3.one * 2.5f;
        var psr = pudu.AddComponent<SpriteRenderer>();
        psr.sprite = a.puduIdle[0];
        psr.sortingLayerName = "Personajes";
        var pfb = pudu.AddComponent<SpriteFlipbook>();
        pfb.frames = a.puduIdle;
        pfb.framesPerSecond = 2f;

        EnsureGlobalLight(new Color(0.98f, 0.94f, 0.90f), 1f);
        var audio = CreateAudioManager(a, null);

        var canvas = CreateCanvas("Canvas_Menu");
        var menu = canvas.AddComponent<MainMenu>();
        menu.levelSceneName = "Level1_Bosque";

        // Título y subtítulo en la franja oscura superior del cielo, con sombra para máximo contraste.
        var titleShadow = Label(canvas.transform, "Titulo_Sombra", "Sendero del Pudú", 118, new Vector2(0.5f, 1f), new Vector2(5, -115), new Vector2(1500, 160));
        titleShadow.color = new Color(0.10f, 0.06f, 0.09f, 0.85f);
        Label(canvas.transform, "Titulo", "Sendero del Pudú", 118, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1500, 160));

        var subShadow = Label(canvas.transform, "Subtitulo_Sombra", "Un viaje por el bosque nativo del sur de Chile", 40, new Vector2(0.5f, 1f), new Vector2(3, -206), new Vector2(1500, 70));
        subShadow.color = new Color(0.10f, 0.06f, 0.09f, 0.85f);
        Label(canvas.transform, "Subtitulo", "Un viaje por el bosque nativo del sur de Chile", 40, new Vector2(0.5f, 1f), new Vector2(0, -203), new Vector2(1500, 70));

        var buttons = new GameObject("Botones", typeof(RectTransform));
        SetRect(buttons, canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300, -80), new Vector2(420, 400));
        var play = MakeButton(buttons.transform, "Btn_Jugar", "Jugar", new Vector2(0, 110), menu.Jugar);
        var controls = MakeButton(buttons.transform, "Btn_Controles", "Controles", new Vector2(0, 0), null);
        UnityEventTools.AddBoolPersistentListener(controls.onClick, menu.MostrarControles, true);
        MakeButton(buttons.transform, "Btn_Salir", "Salir", new Vector2(0, -110), menu.Salir);

        var cpanel = Panel(canvas.transform, "Panel_Controles", "CONTROLES", new Vector2(980, 700));
        var cbox = cpanel.transform.Find("Caja");
        Label(cbox, "Texto",
            "Mover:  A / D  o  ← / →\n" +
            "Saltar:  Espacio / W / ↑  (mantén para saltar más alto)\n" +
            "Pausa:  Esc\n\n" +
            "Esquiva las zarzamoras y los enemigos,\nsalta sobre ellos para aturdirlos y\nenciende las fogatas para guardar tu avance.",
            36, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(900, 420));
        var back = MakeButton(cbox, "Btn_Volver", "Volver", new Vector2(0, -260), null);
        UnityEventTools.AddBoolPersistentListener(back.onClick, menu.MostrarControles, false);
        menu.controlsPanel = cpanel;
        cpanel.SetActive(false);

        EventSystem.current?.SetSelectedGameObject(play.gameObject);
        var es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (es != null) es.firstSelectedGameObject = play.gameObject;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MenuScene);
    }

    static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(LevelScene, true),
        };
        // Borra la escena de ejemplo de la plantilla si quedó en el proyecto.
        if (File.Exists("Assets/Scenes/SampleScene.unity")) AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
    }
}
