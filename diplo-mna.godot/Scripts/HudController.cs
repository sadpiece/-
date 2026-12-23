using System;
using System.Collections.Generic;
using System.Text;
using DiploMna;
using Godot;

namespace DiploMna.GodotApp
{
    public partial class HudController : CanvasLayer
    {
        public event Action OnTogglePause;
        public event Action<int> OnSetSpeed;
        public event Action OnStepOnce;
        public event Action<bool> OnToggleOverlay;
        public event Action<bool> OnToggleGrid;
        public event Action<int, string> OnRestartRequested;

        private Label _worldLabel;
        private Label _cityLabel;
        private Label _buildingsLabel;
        private Label _hoverLabel;
        private Label _logLabel;

        private Button _pauseBtn;
        private Button _x1Btn;
        private Button _x5Btn;
        private Button _x10Btn;
        private Button _stepBtn;
        private CheckButton _overlayToggle;
        private CheckButton _gridToggle;
        private LineEdit _seedEdit;
        private OptionButton _traitsOption;
        private Button _restartBtn;

        private static readonly string[] TraitPresets = { "cautious", "ambitious", "greedy" };

        public bool IsEditingInput => _seedEdit != null && _seedEdit.HasFocus();

        public override void _Ready()
        {
            PanelContainer panel = new PanelContainer
            {
                Name = "HudPanel",
                Position = new Vector2(12f, 12f)
            };

            StyleBoxFlat bgStyle = new StyleBoxFlat
            {
                BgColor = new Color(0.08f, 0.10f, 0.14f, 0.86f),
                BorderColor = new Color(0.32f, 0.40f, 0.52f, 0.9f),
                BorderWidthLeft = 1,
                BorderWidthTop = 1,
                BorderWidthRight = 1,
                BorderWidthBottom = 1,
                CornerRadiusTopLeft = 6,
                CornerRadiusTopRight = 6,
                CornerRadiusBottomLeft = 6,
                CornerRadiusBottomRight = 6,
                ContentMarginLeft = 10,
                ContentMarginRight = 10,
                ContentMarginTop = 8,
                ContentMarginBottom = 8
            };
            panel.AddThemeStyleboxOverride("panel", bgStyle);

            VBoxContainer root = new VBoxContainer();
            root.AddThemeConstantOverride("separation", 5);
            panel.AddChild(root);

            _worldLabel = CreateInfoLabel(14, new Color(0.95f, 0.97f, 1.0f));
            _cityLabel = CreateInfoLabel(13, new Color(0.86f, 0.93f, 0.98f));
            _buildingsLabel = CreateInfoLabel(13, new Color(0.92f, 0.88f, 0.72f));
            _hoverLabel = CreateInfoLabel(12, new Color(0.68f, 0.90f, 0.96f), "Курсор: —");

            root.AddChild(_worldLabel);
            root.AddChild(_cityLabel);
            root.AddChild(_buildingsLabel);
            root.AddChild(_hoverLabel);

            HBoxContainer speedRow = new HBoxContainer();
            speedRow.AddThemeConstantOverride("separation", 4);

            _pauseBtn = new Button { Text = "Pause", ToggleMode = true };
            _x1Btn = new Button { Text = "×1", ToggleMode = true };
            _x5Btn = new Button { Text = "×5", ToggleMode = true };
            _x10Btn = new Button { Text = "×10", ToggleMode = true };
            _stepBtn = new Button { Text = "+1" };

            _pauseBtn.Pressed += () => OnTogglePause?.Invoke();
            _x1Btn.Pressed += () => OnSetSpeed?.Invoke(1);
            _x5Btn.Pressed += () => OnSetSpeed?.Invoke(5);
            _x10Btn.Pressed += () => OnSetSpeed?.Invoke(10);
            _stepBtn.Pressed += () => OnStepOnce?.Invoke();

            speedRow.AddChild(_pauseBtn);
            speedRow.AddChild(_x1Btn);
            speedRow.AddChild(_x5Btn);
            speedRow.AddChild(_x10Btn);
            speedRow.AddChild(_stepBtn);

            _overlayToggle = new CheckButton
            {
                Text = "Зони",
                ButtonPressed = true
            };
            _overlayToggle.Toggled += pressed => OnToggleOverlay?.Invoke(pressed);
            speedRow.AddChild(_overlayToggle);

            _gridToggle = new CheckButton
            {
                Text = "Сітка",
                ButtonPressed = false
            };
            _gridToggle.Toggled += pressed => OnToggleGrid?.Invoke(pressed);
            speedRow.AddChild(_gridToggle);

            root.AddChild(speedRow);

            HBoxContainer setupRow = new HBoxContainer();
            setupRow.AddThemeConstantOverride("separation", 6);

            setupRow.AddChild(CreateInfoLabel(12, new Color(0.78f, 0.84f, 0.90f), "Seed:"));
            _seedEdit = new LineEdit
            {
                Text = "42",
                CustomMinimumSize = new Vector2(82f, 0f)
            };
            setupRow.AddChild(_seedEdit);

            setupRow.AddChild(CreateInfoLabel(12, new Color(0.78f, 0.84f, 0.90f), "Traits:"));
            _traitsOption = new OptionButton();
            foreach (string preset in TraitPresets)
            {
                _traitsOption.AddItem(preset);
            }
            _traitsOption.Selected = 0;
            setupRow.AddChild(_traitsOption);

            _restartBtn = new Button { Text = "Restart" };
            _restartBtn.Pressed += HandleRestartPressed;
            setupRow.AddChild(_restartBtn);

            root.AddChild(setupRow);

            root.AddChild(new HSeparator());
            root.AddChild(CreateInfoLabel(12, new Color(0.72f, 0.80f, 0.92f), "AgentLog (останні 8):"));

            _logLabel = new Label
            {
                CustomMinimumSize = new Vector2(560f, 0f),
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            _logLabel.AddThemeFontSizeOverride("font_size", 11);
            _logLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.88f, 0.92f));
            root.AddChild(_logLabel);

