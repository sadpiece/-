using System;
using System.Collections.Generic;
using DiploMna;
using Godot;

namespace DiploMna.GodotApp
{
    public partial class MapRenderer : Node2D
    {
        public const int TileSize = 16;

        public bool ShowOverlay { get; private set; } = true;
        public bool ShowGrid { get; private set; } = false;

        private Sprite2D _terrainSprite;
        private Image _terrainImage;
        private ImageTexture _terrainTexture;

        private OverlayDrawNode _overlayNode;
        private BuildingsDrawNode _buildingsNode;

        private readonly Dictionary<(TileType, Season), Image> _tileCache = new();
        private TileType[,] _lastTypes;
        private Season _lastSeason = (Season)(-1);
        private bool _forceFullTerrainRedraw = true;

        private Simulation _lastSimulation;
        private float _currentZoom = 1.0f;

        private int _mapWidth;
        private int _mapHeight;

        public override void _Ready()
        {
            _mapWidth = GameConfig.MapWidth;
            _mapHeight = GameConfig.MapHeight;
            _lastTypes = new TileType[_mapWidth, _mapHeight];

            _terrainImage = Image.CreateEmpty(_mapWidth * TileSize, _mapHeight * TileSize, false, Image.Format.Rgba8);
            _terrainTexture = ImageTexture.CreateFromImage(_terrainImage);

            _terrainSprite = new Sprite2D
            {
                Name = "TerrainSprite",
                Texture = _terrainTexture,
                Centered = false,
                TextureFilter = TextureFilterEnum.Nearest,
                Scale = Vector2.One
            };
            AddChild(_terrainSprite);

            _overlayNode = new OverlayDrawNode { Name = "ZoneOverlayLayer" };
            _overlayNode.Initialize(this);
            AddChild(_overlayNode);

            _buildingsNode = new BuildingsDrawNode { Name = "BuildingsLayer" };
            _buildingsNode.Initialize(this);
            AddChild(_buildingsNode);
        }

        public void SetOverlayVisible(bool visible)
        {
            ShowOverlay = visible;
            _overlayNode?.QueueRedraw();
        }

        public void SetGridVisible(bool visible)
        {
            ShowGrid = visible;
            _overlayNode?.QueueRedraw();
        }

        public void SetCameraZoom(float zoom)
        {
            if (Mathf.Abs(_currentZoom - zoom) > 0.001f)
            {
                _currentZoom = zoom;
                _overlayNode?.QueueRedraw();
                _buildingsNode?.QueueRedraw();
            }
        }

        public Vector2 GetTileWorldCenter(int tileX, int tileY)
        {
            return new Vector2((tileX + 0.5f) * TileSize, (tileY + 0.5f) * TileSize);
        }

        public void UpdateAll(Simulation simulation)
        {
            if (_terrainImage == null || simulation == null)
            {
                return;
            }

            _lastSimulation = simulation;
            UpdateTerrain(simulation.World);
            _overlayNode?.QueueRedraw();
            _buildingsNode?.QueueRedraw();
        }

        public bool TryGetTileInfo(Vector2 worldPos, out int x, out int y, out string description)
        {
            x = -1;
            y = -1;
            description = string.Empty;

            if (_lastSimulation == null)
            {
                return false;
            }

            int tx = Mathf.FloorToInt(worldPos.X / TileSize);
            int ty = Mathf.FloorToInt(worldPos.Y / TileSize);
            World world = _lastSimulation.World;

            if (!world.IsValidPosition(tx, ty))
            {
                return false;
            }

            x = tx;
            y = ty;
            Tile tile = world.Map[tx, ty];
            string info = $"({tx}, {ty}) | {tile.Type} | {tile.Zone}";

            foreach (Settlement city in _lastSimulation.Settlements)
            {
                if (city.CenterX == tx && city.CenterY == ty)
                {
                    info += $" | Ратуша (Pop: {city.Demographics.TotalPopulation})";
                    description = info;
                    return true;
                }

                foreach (BuildingInstance b in city.Planner.Buildings)
                {
                    if (tx >= b.X && tx < b.X + b.Width && ty >= b.Y && ty < b.Y + b.Height)
                    {
                        string status = !b.IsConstructed
                            ? $"Буд. {b.BuildProgressTicks}/{b.RequiredBuildTicks}"
                            : b.IsUpgrading
                                ? $"Апгр. {b.UpgradeProgressTicks}/{b.RequiredUpgradeTicks}"
                                : "Готово";
                        info += $" | {b.Type} {b.Width}×{b.Height} Lv.{b.Level} [{status}]";
                        description = info;
                        return true;
                    }
                }
            }

            description = info;
            return true;
        }

