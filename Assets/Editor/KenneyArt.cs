using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static partial class SenderoBuilder
{
    /// <summary>
    /// Asignación de los recursos de Kenney (CC0, kenney.nl) a los elementos del juego:
    /// Pixel Platformer (tiles, enemigos, corazones, letreros, refugio), Farm Expansion (decoración)
    /// y los packs de audio Digital Audio, Impact Sounds y Music Jingles.
    /// </summary>
    static class KenneyArt
    {
        public const bool EnemiesFaceLeft = true;

        const string Tiles = KenneyRoot + "/Tiles/";
        const string Chars = KenneyRoot + "/Characters/";
        const string Farm = KenneyRoot + "/Farm/";
        const string Sfx = "Assets/Audio/SFX/";

        static Sprite T(int i) => S($"{Tiles}tile_{i:0000}.png");
        static Sprite C(int i) => S($"{Chars}tile_{i:0000}.png");
        static Sprite F(int i) => S($"{Farm}tile_{i:0000}.png");

        public static void Fill(ArtSet a)
        {
            // Suelo: pasto (fila superior) y tierra (relleno), con bordes izquierdo/derecho.
            a.grassSingle = T(20); a.grassL = T(21); a.grassM = T(22); a.grassR = T(23);
            a.dirtL = T(121); a.dirtM = T(122); a.dirtR = T(123);
            // Puentes de madera (plataformas de un solo sentido).
            a.plankL = T(90); a.plankM = T(91); a.plankR = T(92);
            // Zarzamoras con espinas y agua de la quebrada.
            a.spikes = T(68);
            a.waterTop = T(53); a.water = T(73);
            // HUD
            a.heartFull = T(44); a.heartEmpty = T(46);
            // Enemigos: patrullero (se puede aturdir) y guardián con púas (hay que esquivarlo).
            a.enemyA = new[] { C(18), C(19) };
            a.enemyB = new[] { C(15), C(16) };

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

        // ---------------- Decoración del bosque ----------------
        static readonly Dictionary<Sprite, Tile> cache = new();

        static Tile DecorTile(string key, Sprite sprite)
        {
            if (cache.TryGetValue(sprite, out var t) && t != null) return t;
            t = MakeTile("Deco_" + key, sprite, Tile.ColliderType.None);
            cache[sprite] = t;
            return t;
        }

        public static void Decorate(LevelLayout layout, Tilemap decor, ArtSet a)
        {
            cache.Clear();
            var rng = new System.Random(2024);

            // Árbol grande (copa 3x2 + tronco) y árbol columna.
            Tile[,] bigCanopy =
            {
                { DecorTile("CopaSupIzq", T(17)), DecorTile("CopaSup", T(18)), DecorTile("CopaSupDer", T(19)) },
                { DecorTile("CopaMedIzq", T(37)), DecorTile("CopaMed", T(38)), DecorTile("CopaMedDer", T(39)) },
                { DecorTile("CopaInfIzq", T(77)), DecorTile("CopaTronco", T(97)), DecorTile("CopaInfDer", T(79)) },
            };
            var trunk = DecorTile("Tronco", T(116));
            var trunkBase = DecorTile("TroncoRaiz", T(137));
            var colTop = DecorTile("ColumnaCopa", T(16));
            var colMid = DecorTile("ColumnaCopaMedia", T(36));
            var colBranch = DecorTile("ColumnaRama", T(96));

            var small = new List<Tile>
            {
                DecorTile("Pasto1", T(124)), DecorTile("Pasto2", T(125)), DecorTile("Hongo", T(128)),
                DecorTile("Hongo2", T(129)), DecorTile("Arbusto1", F(73)), DecorTile("Arbusto2", F(75)),
                DecorTile("Brote", F(90)), DecorTile("PastoSeco1", F(105)), DecorTile("PastoSeco2", F(106)),
                DecorTile("Pino", T(126)),
            };

            // La zona 2 tiene la ruta alta encima: ahí solo va decoración baja.
            bool UnderUpperRoute(int x) => x >= 62 && x <= 127;
            int lastTree = -100;

            for (int x = LevelLayout.MinX + 3; x <= LevelLayout.MaxX - 3; x++)
            {
                if (!layout.IsFreeForDecor(x)) continue;
                int h = layout.HeightAt(x);

                bool canBigTree = !UnderUpperRoute(x) && x - lastTree > 9 &&
                                  layout.IsFreeForDecor(x - 1) && layout.IsFreeForDecor(x + 1) &&
                                  layout.HeightAt(x - 1) == h && layout.HeightAt(x + 1) == h;

                if (canBigTree && rng.NextDouble() < 0.35)
                {
                    bool big = rng.NextDouble() < 0.6;
                    int trunkLen = big ? 2 : 3;
                    decor.SetTile(new Vector3Int(x, h, 0), trunkBase);
                    for (int i = 1; i < trunkLen; i++) decor.SetTile(new Vector3Int(x, h + i, 0), trunk);
                    int top = h + trunkLen;
                    if (big)
                    {
                        for (int row = 0; row < 3; row++)
                            for (int col = 0; col < 3; col++)
                                decor.SetTile(new Vector3Int(x - 1 + col, top + 2 - row, 0), bigCanopy[row, col]);
                    }
                    else
                    {
                        decor.SetTile(new Vector3Int(x, top, 0), colBranch);
                        decor.SetTile(new Vector3Int(x, top + 1, 0), colMid);
                        decor.SetTile(new Vector3Int(x, top + 2, 0), colTop);
                    }
                    lastTree = x;
                    x += 1;
                    continue;
                }

                if (rng.NextDouble() < 0.3)
                {
                    decor.SetTile(new Vector3Int(x, h, 0), small[rng.Next(small.Count)]);
                }
            }

            // La decoración va detrás de todo lo jugable, delante del fondo con parallax.
            var r = decor.GetComponent<TilemapRenderer>();
            r.sortingLayerName = "Fondo";
            r.sortingOrder = 10;
        }

        // ---------------- Refugio (Punto B) ----------------
        public static void BuildRefuge(GameObject goal, ArtSet a)
        {
            void Part(string name, Sprite s, float x, float y)
            {
                var sr = AddSprite(goal, name, s, "Props", 0);
                sr.transform.localPosition = new Vector3(x, y, 0f);
            }
            Part("TechoIzq", F(24), -0.5f, 1.5f);
            Part("TechoDer", F(25), 0.5f, 1.5f);
            Part("PuertaIzq", T(130), -0.5f, 0.5f);
            Part("PuertaDer", T(150), 0.5f, 0.5f);

            // Bandera animada de meta.
            var flag = AddSprite(goal, "Bandera", T(111), "Props", 1);
            flag.transform.localPosition = new Vector3(1.6f, 0.5f, 0f);
            var fb = flag.gameObject.AddComponent<SpriteFlipbook>();
            fb.frames = new[] { T(111), T(112) };
            fb.framesPerSecond = 4f;

            var label = WorldText(goal.transform, "Texto_Refugio", "Refugio del Pudú", new Vector3(0f, 2.9f, 0f), 3.2f);
            label.color = new Color(1f, 0.93f, 0.7f);
        }

        // ---------------- Letreros ----------------
        public static void PlaceSign(Transform parent, Vector3 position, string text, ArtSet a)
        {
            var go = new GameObject("Letrero - " + text.Replace("\n", " "));
            go.transform.SetParent(parent);
            go.transform.position = position;
            var sr = AddSprite(go, "Poste", T(86), "Props", 0);
            sr.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            WorldText(go.transform, "Texto", text, new Vector3(0f, 2.1f, 0f), 2.6f);
        }

        static TextMeshPro WorldText(Transform parent, string name, string text, Vector3 localPos, float size)
        {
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
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(46, 28, 20, 255);
            t.rectTransform.sizeDelta = new Vector2(6f, 2f);
            t.sortingLayerID = SortingLayer.NameToID("Props");
            t.sortingOrder = 20;
            return t;
        }
    }
}
