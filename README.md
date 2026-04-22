# Tilemap Repro App

Small MonoGame test app to validate tile rendering behavior with `MonoGame.Extended` on a map that mixes:

- a normal atlas-based tileset (`Castle_Floor.tsx`)
- the existing image-collection tileset (`bridge.tsx`)

The app parses the TMX at runtime from disk and lets you compare `TilemapSpriteBatchRenderer` against `TilemapRenderer` on the exact same map data.

## Why This Exists

The main game showed a border-case rendering issue that looked suspiciously tied to image-based tilesets like `bridge.tsx`. This app isolates that variable in a minimal repro.

## Controls

- `Tab`: toggle between `TilemapSpriteBatchRenderer` and `TilemapRenderer`
- `1`: toggle `Ground`
- `2`: toggle `AtlasMarkers`
- `3`: toggle `BridgeLayer`
- `WASD` or arrow keys: move camera
- `Shift`: faster camera move
- `Q` / `E`: zoom out / in
- `R`: reset camera
- `Esc`: exit

## How To Use

1. Start with all layers on.
2. Pan until a bridge tile sits near the edge of the viewport.
3. Toggle between the two renderers with `Tab`.
4. Toggle `AtlasMarkers` and `BridgeLayer` independently to compare atlas tiles against image-collection tiles.

## Build / Run

```bash
dotnet build TilemapReproApp/TilemapReproApp.csproj
dotnet run --project TilemapReproApp/TilemapReproApp.csproj
```