        private void UpdateTerrain(World world)
        {
            Season season = world.CurrentSeason;
            bool seasonChanged = season != _lastSeason || _forceFullTerrainRedraw;
            bool anyChanged = false;
            Rect2I fullTileRect = new Rect2I(0, 0, TileSize, TileSize);

            for (int y = 0; y < _mapHeight; y++)
            {
                for (int x = 0; x < _mapWidth; x++)
                {
                    TileType type = world.Map[x, y].Type;
                    if (!seasonChanged && _lastTypes[x, y] == type)
                    {
                        continue;
                    }

                    Image tileImg = GetOrBuildTileImage(type, season);
                    _terrainImage.BlitRect(tileImg, fullTileRect, new Vector2I(x * TileSize, y * TileSize));
                    _lastTypes[x, y] = type;
                    anyChanged = true;
                }
            }

            if (anyChanged)
            {
                _terrainTexture.Update(_terrainImage);
            }

            _lastSeason = season;
            _forceFullTerrainRedraw = false;
        }

        private Image GetOrBuildTileImage(TileType type, Season season)
        {
            var key = (type, season);
            if (_tileCache.TryGetValue(key, out Image cached))
            {
                return cached;
            }

            Image img = BuildTileImage(type, season);
            _tileCache[key] = img;
            return img;
        }

