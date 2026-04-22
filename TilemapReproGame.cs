using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;
using MonoGame.Extended.Tilemaps.Parsers;
using MonoGame.Extended.Tilemaps.Rendering;
using MonoGame.Extended.Tilemaps.Tiled;
using MonoGame.Extended.ViewportAdapters;

namespace TilemapReproApp;

public sealed class TilemapReproGame : Game
{
    private enum RendererMode
    {
        SpriteBatch,
        GraphicsDevice,
    }

    private const int WindowWidth = 1600;
    private const int WindowHeight = 900;
    private const float CameraMoveSpeed = 420f;
    private const float FastMoveMultiplier = 2.5f;
    private const float ZoomStep = 0.025f;
    private const float MinZoom = 0.25f;
    private const float MaxZoom = 4f;
    private const string GroundLayerName = "Ground";
    private const string AtlasLayerName = "AtlasMarkers";
    private const string BridgeLayerName = "BridgeLayer";

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private SpriteFont _font = null!;
    private Texture2D _pixel = null!;
    private OrthographicCamera _camera = null!;
    private Tilemap _tilemap = null!;
    private TilemapSpriteBatchRenderer _spriteBatchRenderer = null!;
    private TilemapRenderer _tilemapRenderer = null!;
    private TilemapTileLayer _groundLayer = null!;
    private TilemapTileLayer _atlasLayer = null!;
    private TilemapTileLayer _bridgeLayer = null!;
    private RendererMode _rendererMode = RendererMode.SpriteBatch;
    private KeyboardState _previousKeyboardState;

    public TilemapReproGame()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;

