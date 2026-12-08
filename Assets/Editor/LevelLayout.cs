using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public static partial class SenderoBuilder
{
    /// <summary>
    /// Diseño del nivel "Sendero del Pudú" (Punto A → Punto B), en unidades de tile (1 tile = 1 unidad).
    /// Zona 1: aprendizaje. Zona 2: bosque bifurcado (ruta alta / ruta baja). Zona 3: quebrada final.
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

        // Altura del suelo por columna (superficie en y = altura). 0 o menos = vacío (quebrada).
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

            // Muro de inicio (borde izquierdo del bosque).
            L.GroundRange(-14, -12, 16);

            // ---------------- ZONA 1: Claro de inicio (aprendizaje) ----------------
            L.GroundRange(-11, 24, 4);
            L.StartPosition = new Vector3(2.5f, 4.05f, 0);
            L.SignAt(5.5f, 4, "A / D  o  ← →\npara caminar");
            L.SignAt(12.5f, 4, "Espacio\npara saltar");
            L.Fruit(17.5f, 6.5f);

            L.GroundRange(25, 34, 5);          // pequeño escalón
            L.Spikes(29, 30);                  // primeras zarzamoras
            L.SignAt(26.5f, 5, "¡Cuidado!\nzarzamoras");

            L.GroundRange(35, 44, 4);
            L.Plat(37, 40, 5);                 // plataforma opcional con frutos (+2 sobre el suelo)
            L.Fruit(38.5f, 7.3f);
            L.Fruit(39.5f, 7.3f);
            L.Enemy(41.5f, 4, 3f, 2.5f);       // primer enemigo en patrulla

            // quebrada pequeña 45..47
            L.GroundRange(48, 63, 4);
            L.Fruit(51.5f, 6.5f);
            L.Checkpoints.Add((new Vector3(58.5f, 4, 0), "Fogata del Sendero"));

            // ---------------- ZONA 2: Bosque bifurcado ----------------
            L.GroundRange(64, 125, 3);
            L.SignAt(62.5f, 4, "↑ Ruta alta\n→ Ruta baja");

            // Ruta baja: más directa, con zarzamoras y enemigos.
            L.Spikes(72, 73);
            L.Spikes(90, 92);
            L.Spikes(110, 111);
            L.Enemy(81.5f, 3, 4f, 4f);
            L.Enemy(100.5f, 3, 4f, 4f);
            L.Enemy(118.5f, 3, 3f, 3f);

            // Ruta alta: plataformas de madera con frutos de maqui.
            L.Plat(65, 68, 4);
            L.Plat(71, 75, 6);   L.Fruit(73.5f, 8.3f);
            L.Plat(79, 84, 8);   L.Fruit(81.5f, 10.3f);
            L.Plat(88, 93, 8);   L.Fruit(89.5f, 10.3f); L.Fruit(91.5f, 10.3f);
            L.Plat(97, 101, 7);  L.Fruit(99.5f, 9.3f);
            L.Plat(105, 110, 8); L.Fruit(107.5f, 10.3f);
            L.Plat(114, 118, 7); L.Fruit(116.5f, 9.3f);
            L.Plat(121, 124, 5);

            // quebrada 126..128
            L.GroundRange(129, 140, 4);
            L.Checkpoints.Add((new Vector3(134.5f, 4, 0), "Tótem del Puente"));
            L.SignAt(138.5f, 4, "Quebrada:\nsube al puente");

            // ---------------- ZONA 3: Quebrada final ----------------
            // vacío 141..152 cruzado con una plataforma móvil
            L.MovingPlatforms.Add(new Mover { position = new Vector3(141, 4f - 12f / 18f, 0), travel = new Vector2(8, 0) });
            L.GroundRange(153, 170, 4);
            L.Spikes(160, 161);
            L.Fruit(165.5f, 6.5f);
            L.GroundRange(171, 200, 5);
            L.Enemy(181.5f, 5, 4f, 4f, guardian: true);
            L.GoalPosition = new Vector3(193.5f, 5, 0);

            // Muro final.
            L.GroundRange(201, 204, 16);

            L.CameraBounds = Rect.MinMaxRect(-11f, -3f, 201f, 24f);
            return L;
        }

        /// <summary>Pinta los Tilemaps según el diseño, eligiendo bordes de pasto y tierra automáticamente.</summary>
        public void Paint(Tilemap ground, Tilemap platforms, Tilemap hazards, Tilemap water, Tilemap decor, TileSet t, ArtSet a)
        {
            for (int x = MinX; x <= MaxX; x++)
            {
                int h = HeightAt(x);
                if (h == int.MinValue)
                {
                    // Quebrada: agua al fondo.
                    water.SetTile(new Vector3Int(x, -1, 0), t.waterTop);
                    for (int y = Bottom; y < -1; y++) water.SetTile(new Vector3Int(x, y, 0), t.water);
                    continue;
                }

                for (int y = Bottom; y < h; y++)
                {
                    bool leftOpen = HeightAt(x - 1) <= y;
                    bool rightOpen = HeightAt(x + 1) <= y;
                    TileBase tile;
                    if (y == h - 1)
                        tile = leftOpen && rightOpen ? t.grassSingle : leftOpen ? t.grassL : rightOpen ? t.grassR : t.grassM;
                    else
                        tile = leftOpen && !rightOpen ? t.dirtL : rightOpen && !leftOpen ? t.dirtR : t.dirtM;
                    ground.SetTile(new Vector3Int(x, y, 0), tile);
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
            KenneyArt.Decorate(this, decor, a);
        }

        /// <summary>True si la columna es suelo plano y libre (sin zarzamoras, letreros ni objetos importantes).</summary>
        public bool IsFreeForDecor(int x)
        {
            int h = HeightAt(x);
            if (h == int.MinValue || h >= 16) return false;
            if (HeightAt(x - 1) != h || HeightAt(x + 1) != h) return false;
            if (SpikeColumns.Contains(x) || SpikeColumns.Contains(x - 1) || SpikeColumns.Contains(x + 1)) return false;
            foreach (var s in Signs) if (Mathf.Abs(s.position.x - (x + 0.5f)) < 1.5f) return false;
            foreach (var (pos, _) in Checkpoints) if (Mathf.Abs(pos.x - (x + 0.5f)) < 2f) return false;
            if (Mathf.Abs(GoalPosition.x - (x + 0.5f)) < 3f) return false;
            return true;
        }
    }
}