        private static Image BuildTileImage(TileType type, Season season)
        {
            Image img = Image.CreateEmpty(TileSize, TileSize, false, Image.Format.Rgba8);

            Color grassBg = GetGrassBaseColor(season);
            Color grassSpeck = grassBg.Darkened(0.08f);
            Color grassLight = grassBg.Lightened(0.07f);

            switch (type)
            {
                case TileType.Grass:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawGrassTufts(img, grassSpeck, grassLight);
                    break;

                case TileType.Water:
                    Color waterBase = season == Season.Winter
                        ? new Color(0.18f, 0.42f, 0.72f)
                        : new Color(0.14f, 0.38f, 0.74f);
                    Color waveLight = waterBase.Lightened(0.22f);
                    Color waveDark = waterBase.Darkened(0.12f);
                    FillRect(img, 0, 0, TileSize, TileSize, waterBase);
                    DrawHLine(img, 2, 7, 4, waveLight);
                    DrawHLine(img, 9, 13, 8, waveLight);
                    DrawHLine(img, 3, 9, 12, waveLight);
                    DrawHLine(img, 4, 8, 5, waveDark);
                    DrawHLine(img, 6, 11, 13, waveDark);
                    break;

                case TileType.Mountain:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawMountainTile(img, season);
                    break;

                case TileType.TreeBig:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawDeciduousTree(img, season, radius: 5, centerY: 6, trunkHeight: 5);
                    break;

                case TileType.TreeMedium:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawDeciduousTree(img, season, radius: 4, centerY: 7, trunkHeight: 4);
                    break;

                case TileType.Sapling:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawSapling(img, season);
                    break;

                case TileType.TreeBare:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawBareTree(img);
                    break;

                case TileType.PineBig:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawPineTree(img, season, heightScale: 3);
                    break;

                case TileType.PineMedium:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawPineTree(img, season, heightScale: 2);
                    break;

                case TileType.PineSapling:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawPineTree(img, season, heightScale: 1);
                    break;

                case TileType.BerryBush:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawBerryBush(img, season, hasBerries: true);
                    break;

                case TileType.BerryBushEmpty:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawBerryBush(img, season, hasBerries: false);
                    break;

                case TileType.CityHall:
                    FillRect(img, 0, 0, TileSize, TileSize, new Color(0.55f, 0.50f, 0.42f));
                    DrawCityHall(img);
                    break;

                case TileType.Ruins:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg.Lerp(new Color(0.36f, 0.34f, 0.32f), 0.55f));
                    DrawRuins(img);
                    break;

                case TileType.Outpost:
                    FillRect(img, 0, 0, TileSize, TileSize, grassBg);
                    DrawOutpost(img);
                    break;

                case TileType.FarmEmpty:
                    DrawFarmTile(img, season, FarmVisualState.Empty);
                    break;

                case TileType.FarmSeeded:
                    DrawFarmTile(img, season, FarmVisualState.Seeded);
                    break;

                case TileType.FarmReady:
                    DrawFarmTile(img, season, FarmVisualState.Ready);
                    break;

                case TileType.FarmDead:
                    DrawFarmTile(img, season, FarmVisualState.Dead);
                    break;

                case TileType.Fire:
                    FillRect(img, 0, 0, TileSize, TileSize, new Color(0.24f, 0.16f, 0.12f));
                    DrawFire(img);
                    break;

                case TileType.BurntGround:
                    FillRect(img, 0, 0, TileSize, TileSize, new Color(0.22f, 0.20f, 0.19f));
                    DrawGrassTufts(img, new Color(0.14f, 0.13f, 0.12f), new Color(0.34f, 0.26f, 0.22f));
                    break;

                case TileType.Building:
                    FillRect(img, 0, 0, TileSize, TileSize, new Color(0.52f, 0.40f, 0.26f));
                    FillRect(img, 2, 2, 12, 12, new Color(0.62f, 0.48f, 0.30f));
                    break;

                case TileType.Sawmill:
                    DrawCleanBuildingPad(img, new Color(0.54f, 0.36f, 0.20f));
                    break;

                case TileType.Mine:
                    DrawCleanBuildingPad(img, new Color(0.46f, 0.50f, 0.56f));
                    break;

                case TileType.Warehouse:
                    DrawCleanBuildingPad(img, new Color(0.24f, 0.52f, 0.58f));
                    break;

                case TileType.Wall:
                    DrawCleanBuildingPad(img, new Color(0.68f, 0.68f, 0.72f));
                    break;

                case TileType.Fort:
                    DrawCleanBuildingPad(img, new Color(0.58f, 0.24f, 0.26f));
                    break;

                default:
                    FillRect(img, 0, 0, TileSize, TileSize, new Color(0.45f, 0.45f, 0.45f));
                    break;
            }

            return img;
        }

        private enum FarmVisualState
        {
            Empty,
            Seeded,
            Ready,
            Dead
        }

        private static Color GetGrassBaseColor(Season season)
        {
            return season switch
            {
                Season.Spring => new Color(0.35f, 0.55f, 0.29f),
                Season.Autumn => new Color(0.50f, 0.48f, 0.26f),
                Season.Winter => new Color(0.76f, 0.83f, 0.88f),
                _ => new Color(0.30f, 0.48f, 0.26f)
            };
        }

        private static void DrawGrassTufts(Image img, Color dark, Color light)
        {
            img.SetPixel(3, 4, dark);
            img.SetPixel(4, 4, light);
            img.SetPixel(11, 6, dark);
            img.SetPixel(12, 5, light);
            img.SetPixel(6, 12, dark);
            img.SetPixel(7, 11, light);
            img.SetPixel(13, 13, dark);
        }