        _graphics.PreferredBackBufferWidth = WindowWidth;
        _graphics.PreferredBackBufferHeight = WindowHeight;
    }

    protected override void Initialize()
    {
        var viewportAdapter = new BoxingViewportAdapter(Window, GraphicsDevice, WindowWidth, WindowHeight);
        _camera = new OrthographicCamera(viewportAdapter)
        {
            Zoom = 1f,
            Position = new Vector2(256f, 128f),
        };

        Window.Title = "Tilemap Repro";
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _font = Content.Load<SpriteFont>("Font");

        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);

        string repoRoot = FindRepoRoot();
        string mapPath = Path.Combine(repoRoot, "TilemapReproApp", "Assets", "bridge-render-repro.tmx");

        ITilemapParser parser = new TiledTmxParser();
        _tilemap = parser.ParseFromFile(mapPath, GraphicsDevice);

        _groundLayer = GetRequiredTileLayer(GroundLayerName);
        _atlasLayer = GetRequiredTileLayer(AtlasLayerName);
        _bridgeLayer = GetRequiredTileLayer(BridgeLayerName);

        _spriteBatchRenderer = new TilemapSpriteBatchRenderer
        {
            BlendState = BlendState.NonPremultiplied,
            SamplerState = SamplerState.PointClamp,
        };
        _spriteBatchRenderer.LoadTilemap(_tilemap);

        _tilemapRenderer = new TilemapRenderer(GraphicsDevice)
        {
            BlendState = BlendState.NonPremultiplied,
            SamplerState = SamplerState.PointClamp,
        };
        _tilemapRenderer.LoadTilemap(_tilemap);
    }

    protected override void UnloadContent()
    {
        _tilemapRenderer?.Dispose();
        _pixel?.Dispose();
        base.UnloadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboardState = Keyboard.GetState();

        if (keyboardState.IsKeyDown(Keys.Escape))
            Exit();

        HandleOneShotInput(keyboardState);
        HandleCameraInput(keyboardState, gameTime);

        _spriteBatchRenderer.Update(gameTime);
        Window.Title = BuildWindowTitle();

        _previousKeyboardState = keyboardState;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(24, 27, 34));

        if (_rendererMode == RendererMode.SpriteBatch)
        {
            _spriteBatchRenderer.Draw(_spriteBatch, _camera);
        }
        else
        {
            _tilemapRenderer.Draw(_camera);
        }

        DrawOverlay();
        base.Draw(gameTime);
    }

    private void HandleOneShotInput(KeyboardState keyboardState)
    {
        if (WasPressed(keyboardState, Keys.Tab))
        {
            _rendererMode = _rendererMode == RendererMode.SpriteBatch
                ? RendererMode.GraphicsDevice
                : RendererMode.SpriteBatch;
        }

        if (WasPressed(keyboardState, Keys.D1))
            ToggleLayer(_groundLayer);

        if (WasPressed(keyboardState, Keys.D2))
            ToggleLayer(_atlasLayer);

        if (WasPressed(keyboardState, Keys.D3))
            ToggleLayer(_bridgeLayer);

        if (WasPressed(keyboardState, Keys.R))
        {
            _camera.Position = new Vector2(256f, 128f);
            _camera.Zoom = 4f;
        }
    }

    private void HandleCameraInput(KeyboardState keyboardState, GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        float moveSpeed = CameraMoveSpeed;
        if (keyboardState.IsKeyDown(Keys.LeftShift) || keyboardState.IsKeyDown(Keys.RightShift))
            moveSpeed *= FastMoveMultiplier;

        Vector2 movement = Vector2.Zero;
        if (keyboardState.IsKeyDown(Keys.A) || keyboardState.IsKeyDown(Keys.Left))
            movement.X -= 0.5f;
        if (keyboardState.IsKeyDown(Keys.D) || keyboardState.IsKeyDown(Keys.Right))
            movement.X += 0.5f;
        if (keyboardState.IsKeyDown(Keys.W) || keyboardState.IsKeyDown(Keys.Up))
            movement.Y -= 0.5f;
        if (keyboardState.IsKeyDown(Keys.S) || keyboardState.IsKeyDown(Keys.Down))
            movement.Y += 0.5f;

        if (movement != Vector2.Zero)
        {
            movement.Normalize();
            _camera.Position += movement * moveSpeed * deltaTime;
        }

        if (keyboardState.IsKeyDown(Keys.Q))
            _camera.Zoom = MathHelper.Clamp(_camera.Zoom - ZoomStep, MinZoom, MaxZoom);

        if (keyboardState.IsKeyDown(Keys.E))
            _camera.Zoom = MathHelper.Clamp(_camera.Zoom + ZoomStep, MinZoom, MaxZoom);
    }

    private void ToggleLayer(TilemapTileLayer layer)
    {
        layer.IsVisible = !layer.IsVisible;

        _spriteBatchRenderer.LoadTilemap(_tilemap);
        _tilemapRenderer.UnloadTilemap();
        _tilemapRenderer.LoadTilemap(_tilemap);
    }

    private void DrawOverlay()
    {
        string[] lines =
        [
            "Tilemap Repro App",
            $"Renderer: {GetRendererLabel()}",
            $"Camera: {_camera.Position.X:0}, {_camera.Position.Y:0}  Zoom: {_camera.Zoom:0.00}",
            $"Layers: [1] Ground {GetLayerState(_groundLayer)}  [2] AtlasMarkers {GetLayerState(_atlasLayer)}  [3] BridgeLayer {GetLayerState(_bridgeLayer)}",
            "Controls: WASD/Arrows move  Shift faster  Q/E zoom  Tab toggle renderer  R reset  Esc exit",
            "Goal: compare whether oversized bridge image tiles disappear or clip differently than atlas tiles near viewport edges.",
        ];

        _spriteBatch.Begin();

        float panelWidth = 1120f;
        float panelHeight = 12f + (lines.Length * 22f) + 8f;
        _spriteBatch.Draw(_pixel, new Rectangle(12, 12, (int)panelWidth, (int)panelHeight), new Color(0, 0, 0, 180));

        for (int i = 0; i < lines.Length; i++)
        {
            _spriteBatch.DrawString(_font, lines[i], new Vector2(24f, 24f + i * 22f), Color.White);
        }

        _spriteBatch.End();
    }

    private TilemapTileLayer GetRequiredTileLayer(string name)
    {
        return _tilemap.Layers[name] as TilemapTileLayer
            ?? throw new InvalidOperationException($"Required tile layer '{name}' was not found in the test map.");
    }

    private bool WasPressed(KeyboardState keyboardState, Keys key)
    {
        return keyboardState.IsKeyDown(key) && !_previousKeyboardState.IsKeyDown(key);
    }

    private string BuildWindowTitle()
    {
        return $"Tilemap Repro - {GetRendererLabel()} - Ground:{GetLayerState(_groundLayer)} Atlas:{GetLayerState(_atlasLayer)} Bridge:{GetLayerState(_bridgeLayer)}";
    }

    private string GetRendererLabel()
    {
        return _rendererMode == RendererMode.SpriteBatch
            ? "TilemapSpriteBatchRenderer"
            : "TilemapRenderer";
    }

    private static string GetLayerState(TilemapTileLayer? layer)
    {
        if (layer == null)
            return "N/A";

        return layer.IsVisible ? "ON" : "OFF";
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "de-roestige-ridder.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the repository root from the application base directory.");
    }
}