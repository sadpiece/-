using DiploMna;
using DiploMna.GodotApp;
using Godot;

public partial class Main : Node2D
{
	private const float PanSpeedPx = 520f;
	private const float ZoomStep = 1.15f;
	private const float MinZoom = 0.35f;
	private const float MaxZoom = 5.0f;
	private const float TargetVisibleTilesWide = 34f;

	private SimulationBridge _bridge;
	private MapRenderer _mapRenderer;
	private Camera2D _camera;
	private HudController _hud;

	private bool _isDragging;

	public override void _Ready()
	{
		_bridge = new SimulationBridge(seed: 42, traitsPreset: "cautious");

		_mapRenderer = new MapRenderer { Name = "MapRenderer" };
		AddChild(_mapRenderer);

		_camera = new Camera2D
		{
			Name = "MainCamera",
			Enabled = true,
			Zoom = Vector2.One
		};
		AddChild(_camera);
		_camera.MakeCurrent();

		_hud = new HudController { Name = "HudController" };
		AddChild(_hud);

		_hud.OnTogglePause += () =>
		{
			_bridge.TogglePause();
			_hud.Refresh(_bridge, _mapRenderer.ShowOverlay, _mapRenderer.ShowGrid);
		};

		_hud.OnSetSpeed += speed =>
		{
			_bridge.SetSpeed(speed);
			_hud.Refresh(_bridge, _mapRenderer.ShowOverlay, _mapRenderer.ShowGrid);
		};

		_hud.OnStepOnce += () =>
		{
			_bridge.StepOnce();
			RefreshView();
		};

		_hud.OnToggleOverlay += visible =>
		{
			_mapRenderer.SetOverlayVisible(visible);
			_hud.Refresh(_bridge, _mapRenderer.ShowOverlay, _mapRenderer.ShowGrid);
		};

		_hud.OnToggleGrid += visible =>
		{
			_mapRenderer.SetGridVisible(visible);
			_hud.Refresh(_bridge, _mapRenderer.ShowOverlay, _mapRenderer.ShowGrid);
		};

		_hud.OnRestartRequested += (seed, preset) =>
		{
			_bridge.Restart(seed, preset);
			_hud.SyncSetupInputs(_bridge.CurrentSeed, _bridge.CurrentTraitsPreset);
			FocusCapitalWithDefaultZoom();
			RefreshView();
		};

		_hud.SyncSetupInputs(_bridge.CurrentSeed, _bridge.CurrentTraitsPreset);
		FocusCapitalWithDefaultZoom();
		RefreshView();
	}

	public override void _Process(double delta)
	{
		HandleKeyboardPan((float)delta);

		int steps = _bridge.Advance(delta);
		if (steps > 0)
		{
			RefreshView();
		}

		UpdateHoverInspector();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
		{
			if (keyEvent.Keycode == Key.Space && !_hud.IsEditingInput)
			{
				_bridge.TogglePause();
				_hud.Refresh(_bridge, _mapRenderer.ShowOverlay, _mapRenderer.ShowGrid);
				GetViewport().SetInputAsHandled();
				return;
			}
		}

		if (@event is InputEventMouseButton mouseButton)
		{
			if (mouseButton.ButtonIndex == MouseButton.Middle || mouseButton.ButtonIndex == MouseButton.Right)
			{
				_isDragging = mouseButton.Pressed;
				GetViewport().SetInputAsHandled();
				return;
			}

			if (mouseButton.Pressed && mouseButton.ButtonIndex == MouseButton.WheelUp)
			{
				AdjustZoom(ZoomStep);
				GetViewport().SetInputAsHandled();
				return;
			}

			if (mouseButton.Pressed && mouseButton.ButtonIndex == MouseButton.WheelDown)
			{
				AdjustZoom(1f / ZoomStep);
				GetViewport().SetInputAsHandled();
				return;
			}
		}

		if (@event is InputEventMouseMotion mouseMotion && _isDragging)
		{
			_camera.Position -= mouseMotion.Relative / _camera.Zoom;
			GetViewport().SetInputAsHandled();
		}
	}

	private void HandleKeyboardPan(float delta)
	{
		if (_hud.IsEditingInput)
		{
			return;
		}

		Vector2 dir = Vector2.Zero;
		if (Input.IsPhysicalKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) dir.Y -= 1f;
		if (Input.IsPhysicalKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) dir.Y += 1f;
		if (Input.IsPhysicalKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) dir.X -= 1f;
		if (Input.IsPhysicalKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) dir.X += 1f;

		if (dir != Vector2.Zero)
		{
			dir = dir.Normalized();
			_camera.Position += dir * (PanSpeedPx * delta / _camera.Zoom.X);
		}
	}

	private void AdjustZoom(float factor)
	{
		float next = Mathf.Clamp(_camera.Zoom.X * factor, MinZoom, MaxZoom);
		_camera.Zoom = new Vector2(next, next);
		_mapRenderer.SetCameraZoom(next);
	}

	private void FocusCapitalWithDefaultZoom()
	{
		float viewportWidth = GetViewportRect().Size.X;
		if (viewportWidth <= 0f)
		{
			viewportWidth = 1152f;
		}

		float initialZoom = Mathf.Clamp(viewportWidth / (TargetVisibleTilesWide * MapRenderer.TileSize), MinZoom, MaxZoom);
		_camera.Zoom = new Vector2(initialZoom, initialZoom);
		_mapRenderer.SetCameraZoom(initialZoom);

		Settlement capital = _bridge.Simulation.Settlements.Count > 0
			? _bridge.Simulation.Settlements[0]
			: null;

		if (capital != null)
		{
			_camera.Position = _mapRenderer.GetTileWorldCenter(capital.CenterX, capital.CenterY);
		}
		else
		{
			_camera.Position = _mapRenderer.GetTileWorldCenter(GameConfig.MapWidth / 2, GameConfig.MapHeight / 2);
		}
	}

	private void UpdateHoverInspector()
	{
		Vector2 worldMouse = GetGlobalMousePosition();
		if (_mapRenderer.TryGetTileInfo(worldMouse, out _, out _, out string info))
		{
			_hud.SetHoverInfo(info);
		}
		else
		{
			_hud.SetHoverInfo(string.Empty);
		}
	}

	private void RefreshView()
	{
		_mapRenderer.UpdateAll(_bridge.Simulation);
		_hud.Refresh(_bridge, _mapRenderer.ShowOverlay, _mapRenderer.ShowGrid);
	}
}