        private static void DrawMountainTile(Image img, Season season)
        {
            Color rockDark = new Color(0.32f, 0.32f, 0.36f);
            Color rockMid = new Color(0.48f, 0.48f, 0.52f);
            Color peakSnow = season == Season.Winter
                ? new Color(0.95f, 0.97f, 1.0f)
                : new Color(0.84f, 0.86f, 0.90f);

            for (int y = 2; y <= 14; y++)
            {
                int halfWidth = (y - 1) / 2;
                int left = Math.Max(1, 7 - halfWidth);
                int right = Math.Min(14, 8 + halfWidth);
                for (int x = left; x <= right; x++)
                {
                    Color c;
                    if (y <= 5)
                    {
                        c = peakSnow;
                    }
                    else if (x <= 7)
                    {
                        c = rockMid;
                    }
                    else
                    {
                        c = rockDark;
                    }
                    img.SetPixel(x, y, c);
                }
            }
        }

        private static void DrawDeciduousTree(Image img, Season season, int radius, int centerY, int trunkHeight)
        {
            Color trunk = new Color(0.34f, 0.22f, 0.14f);
            Color canopy = season switch
            {
                Season.Autumn => new Color(0.76f, 0.46f, 0.16f),
                Season.Winter => new Color(0.34f, 0.42f, 0.40f),
                Season.Spring => new Color(0.22f, 0.52f, 0.24f),
                _ => new Color(0.16f, 0.42f, 0.18f)
            };
            Color canopyDark = canopy.Darkened(0.26f);
            Color canopyLight = season == Season.Winter
                ? new Color(0.88f, 0.93f, 0.97f)
                : canopy.Lightened(0.20f);

            int trunkTop = Math.Clamp(centerY + radius - 1, 2, 13);
            int trunkBottom = Math.Min(14, trunkTop + trunkHeight);
            FillRect(img, 7, trunkTop, 2, trunkBottom - trunkTop + 1, trunk);

            int rSq = radius * radius;
            for (int y = centerY - radius; y <= centerY + radius; y++)
            {
                for (int x = 8 - radius; x <= 8 + radius; x++)
                {
                    if (x < 0 || x >= TileSize || y < 0 || y >= TileSize)
                    {
                        continue;
                    }

                    int dx = x - 7;
                    int dy = y - centerY;
                    if (dx * dx + dy * dy <= rSq)
                    {
                        Color c = canopy;
                        if (dy >= 2 || dx >= radius - 1)
                        {
                            c = canopyDark;
                        }
                        else if (dy <= -radius + 1)
                        {
                            c = canopyLight;
                        }
                        img.SetPixel(x, y, c);
                    }
                }
            }
        }

        private static void DrawSapling(Image img, Season season)
        {
            Color stem = new Color(0.34f, 0.24f, 0.14f);
            Color leaf = season == Season.Autumn
                ? new Color(0.76f, 0.54f, 0.20f)
                : season == Season.Winter
                    ? new Color(0.68f, 0.78f, 0.80f)
                    : new Color(0.28f, 0.62f, 0.26f);

            FillRect(img, 7, 9, 2, 5, stem);
            FillRect(img, 5, 7, 3, 2, leaf);
            FillRect(img, 8, 6, 3, 2, leaf);
            img.SetPixel(7, 6, leaf.Lightened(0.2f));
        }

        private static void DrawBareTree(Image img)
        {
            Color bark = new Color(0.36f, 0.29f, 0.24f);
            FillRect(img, 7, 7, 2, 7, bark);
            img.SetPixel(6, 6, bark);
            img.SetPixel(5, 5, bark);
            img.SetPixel(9, 6, bark);
            img.SetPixel(10, 5, bark);
            img.SetPixel(7, 5, bark);
            img.SetPixel(8, 4, bark);
        }

