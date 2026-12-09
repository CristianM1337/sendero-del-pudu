using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static partial class SenderoBuilder
{
    /// <summary>
    /// Dirección de arte del bosque húmedo valdiviano:
    /// combina terreno musgoso, pasarelas de madera nativa, árboles orgánicos y arbustos en tonos de verde
    /// propios del proyecto con accesorios y audio CC0 de Kenney.
    /// </summary>
    static class KenneyArt
    {
        public const bool EnemiesFaceLeft = false;

        const string Tiles = KenneyRoot + "/Tiles/";
        const string Farm = KenneyRoot + "/Farm/";
        const string Enemies = "Assets/Art/Sprites/Enemies/";
        const string Props = "Assets/Art/Sprites/Props/";
        const string Env = "Assets/Art/Sprites/Environment/";
        const string Sfx = "Assets/Audio/SFX/";

        static Sprite T(int i) => S($"{Tiles}tile_{i:0000}.png");
        static Sprite F(int i) => S($"{Farm}tile_{i:0000}.png");

        public static void Fill(ArtSet a)
        {
            // Terreno húmedo valdiviano propio: pasto musgoso + tierra oscura húmeda.
            a.grassSingle = S(Env + "suelo_pasto_solo.png");
            a.grassL = S(Env + "suelo_pasto_izq.png");
            a.grassM = S(Env + "suelo_pasto_med.png");
            a.grassR = S(Env + "suelo_pasto_der.png");
            a.dirtL = S(Env + "suelo_tierra_izq.png");
            a.dirtM = S(Env + "suelo_tierra_med.png");
            a.dirtR = S(Env + "suelo_tierra_der.png");
            a.dirtAlt1 = S(Env + "suelo_tierra_musgo.png");
            a.dirtAlt2 = S(Env + "suelo_tierra_med.png");
            a.dirtAlt3 = S(Env + "suelo_tierra_musgo.png");

            // Pasarelas rústicas de madera nativa con musgo y pilares de tronco (sin argollas metálicas).
            a.plankL = S(Env + "pasarela_izq.png");
            a.plankM = S(Env + "pasarela_med.png");
            a.plankR = S(Env + "pasarela_der.png");
            a.pillarTop = S(Env + "pilar_top.png");
            a.pillarMid = S(Env + "pilar_mid.png");

            // Árboles orgánicos (coigües, araucaria, ciprés) y arbustos variados en tonos de verde.
            a.trees = new[]
            {
                S(Env + "arbol_coigue_grande.png"),
                S(Env + "arbol_coigue_musgo.png"),
                S(Env + "arbol_araucaria.png"),
                S(Env + "arbol_cipres.png"),
            };
            a.bushes = new[]
            {
                S(Env + "arbusto_pino.png"),
                S(Env + "arbusto_esmeralda.png"),
                S(Env + "arbusto_musgo.png"),
            };

            // Zarzamora propia con espinas y moras + agua de quebrada.
            a.spikes = S(Props + "zarzamora.png");
            a.waterTop = T(53); a.water = T(73);

            // HUD
            a.heartFull = T(44); a.heartEmpty = T(46);

            // Fauna del bosque: zorro travieso (patrulla) y puercoespín (guardián con púas).
            a.enemyA = new[]
            {
                S(Enemies + "zorro_0.png"), S(Enemies + "zorro_1.png"),
                S(Enemies + "zorro_2.png"), S(Enemies + "zorro_3.png"),
            };
            a.enemyB = new[]
            {
                S(Enemies + "puercoespin_0.png"), S(Enemies + "puercoespin_1.png"),
            };

            a.jump = A(Sfx + "sfx_salto.ogg");
            a.hurt = A(Sfx + "sfx_dano.ogg");
            a.checkpoint = A(Sfx + "sfx_checkpoint.ogg");
            a.collect = A(Sfx + "sfx_fruto.ogg");
            a.stomp = A(Sfx + "sfx_pisoton.ogg");
            a.fall = A(Sfx + "sfx_caida.ogg");
            a.gameOver = A(Sfx + "sfx_game_over.ogg");
            a.respawn = A(Sfx + "sfx_reaparecer.ogg");
            a.victory = A(Sfx + "sfx_victoria.ogg");
            a.click = A(Sfx + "sfx_click.ogg");
        }

        // ---------------- Decoración, pilares de madera y flora orgánica ----------------
        static readonly Dictionary<Sprite, Tile> cache = new();

        static Tile DecorTile(string key, Sprite sprite)
        {
            if (cache.TryGetValue(sprite, out var t) && t != null) return t;
            t = MakeTile("Deco_" + key, sprite, Tile.ColliderType.None);
            cache[sprite] = t;
            return t;
        }

        static void PlaceFenceRun(Tilemap decor, int x0, int x1, int y)
        {
            var left = DecorTile("CercaIzq", F(38));
            var mid = DecorTile("CercaMed", F(40));
            var right = DecorTile("CercaDer", F(41));
            for (int x = x0; x <= x1; x++)
            {
                var tile = x == x0 ? left : (x == x1 ? right : mid);
                decor.SetTile(new Vector3Int(x, y, 0), tile);
            }
        }

        public static void Decorate(LevelLayout layout, Tilemap decor, Tilemap supports, Transform worldParent, ArtSet a)
        {
            cache.Clear();
            var rng = new System.Random(2026);

            // 1. Pilares de tronco natural bajo CADA pasarela (calzan a ras con el tablón de madera).
            var postTop = DecorTile("PilarMaderaTop", a.pillarTop);
            var postMid = DecorTile("PilarMaderaMid", a.pillarMid);
            foreach (var p in layout.Platforms)
            {
                int[] supportXs = { p.x0, p.x1 };
                foreach (int sx in supportXs)
                {
                    int gh = layout.HeightAt(sx);
                    if (gh == int.MinValue || gh >= p.row) continue;
                    for (int y = gh - 1; y < p.row; y++)
                    {
                        Tile tile = (y == p.row - 1) ? postTop : postMid;
                        supports.SetTile(new Vector3Int(sx, y, 0), tile);
                    }
                }
            }

            // 2. Postes de madera en las riberas de las quebradas.
            var bankPost = DecorTile("PosteRibera", T(105));
            foreach (int bx in new[] { 44, 48, 125, 129, 140, 153 })
            {
                int bh = layout.HeightAt(bx);
                if (bh != int.MinValue) decor.SetTile(new Vector3Int(bx, bh, 0), bankPost);
            }

            // 3. Flora orgánica de fondo: árboles (coigües, araucarias, cipreses) + arbustos continuos en variados verdes.
            var vegRoot = new GameObject("Vegetacion_Bosque");
            vegRoot.transform.SetParent(worldParent, false);

            // Árboles dispuestos con intención a lo largo de todo el sendero (sin árboles cuadrados).
            // kind: 0 = coigüe grande, 1 = coigüe musgo, 2 = araucaria, 3 = ciprés
            (float x, int kind, float scale, bool flip, Color tint)[] forestTrees =
            {
                // Claro inicial (enmarca Punto A y la entrada al bosque)
                (-8.5f, 2, 1.15f, false, new Color(0.84f, 0.90f, 0.86f)),
                (-4.0f, 0, 1.05f, false, new Color(0.92f, 0.96f, 0.90f)),
                (-0.5f, 3, 1.00f, true,  new Color(0.86f, 0.94f, 0.90f)),
                (9.2f,  1, 0.96f, false, new Color(0.95f, 1.00f, 0.90f)),
                (17.5f, 0, 1.04f, true,  new Color(0.90f, 0.96f, 0.88f)),
                (21.8f, 3, 0.92f, false, new Color(0.84f, 0.92f, 0.88f)),
                // Colina y hondonada Zona 1
                (23.6f, 1, 0.90f, true,  new Color(0.94f, 0.98f, 0.88f)),
                (33.2f, 2, 1.08f, false, new Color(0.88f, 0.94f, 0.90f)),
                (42.5f, 0, 0.94f, false, new Color(0.90f, 0.96f, 0.88f)),
                // Campamento 1 (Fogata del Sendero)
                (50.5f, 3, 1.05f, false, new Color(0.84f, 0.92f, 0.88f)),
                (54.2f, 1, 1.00f, true,  new Color(0.94f, 0.98f, 0.88f)),
                (60.5f, 0, 0.98f, false, new Color(0.88f, 0.95f, 0.88f)),
                // Zona 2: Dosel del bosque valdiviano acompañando las pasarelas altas
                (66.5f, 2, 1.15f, false, new Color(0.86f, 0.93f, 0.88f)),
                (72.0f, 0, 1.12f, true,  new Color(0.90f, 0.96f, 0.88f)),
                (77.5f, 3, 1.16f, false, new Color(0.82f, 0.90f, 0.88f)),
                (83.5f, 1, 1.10f, false, new Color(0.95f, 1.00f, 0.90f)),
                (89.5f, 2, 1.20f, true,  new Color(0.86f, 0.94f, 0.88f)),
                (95.5f, 0, 1.14f, false, new Color(0.88f, 0.96f, 0.86f)),
                (102.0f,3, 1.12f, true,  new Color(0.82f, 0.90f, 0.88f)),
                (108.0f,1, 1.15f, false, new Color(0.94f, 1.00f, 0.88f)),
                (114.5f,2, 1.14f, false, new Color(0.86f, 0.93f, 0.88f)),
                (121.0f,0, 1.04f, true,  new Color(0.90f, 0.96f, 0.88f)),
                // Campamento 2 (Tótem del Puente)
                (130.8f,3, 1.02f, false, new Color(0.84f, 0.92f, 0.88f)),
                (136.2f,1, 0.96f, true,  new Color(0.95f, 1.00f, 0.90f)),
                // Zona 3: Quebrada final, ascenso y santuario del Refugio
                (154.8f,0, 1.02f, false, new Color(0.90f, 0.96f, 0.88f)),
                (161.8f,3, 0.98f, true,  new Color(0.84f, 0.92f, 0.88f)),
                (166.5f,1, 1.02f, false, new Color(0.94f, 1.00f, 0.88f)),
                (171.2f,2, 1.12f, false, new Color(0.86f, 0.93f, 0.88f)),
                (175.8f,0, 1.00f, true,  new Color(0.90f, 0.96f, 0.88f)),
                (186.8f,2, 1.16f, false, new Color(0.86f, 0.94f, 0.88f)),
                (196.2f,0, 1.08f, true,  new Color(0.92f, 0.98f, 0.88f)),
                (199.0f,3, 1.12f, false, new Color(0.82f, 0.90f, 0.86f)),
            };

            int treeIdx = 0;
            foreach (var tr in forestTrees)
            {
                int ix = Mathf.RoundToInt(tr.x);
                int gh = layout.HeightAt(ix);
                if (gh == int.MinValue || gh >= 15) continue;
                var go = new GameObject($"Arbol_{treeIdx++:00}");
                go.transform.SetParent(vegRoot.transform, false);
                go.transform.position = new Vector3(tr.x, gh - 0.04f, 0f);
                go.transform.localScale = Vector3.one * tr.scale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = a.trees[tr.kind % a.trees.Length];
                sr.flipX = tr.flip;
                sr.color = tr.tint;
                sr.sortingLayerName = "Fondo";
                // Alterna orden 7 y 8 para dar superposición orgánica entre árboles cercanos y lejanos.
                sr.sortingOrder = (tr.kind == 2 || tr.kind == 3) ? 7 : 8;
            }

            // Franja continua de arbustos orgánicos de fondo en múltiples tonalidades de verde húmedo.
            Color[] bushTints =
            {
                new Color(0.86f, 0.94f, 0.88f, 1f),
                new Color(0.94f, 1.00f, 0.90f, 1f),
                new Color(0.80f, 0.90f, 0.86f, 1f),
                new Color(0.96f, 0.98f, 0.86f, 1f),
            };
            int bushIdx = 0;
            for (float bx = -10.0f; bx <= 199.0f; bx += 2.6f)
            {
                float jitterX = bx + (float)(rng.NextDouble() * 0.9 - 0.45);
                int ix = Mathf.RoundToInt(jitterX);
                int gh = layout.HeightAt(ix);
                if (gh == int.MinValue || gh >= 15) continue;
                // Evita que un arbusto quede colgando sobre el borde de una quebrada o escalón pronunciado.
                if (layout.HeightAt(ix - 1) != gh || layout.HeightAt(ix + 1) != gh) continue;
                // Deja despejada la puerta del refugio.
                if (Mathf.Abs(jitterX - layout.GoalPosition.x) < 2.4f) continue;

                var bgo = new GameObject($"Arbusto_{bushIdx++:00}");
                bgo.transform.SetParent(vegRoot.transform, false);
                bgo.transform.position = new Vector3(jitterX, gh - 0.05f, 0f);
                float sc = 0.88f + (float)rng.NextDouble() * 0.34f;
                bgo.transform.localScale = new Vector3(sc, sc * (0.92f + (float)rng.NextDouble() * 0.16f), 1f);
                var bsr = bgo.AddComponent<SpriteRenderer>();
                bsr.sprite = a.bushes[rng.Next(a.bushes.Length)];
                bsr.flipX = rng.NextDouble() < 0.5;
                bsr.color = bushTints[rng.Next(bushTints.Length)];
                bsr.sortingLayerName = "Fondo";
                bsr.sortingOrder = 9;
            }

            // 4. Cercas rústicas en el claro inicial, los dos campamentos y el refugio.
            PlaceFenceRun(decor, 1, 4, layout.HeightAt(2));
            PlaceFenceRun(decor, 56, 57, layout.HeightAt(57));
            PlaceFenceRun(decor, 132, 133, layout.HeightAt(133));
            PlaceFenceRun(decor, 188, 190, layout.HeightAt(189));

            // 5. Acentos de sotobosque húmedo (helechos, hongos rojos, tocones con musgo, brotes verdes).
            var undergrowth = new List<Tile>
            {
                DecorTile("Helecho1", T(124)), DecorTile("Helecho2", T(125)),
                DecorTile("HongoRojo", T(128)), DecorTile("ArbustoBajo", F(54)),
                DecorTile("ToconMusgo", F(55)), DecorTile("Bayas", F(57)),
                DecorTile("Follaje1", F(73)), DecorTile("Brote1", F(88)),
                DecorTile("Brote2", F(89)),
            };

            for (int x = LevelLayout.MinX + 3; x <= LevelLayout.MaxX - 5; x++)
            {
                if (!layout.IsFreeForDecor(x)) continue;
                int h = layout.HeightAt(x);
                if (decor.GetTile(new Vector3Int(x, h, 0)) != null) continue;
                if (rng.NextDouble() < 0.32)
                {
                    decor.SetTile(new Vector3Int(x, h, 0), undergrowth[rng.Next(undergrowth.Count)]);
                }
            }

            var r = decor.GetComponent<TilemapRenderer>();
            r.sortingLayerName = "Fondo";
            r.sortingOrder = 11;
        }

        // ---------------- Refugio (Punto B): cabaña acogedora + familia pudú + fogata ----------------
        public static void BuildRefuge(GameObject goal, ArtSet a)
        {
            void Part(string name, Sprite s, float x, float y, int order = 0)
            {
                var sr = AddSprite(goal, name, s, "Props", order);
                sr.transform.localPosition = new Vector3(x, y, 0f);
            }

            Part("TechoIzq", F(64), -1.0f, 1.5f, 0);
            Part("TechoCentro", F(65), 0.0f, 1.5f, 0);
            Part("TechoDer", F(67), 1.0f, 1.5f, 0);
            Part("MuroIzq", F(84), -1.0f, 0.5f, 0);
            Part("Puerta", T(130), 0.0f, 0.5f, 0);
            Part("MuroDer", F(86), 1.0f, 0.5f, 0);

            var flag = AddSprite(goal, "Bandera", T(111), "Props", 1);
            flag.transform.localPosition = new Vector3(2.0f, 0.5f, 0f);
            var fb = flag.gameObject.AddComponent<SpriteFlipbook>();
            fb.frames = new[] { T(111), T(112) };
            fb.framesPerSecond = 4f;

            var fire = AddSprite(goal, "Fogata_Refugio", a.fireOn[0], "Props", 2);
            fire.transform.localPosition = new Vector3(-2.1f, 0.5f, 0f);
            var ffb = fire.gameObject.AddComponent<SpriteFlipbook>();
            ffb.frames = a.fireOn;
            ffb.framesPerSecond = 8f;
            AddWarmLight(fire.gameObject, new Color(1f, 0.68f, 0.34f), 1.1f, 4.5f);

            var mate = AddSprite(goal, "Manada_Pudu", a.puduIdle[0], "Props", 3);
            mate.transform.localPosition = new Vector3(1.1f, 0.0f, 0f);
            mate.flipX = true;
            var mfb = mate.gameObject.AddComponent<SpriteFlipbook>();
            mfb.frames = a.puduIdle;
            mfb.framesPerSecond = 2f;

            AddWarmLight(goal, new Color(1f, 0.78f, 0.45f), 0.75f, 5.5f, new Vector3(0f, 1.1f, 0f));

            var label = WorldText(goal.transform, "Texto_Refugio", "Refugio del Pudú", new Vector3(0f, 2.75f, 0f), 3.0f);
            label.color = new Color(1f, 0.93f, 0.74f);
        }

        // ---------------- Letreros ----------------
        public static void PlaceSign(Transform parent, Vector3 position, string text, ArtSet a)
        {
            var go = new GameObject("Letrero - " + text.Replace("\n", " "));
            go.transform.SetParent(parent);
            go.transform.position = position;
            var sr = AddSprite(go, "Poste", T(86), "Props", 0);
            sr.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            WorldText(go.transform, "Texto", text, new Vector3(0f, 1.65f, 0f), 2.45f);
        }

        static TextMeshPro WorldText(Transform parent, string name, string text, Vector3 localPos, float size)
        {
            var bgSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            if (bgSprite != null)
            {
                string[] lines = text.Split('\n');
                int maxChars = 1;
                foreach (var l in lines) if (l.Length > maxChars) maxChars = l.Length;
                float w = Mathf.Max(1.9f, maxChars * size * 0.068f + 0.50f);
                float h = lines.Length * size * 0.145f + 0.28f;

                var bg = new GameObject(name + "_Fondo");
                bg.transform.SetParent(parent, false);
                bg.transform.localPosition = localPos;
                var bsr = bg.AddComponent<SpriteRenderer>();
                bsr.sprite = bgSprite;
                bsr.drawMode = SpriteDrawMode.Sliced;
                bsr.size = new Vector2(w, h);
                bsr.color = new Color(0.11f, 0.08f, 0.14f, 0.76f);
                bsr.sortingLayerName = "Props";
                bsr.sortingOrder = 19;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.color = new Color(1f, 0.96f, 0.88f);
            t.fontStyle = FontStyles.Bold;
            t.rectTransform.sizeDelta = new Vector2(6f, 2f);
            t.sortingLayerID = SortingLayer.NameToID("Props");
            t.sortingOrder = 20;
            return t;
        }
    }
}
