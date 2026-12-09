using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public static partial class SenderoBuilder
{
    /// <summary>
    /// Diseño del nivel "Sendero del Pudú" (Punto A → Punto B), en unidades de tile (1 tile = 1 unidad).
    /// Relieve orgánico en 3 zonas: claro y colina inicial, bosque bifurcado con dosel de árboles,
    /// y quebrada final con ascenso al refugio de la manada.
    /// </summary>
    class LevelLayout
    {
        public struct EnemySpawn { public Vector3 position; public float left, right; public bool guardian; }
        public struct Platform { public int x0, x1, row; }
        public struct Mover { public Vector3 position; public Vector2 travel; }
        public struct Sign { public Vector3 position; public string text; }

        public int Width = 200;
        public Vector3 StartPosition;
        public Vector3 GoalPosition;
        public Rect CameraBounds;
        public readonly List<(Vector3, string)> Checkpoints = new();
        public readonly List<EnemySpawn> Enemies = new();
        public readonly List<Vector3> Fruits = new();
        public readonly List<Mover> MovingPlatforms = new();
        public readonly List<Sign> Signs = new();
        public readonly List<Platform> Platforms = new();
        public readonly HashSet<int> SpikeColumns = new();

        // Altura del suelo por columna (superficie en y = altura). int.MinValue = vacío (quebrada con arroyo).
        public readonly Dictionary<int, int> Ground = new();
        public const int Bottom = -6;
        public const int MinX = -14, MaxX = 204;

        void GroundRange(int x0, int x1, int h) { for (int x = x0; x <= x1; x++) Ground[x] = h; }
        void Spikes(int x0, int x1) { for (int x = x0; x <= x1; x++) SpikeColumns.Add(x); }
        void Plat(int x0, int x1, int row) => Platforms.Add(new Platform { x0 = x0, x1 = x1, row = row });
        void Fruit(float x, float y) => Fruits.Add(new Vector3(x, y, 0));
        void Enemy(float x, int surface, float left, float right, bool guardian = false) =>
            Enemies.Add(new EnemySpawn { position = new Vector3(x, surface, 0), left = left, right = right, guardian = guardian });
        void SignAt(float x, int surface, string text) => Signs.Add(new Sign { position = new Vector3(x, surface, 0), text = text });

        public int HeightAt(int x) => Ground.TryGetValue(x, out int h) ? h : int.MinValue;

        public static LevelLayout Create()
        {
            var L = new LevelLayout();

            // Borde izquierdo del bosque.
            L.GroundRange(-14, -12, 16);

            // ---------------- ZONA 1: Claro de inicio y colina musgosa ----------------
            L.GroundRange(-11, 14, 4);
            L.StartPosition = new Vector3(2.5f, 4.05f, 0);
            L.SignAt(6.5f, 4, "A / D  o  ← →\npara caminar");
            L.SignAt(12.5f, 4, "Espacio\npara saltar");

            // Colina suave con arco de maqui que guía el primer salto.
            L.GroundRange(15, 22, 5);
            L.Fruit(15.5f, 6.6f);
            L.Fruit(17.5f, 7.1f);

            // Terraza alta con primeras zarzamoras y maqui marcando la parábola de salto.
            L.GroundRange(23, 32, 6);
            L.SignAt(25.5f, 6, "¡Cuidado!\nzarzamoras");
            L.Spikes(28, 29);
            L.Fruit(29.0f, 8.3f);

            // Hondonada sombreada: pasarela de madera con pilares + primer zorro patrullero abajo.
            L.GroundRange(33, 44, 4);
            L.Plat(35, 39, 5); // superficie de viga en y = 5.67 (+1.67 sobre el suelo)
            L.Fruit(37.5f, 7.2f);
            L.Enemy(40.5f, 4, 3.0f, 2.5f);

            // Primera quebrada con arroyo visible (x = 45..47) + maqui en arco de salto.
            L.Fruit(46.5f, 6.6f);

            // Ribera alta bajando hacia el Campamento 1 (Fogata del Sendero).
            L.GroundRange(48, 53, 5);
            L.GroundRange(54, 63, 4);
            L.Checkpoints.Add((new Vector3(58.5f, 4, 0), "Fogata del Sendero"));
            L.SignAt(62.2f, 4, "↑ Ruta alta\n→ Ruta baja");

            // ---------------- ZONA 2: Bosque bifurcado (dosel de árboles + sendero bajo) ----------------
            L.GroundRange(64, 83, 3);
            L.GroundRange(84, 98, 4);   // pequeña loma natural en medio del bosque
            L.GroundRange(99, 112, 3);
            L.GroundRange(113, 125, 4);

            // Ruta baja: más directa, con zarzamoras y zorros traviesos en patrulla.
            L.Spikes(72, 73);
            L.Spikes(90, 92);
            L.Spikes(109, 110);
            L.Enemy(79.5f, 3, 3.5f, 3.0f);
            L.Enemy(102.5f, 3, 3.0f, 4.0f);
            L.Enemy(118.5f, 4, 3.5f, 3.5f);

            // Ruta alta: pasarelas de madera sobre pilares entre el dosel de árboles, con arcos de maqui.
            L.Plat(65, 68, 5);
            L.Plat(71, 75, 7);   L.Fruit(73.5f, 9.0f);
            L.Plat(79, 84, 8);   L.Fruit(81.5f, 10.1f);
            L.Plat(88, 93, 8);   L.Fruit(90.0f, 10.2f); L.Fruit(92.0f, 10.2f);
            L.Plat(97, 101, 7);  L.Fruit(99.5f, 9.1f);
            L.Plat(105, 110, 8); L.Fruit(107.5f, 10.1f);
            L.Plat(114, 118, 7); L.Fruit(116.5f, 9.0f);
            L.Plat(121, 124, 5);

            // Segunda quebrada (x = 126..128).
            L.GroundRange(129, 140, 5);
            L.Checkpoints.Add((new Vector3(134.5f, 5, 0), "Tótem del Puente"));
            L.SignAt(138.2f, 5, "Quebrada:\nsube al puente");

            // ---------------- ZONA 3: Quebrada final y ascenso al Refugio ----------------
            // Vacío 141..152 con arroyo visible; la plataforma móvil parte separada de la ribera (sin incrustarse).
            L.MovingPlatforms.Add(new Mover
            {
                position = new Vector3(141.35f, 5f - 12f / 18f, 0),
                travel = new Vector2(8.2f, 0),
            });

            // Terraza de llegada + ascenso escalonado hacia el claro del refugio.
            L.GroundRange(153, 163, 5);
            L.Spikes(158, 159);
            L.Fruit(159.0f, 7.4f);

            L.GroundRange(164, 172, 6);
            L.Fruit(167.5f, 8.2f);

            L.GroundRange(173, 200, 7);
            L.Enemy(181.5f, 7, 4.0f, 4.0f, guardian: true); // Puercoespín guardián
            L.GoalPosition = new Vector3(192.5f, 7, 0);

            // Borde derecho del bosque (fuera del encuadre de cámara).
            L.GroundRange(201, 204, 16);

            // Encuadre más alto para reducir el bloque de tierra y lucir el bosque húmedo y las montañas.
            L.CameraBounds = Rect.MinMaxRect(-11f, 1.0f, 199.0f, 24f);
            return L;
        }

        /// <summary>Pinta los Tilemaps con variación natural de tierra, oscurecimiento profundo y arroyos visibles.</summary>
        public void Paint(Tilemap ground, Tilemap platforms, Tilemap hazards, Tilemap water, Tilemap decor, Tilemap supports, Transform worldParent, TileSet t, ArtSet a)
        {
            TileBase[] dirtVariants = { t.dirtM, t.dirtM, t.dirtAlt1, t.dirtAlt2, t.dirtAlt3 };

            for (int x = MinX; x <= MaxX; x++)
            {
                int h = HeightAt(x);
                if (h == int.MinValue)
                {
                    // Arroyo cristalino visible en las quebradas (superficie en y = 2).
                    water.SetTile(new Vector3Int(x, 2, 0), t.waterTop);
                    for (int y = Bottom; y < 2; y++) water.SetTile(new Vector3Int(x, y, 0), t.water);
                    continue;
                }

                for (int y = Bottom; y < h; y++)
                {
                    bool leftOpen = HeightAt(x - 1) <= y;
                    bool rightOpen = HeightAt(x + 1) <= y;
                    TileBase tile;
                    if (y == h - 1)
                    {
                        tile = leftOpen && rightOpen ? t.grassSingle : leftOpen ? t.grassL : rightOpen ? t.grassR : t.grassM;
                    }
                    else if (leftOpen && !rightOpen)
                    {
                        tile = t.dirtL;
                    }
                    else if (rightOpen && !leftOpen)
                    {
                        tile = t.dirtR;
                    }
                    else
                    {
                        // Mezcla determinista de texturas de tierra para eliminar el patrón repetitivo.
                        int hash = Mathf.Abs((x * 73856093) ^ (y * 19349663));
                        tile = dirtVariants[hash % dirtVariants.Length];
                    }

                    var cell = new Vector3Int(x, y, 0);
                    ground.SetTile(cell, tile);

                    // Oscurecimiento suave según profundidad + ligera variación orgánica por celda.
                    int depth = (h - 1) - y;
                    if (depth >= 1)
                    {
                        int hcell = Mathf.Abs((x * 73856093) ^ (y * 19349663));
                        float grain = 0.96f + (hcell % 9) * 0.008f; // 0.96..1.024
                        float shade = (depth >= 2 ? Mathf.Lerp(0.92f, 0.62f, Mathf.Clamp01((depth - 1) / 6f)) : 1f) * grain;
                        ground.SetTileFlags(cell, TileFlags.None);
                        ground.SetColor(cell, new Color(shade, shade * 0.97f, shade * 0.95f, 1f));
                    }
                }

                if (SpikeColumns.Contains(x)) hazards.SetTile(new Vector3Int(x, h, 0), t.spikes);
            }

            foreach (var p in Platforms)
            {
                for (int x = p.x0; x <= p.x1; x++)
                {
                    var tile = x == p.x0 ? t.plankL : x == p.x1 ? t.plankR : t.plankM;
                    platforms.SetTile(new Vector3Int(x, p.row, 0), tile);
                }
            }

            Debug.Log($"[Sendero] Paint: grassM={(t.grassM != null ? t.grassM.name : "NULL")} suelo={ground.GetUsedTilesCount()} plataformas={platforms.GetUsedTilesCount()} agua={water.GetUsedTilesCount()}");
            KenneyArt.Decorate(this, decor, supports, worldParent, a);
        }

        /// <summary>True si la columna es suelo plano libre (sin zarzamoras, letreros, enemigos ni hitos).</summary>
        public bool IsFreeForDecor(int x)
        {
            int h = HeightAt(x);
            if (h == int.MinValue || h >= 15) return false;
            if (HeightAt(x - 1) != h || HeightAt(x + 1) != h) return false;
            if (SpikeColumns.Contains(x) || SpikeColumns.Contains(x - 1) || SpikeColumns.Contains(x + 1)) return false;
            foreach (var s in Signs) if (Mathf.Abs(s.position.x - (x + 0.5f)) < 1.5f) return false;
            foreach (var (pos, _) in Checkpoints) if (Mathf.Abs(pos.x - (x + 0.5f)) < 2.2f) return false;
            foreach (var e in Enemies) if (Mathf.Abs(e.position.x - (x + 0.5f)) < 1.4f) return false;
            if (Mathf.Abs(GoalPosition.x - (x + 0.5f)) < 4.0f) return false;
            return true;
        }
    }
}