        private static void DrawPineTree(Image img, Season season, int heightScale)
        {
            Color trunk = new Color(0.30f, 0.20f, 0.12f);
            Color pine = new Color(0.10f, 0.30f, 0.20f);
            Color pineDark = pine.Darkened(0.22f);
            Color snow = new Color(0.90f, 0.94f, 0.98f);

            FillRect(img, 7, 12, 2, 3, trunk);

            int tiers = Math.Clamp(heightScale, 1, 3);
            for (int t = 0; t < tiers; t++)
            {
                int topY = 12 - tiers * 3 + t * 2;
                int halfW = 1 + t;
                for (int row = 0; row < 4; row++)
                {
                    int y = topY + row;
                    if (y < 1 || y > 12)
                    {
                        continue;
                    }

                    int w = Math.Min(6, halfW + row / 2);
                    for (int x = 7 - w; x <= 8 + w; x++)
                    {
                        if (x < 1 || x >= TileSize - 1)
                        {
                            continue;
                        }

                        Color c = (season == Season.Winter && row == 0)
                            ? snow
                            : (x > 8 ? pineDark : pine);
                        img.SetPixel(x, y, c);
                    }
                }
            }
        }

        private static void DrawBerryBush(Image img, Season season, bool hasBerries)
        {
            Color bush = season == Season.Winter
                ? new Color(0.34f, 0.42f, 0.38f)
                : new Color(0.20f, 0.46f, 0.22f);
            Color bushDark = bush.Darkened(0.25f);
            Color berry = new Color(0.88f, 0.16f, 0.28f);

            FillRect(img, 4, 8, 8, 5, bush);
            FillRect(img, 5, 7, 6, 1, bush);
            DrawHLine(img, 4, 11, 12, bushDark);

            if (hasBerries)
            {
                img.SetPixel(5, 9, berry);
                img.SetPixel(8, 8, berry);
                img.SetPixel(10, 10, berry);
                img.SetPixel(6, 11, berry);
            }
        }

        private static void DrawCityHall(Image img)
        {
            Color wall = new Color(0.88f, 0.84f, 0.74f);
            Color roof = new Color(0.76f, 0.24f, 0.18f);
            Color roofLight = roof.Lightened(0.18f);
            Color door = new Color(0.30f, 0.20f, 0.12f);
            Color flag = new Color(1.0f, 0.88f, 0.20f);

            FillRect(img, 2, 7, 12, 7, wall);
            FillRect(img, 6, 10, 4, 4, door);
            FillRect(img, 1, 5, 14, 3, roof);
            FillRect(img, 4, 3, 8, 2, roofLight);
            FillRect(img, 7, 1, 2, 3, wall);
            FillRect(img, 8, 1, 3, 2, flag);
        }

        private static void DrawRuins(Image img)
        {
            Color stone = new Color(0.56f, 0.54f, 0.52f);
            Color stoneDark = new Color(0.32f, 0.30f, 0.30f);

            FillRect(img, 2, 6, 3, 7, stone);
            FillRect(img, 3, 5, 2, 1, stoneDark);
            FillRect(img, 9, 8, 4, 5, stone);
            FillRect(img, 10, 7, 2, 1, stoneDark);
            FillRect(img, 5, 11, 3, 2, stoneDark);
        }

        private static void DrawOutpost(Image img)
        {
            Color stone = new Color(0.68f, 0.68f, 0.72f);
            Color banner = new Color(0.20f, 0.86f, 0.90f);
            FillRect(img, 5, 6, 6, 8, stone);
            FillRect(img, 4, 4, 8, 2, stone.Lightened(0.15f));
            FillRect(img, 7, 1, 1, 4, new Color(0.35f, 0.25f, 0.15f));
            FillRect(img, 8, 1, 4, 2, banner);
        }