            AddChild(panel);
        }

        public void SyncSetupInputs(int seed, string traitsPreset)
        {
            if (_seedEdit != null)
            {
                _seedEdit.Text = seed.ToString();
            }

            if (_traitsOption != null)
            {
                int idx = Array.IndexOf(TraitPresets, SimulationBridge.NormalizePreset(traitsPreset));
                _traitsOption.Selected = idx >= 0 ? idx : 0;
            }
        }

        public void SetHoverInfo(string text)
        {
            if (_hoverLabel != null)
            {
                _hoverLabel.Text = string.IsNullOrEmpty(text) ? "Курсор: —" : $"Курсор: {text}";
            }
        }

        public void Refresh(SimulationBridge bridge, bool showOverlay, bool showGrid)
        {
            if (_worldLabel == null)
            {
                return;
            }

            Simulation sim = bridge.Simulation;
            World world = sim.World;
            string rainText = world.IsRaining ? "Так" : "Ні";

            _worldLabel.Text =
                $"Turn: {sim.CurrentTurn} | Season: {world.CurrentSeason} | Temp: {world.Temperature:F1}°C | Дощ: {rainText} | Seed: {sim.Seed} ({bridge.CurrentTraitsPreset})";

            _pauseBtn.SetPressedNoSignal(bridge.IsPaused);
            _x1Btn.SetPressedNoSignal(!bridge.IsPaused && bridge.SpeedMultiplier == 1);
            _x5Btn.SetPressedNoSignal(!bridge.IsPaused && bridge.SpeedMultiplier == 5);
            _x10Btn.SetPressedNoSignal(!bridge.IsPaused && bridge.SpeedMultiplier == 10);
            _overlayToggle.SetPressedNoSignal(showOverlay);
            _gridToggle.SetPressedNoSignal(showGrid);

            Settlement city = sim.Settlements.Count > 0 ? sim.Settlements[0] : bridge.TrackedCity;
            if (city == null)
            {
                _cityLabel.Text = "Немає активних поселень.";
                _buildingsLabel.Text = "";
                _logLabel.Text = "(порожньо)";
                return;
            }

            bool alive = sim.Settlements.Count > 0;
            var d = city.Demographics;
            var e = city.Economy;
            var buildings = city.Planner.Buildings;

            int cap = e.GetStorageCap(ResourceType.Food, buildings);
            int w = e.GetResourceAmount(ResourceType.Wood);
            int f = e.GetResourceAmount(ResourceType.Food);
            int s = e.GetResourceAmount(ResourceType.Stone);

            string statusSuffix = alive ? "" : " [КОЛАПС]";
            _cityLabel.Text =
                $"Pop: {d.TotalPopulation} (Д:{d.Children} / Р:{d.Workers} / С:{d.Elderly}){statusSuffix} | " +
                $"W:{w}  F:{f}  S:{s}  / Cap:{cap} | Terr: {city.Territory.Territories.Count}";

            string built = FormatCounts(buildings, true);
            string under = FormatCounts(buildings, false);
            _buildingsLabel.Text = $"Built (F/S/M/H): {built}   |   Under (F/S/M/H): {under}";

            List<AgentLogEntry> recent = city.Log.GetRecent(8);
            if (recent.Count == 0)
            {
                _logLabel.Text = "(порожньо)";
            }
            else
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < recent.Count; i++)
                {
                    AgentLogEntry entry = recent[i];
                    if (i > 0)
                    {
                        sb.Append('\n');
                    }
                    sb.Append($"[{entry.Turn}] {entry.AgentName}: {entry.Action} — {entry.Reason}");
                }
                _logLabel.Text = sb.ToString();
            }
        }

        private void HandleRestartPressed()
        {
            int seed = int.TryParse(_seedEdit.Text, out int parsed) ? parsed : 42;
            int idx = _traitsOption.Selected;
            string preset = idx >= 0 && idx < TraitPresets.Length ? TraitPresets[idx] : "cautious";
            OnRestartRequested?.Invoke(seed, preset);
        }

        private static Label CreateInfoLabel(int fontSize, Color color, string text = "")
        {
            Label label = new Label { Text = text };
            label.AddThemeFontSizeOverride("font_size", fontSize);
            label.AddThemeColorOverride("font_color", color);
            return label;
        }

        private static string FormatCounts(List<BuildingInstance> buildings, bool constructed)
        {
            int f = 0, s = 0, m = 0, h = 0;
            foreach (BuildingInstance b in buildings)
            {
                if (b.IsConstructed != constructed)
                {
                    continue;
                }

                switch (b.Type)
                {
                    case BuildingType.Farm: f++; break;
                    case BuildingType.Sawmill: s++; break;
                    case BuildingType.Mine: m++; break;
                    case BuildingType.Warehouse: h++; break;
                }
            }
            return $"{f}/{s}/{m}/{h}";
        }
    }
}