        private static void DrawFarmTile(Image img, Season season, FarmVisualState state)
        {
            Color soil;
            Color furrow;
            switch (state)
            {
                case FarmVisualState.Seeded:
                    soil = new Color(0.42f, 0.32f, 0.18f);
                    furrow = new Color(0.36f, 0.56f, 0.22f);
                    break;
                case FarmVisualState.Ready:
                    soil = new Color(0.52f, 0.40f, 0.16f);
                    furrow = new Color(0.90f, 0.74f, 0.20f);
                    break;
                case FarmVisualState.Dead:
                    soil = new Color(0.34f, 0.30f, 0.26f);
                    furrow = new Color(0.46f, 0.40f, 0.34f);
                    break;
                default:
                    soil = season == Season.Winter
                        ? new Color(0.62f, 0.68f, 0.74f)
                        : new Color(0.46f, 0.34f, 0.18f);
                    furrow = season == Season.Winter
                        ? new Color(0.76f, 0.82f, 0.88f)
                        : new Color(0.34f, 0.24f, 0.12f);
                    break;
            }

            FillRect(img, 0, 0, TileSize, TileSize, soil);
            for (int y = 2; y < TileSize; y += 3)
            {
                DrawHLine(img, 1, TileSize - 2, y, furrow);
            }
        }

        private static void DrawFire(Image img)
        {
            Color outer = new Color(0.95f, 0.26f, 0.08f);
            Color inner = new Color(1.0f, 0.82f, 0.18f);
            FillRect(img, 5, 7, 6, 6, outer);
            FillRect(img, 6, 4, 4, 4, outer);
            img.SetPixel(7, 3, outer);
            FillRect(img, 6, 8, 4, 4, inner);
            img.SetPixel(7, 7, inner);
        }

        private static void DrawCleanBuildingPad(Image img, Color baseColor)
        {
            Color inner = baseColor.Lightened(0.08f);
            Color edge = baseColor.Darkened(0.20f);
            FillRect(img, 0, 0, TileSize, TileSize, edge);
            FillRect(img, 1, 1, TileSize - 2, TileSize - 2, baseColor);
            FillRect(img, 2, 2, TileSize - 4, TileSize - 4, inner);
        }

        private static void FillRect(Image img, int x0, int y0, int w, int h, Color color)
        {
            int maxX = Math.Min(TileSize, x0 + w);
            int maxY = Math.Min(TileSize, y0 + h);
            for (int y = Math.Max(0, y0); y < maxY; y++)
            {
                for (int x = Math.Max(0, x0); x < maxX; x++)
                {
                    img.SetPixel(x, y, color);
                }
            }
        }

        private static void DrawHLine(Image img, int x0, int x1, int y, Color color)
        {
            if (y < 0 || y >= TileSize)
            {
                return;
            }

            int start = Math.Max(0, x0);
            int end = Math.Min(TileSize - 1, x1);
            for (int x = start; x <= end; x++)
            {
                img.SetPixel(x, y, color);
            }
        }

        internal Simulation CurrentSimulation => _lastSimulation;
        internal float CurrentZoom => _currentZoom;
        internal int MapWidth => _mapWidth;
        internal int MapHeight => _mapHeight;
    }

    public partial class OverlayDrawNode : Node2D
    {
        private MapRenderer _owner;

        public void Initialize(MapRenderer owner)
        {
            _owner = owner;
        }

        public override void _Draw()
        {
            if (_owner?.CurrentSimulation == null)
            {
                return;
            }

            World world = _owner.CurrentSimulation.World;
            float ts = MapRenderer.TileSize;
            float invZoom = 1f / Math.Max(0.25f, _owner.CurrentZoom);

            if (_owner.ShowGrid && _owner.CurrentZoom >= 0.75f)
            {
                Color gridColor = new Color(0f, 0f, 0f, 0.22f);
                float gridW = Mathf.Clamp(invZoom, 0.5f, 1.5f);
                float totalW = _owner.MapWidth * ts;
                float totalH = _owner.MapHeight * ts;

                for (int x = 0; x <= _owner.MapWidth; x++)
                {
                    float px = x * ts;
                    DrawLine(new Vector2(px, 0f), new Vector2(px, totalH), gridColor, gridW);
                }

                for (int y = 0; y <= _owner.MapHeight; y++)
                {
                    float py = y * ts;
                    DrawLine(new Vector2(0f, py), new Vector2(totalW, py), gridColor, gridW);
                }
            }

            if (!_owner.ShowOverlay)
            {
                return;
            }

            Color cityBorder = new Color(0.28f, 0.78f, 1.00f, 0.92f);
            Color countryBorder = new Color(0.95f, 0.80f, 0.34f, 0.72f);
            float cityLineW = Mathf.Clamp(2.2f * invZoom, 1.4f, 3.5f);
            float countryLineW = Mathf.Clamp(1.4f * invZoom, 1.0f, 2.5f);

            for (int y = 0; y < _owner.MapHeight; y++)
            {
                for (int x = 0; x < _owner.MapWidth; x++)
                {
                    ZoneType zone = world.Map[x, y].Zone;
                    if (zone == ZoneType.Wilderness)
                    {
                        continue;
                    }

                    Color col = zone == ZoneType.City ? cityBorder : countryBorder;
                    float lw = zone == ZoneType.City ? cityLineW : countryLineW;
                    float x0 = x * ts;
                    float y0 = y * ts;
                    float x1 = x0 + ts;
                    float y1 = y0 + ts;

                    if (y == 0 || world.Map[x, y - 1].Zone != zone)
                    {
                        DrawLine(new Vector2(x0, y0), new Vector2(x1, y0), col, lw);
                    }
                    if (y == _owner.MapHeight - 1 || world.Map[x, y + 1].Zone != zone)
                    {
                        DrawLine(new Vector2(x0, y1), new Vector2(x1, y1), col, lw);
                    }
                    if (x == 0 || world.Map[x - 1, y].Zone != zone)
                    {
                        DrawLine(new Vector2(x0, y0), new Vector2(x0, y1), col, lw);
                    }
                    if (x == _owner.MapWidth - 1 || world.Map[x + 1, y].Zone != zone)
                    {
                        DrawLine(new Vector2(x1, y0), new Vector2(x1, y1), col, lw);
                    }
                }
            }
        }
    }

    public partial class BuildingsDrawNode : Node2D
    {
        private MapRenderer _owner;

        public void Initialize(MapRenderer owner)
        {
            _owner = owner;
        }

        public override void _Draw()
        {
            if (_owner?.CurrentSimulation == null)
            {
                return;
            }

            float ts = MapRenderer.TileSize;
            float invZoom = 1f / Math.Max(0.25f, _owner.CurrentZoom);
            Font font = ThemeDB.FallbackFont;
            bool showLabels = _owner.CurrentZoom >= 0.70f;

            foreach (Settlement city in _owner.CurrentSimulation.Settlements)
            {
                foreach (BuildingInstance b in city.Planner.Buildings)
                {
                    Rect2 rect = new Rect2(b.X * ts, b.Y * ts, b.Width * ts, b.Height * ts);

                        if (b.IsConstructed)
                        {
                            Color border = b.IsUpgrading
                                ? new Color(0.28f, 0.80f, 1.00f, 0.95f)
                                : GetBuildingBorderColor(b.Type);
                            DrawRect(rect, border, filled: false, width: Mathf.Clamp((b.IsUpgrading ? 2.1f : 1.6f) * invZoom, 1.0f, 3.0f));

                            if (b.IsUpgrading)
                            {
                                float ratio = b.RequiredUpgradeTicks > 0
                                    ? Mathf.Clamp((float)b.UpgradeProgressTicks / b.RequiredUpgradeTicks, 0f, 1f)
                                    : 1f;
                                float barH = Math.Max(3f, ts * 0.20f);
                                float pad = 2f;
                                Rect2 barBg = new Rect2(rect.Position.X + pad, rect.End.Y - barH - pad, rect.Size.X - pad * 2f, barH);
                                Rect2 barFill = new Rect2(barBg.Position.X, barBg.Position.Y, barBg.Size.X * ratio, barBg.Size.Y);
                                DrawRect(barBg, new Color(0.06f, 0.10f, 0.14f, 0.85f), filled: true);
                                DrawRect(barFill, new Color(0.28f, 0.84f, 1.00f, 0.98f), filled: true);
                            }
                        }
                        else
                        {
                            DrawRect(rect, new Color(1.00f, 0.62f, 0.14f, 0.22f), filled: true);
                            DrawRect(rect, new Color(1.00f, 0.72f, 0.18f, 0.95f), filled: false, width: Mathf.Clamp(2.2f * invZoom, 1.4f, 3.2f));

                            float ratio = b.RequiredBuildTicks > 0
                                ? Mathf.Clamp((float)b.BuildProgressTicks / b.RequiredBuildTicks, 0f, 1f)
                                : 1f;
                            float barH = Math.Max(3f, ts * 0.20f);
                            float pad = 2f;
                            Rect2 barBg = new Rect2(rect.Position.X + pad, rect.End.Y - barH - pad, rect.Size.X - pad * 2f, barH);
                            Rect2 barFill = new Rect2(barBg.Position.X, barBg.Position.Y, barBg.Size.X * ratio, barBg.Size.Y);
                            DrawRect(barBg, new Color(0.08f, 0.08f, 0.10f, 0.85f), filled: true);
                            DrawRect(barFill, new Color(1.00f, 0.82f, 0.22f, 0.98f), filled: true);
                        }

                        if (showLabels)
                        {
                            string badge = b.Level > 1 ? $"{GetBuildingBadge(b.Type)}{b.Level}" : GetBuildingBadge(b.Type);
                            int fontSize = b.Width >= 2 ? 12 : 10;
                            DrawCenteredBadge(font, rect, badge, fontSize);
                        }
                }

                if (showLabels)
                {
                    Rect2 chRect = new Rect2(city.CenterX * ts, city.CenterY * ts, ts, ts);
                    DrawRect(chRect, new Color(1.00f, 0.92f, 0.30f, 0.95f), filled: false, width: Mathf.Clamp(1.8f * invZoom, 1.0f, 2.8f));
                    DrawCenteredBadge(font, chRect, "CH", 9);
                }
            }
        }

        private void DrawCenteredBadge(Font font, Rect2 rect, string text, int fontSize)
        {
            Vector2 textSize = font.GetStringSize(text, HorizontalAlignment.Center, -1, fontSize);
            Vector2 baseline = new Vector2(
                rect.Position.X + (rect.Size.X - textSize.X) * 0.5f,
                rect.Position.Y + (rect.Size.Y + textSize.Y * 0.55f) * 0.5f
            );

            DrawStringOutline(font, baseline, text, HorizontalAlignment.Left, -1, fontSize, 3, new Color(0.05f, 0.06f, 0.08f, 0.92f));
            DrawString(font, baseline, text, HorizontalAlignment.Left, -1, fontSize, new Color(0.98f, 0.98f, 0.96f, 0.98f));
        }

        private static Color GetBuildingBorderColor(BuildingType type)
        {
            return type switch
            {
                BuildingType.Farm => new Color(0.90f, 0.78f, 0.24f, 0.90f),
                BuildingType.Sawmill => new Color(0.92f, 0.62f, 0.28f, 0.90f),
                BuildingType.Mine => new Color(0.84f, 0.88f, 0.96f, 0.90f),
                BuildingType.Warehouse => new Color(0.32f, 0.92f, 0.96f, 0.90f),
                BuildingType.Wall => new Color(0.94f, 0.94f, 0.96f, 0.90f),
                BuildingType.Fort => new Color(0.96f, 0.34f, 0.34f, 0.90f),
                _ => new Color(1.00f, 0.90f, 0.40f, 0.90f)
            };
        }

        private static string GetBuildingBadge(BuildingType type)
        {
            return type switch
            {
                BuildingType.CityHall => "CH",
                BuildingType.Farm => "F",
                BuildingType.Sawmill => "S",
                BuildingType.Mine => "M",
                BuildingType.Warehouse => "H",
                BuildingType.Wall => "W",
                BuildingType.Fort => "Ft",
                _ => "?"
            };
        }
    }
}
