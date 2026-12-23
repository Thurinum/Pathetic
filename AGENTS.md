## Testing
- Always test rendering headlessly; do not open a window or take screenshots.
- Use this command:
  ```powershell
  dotnet run --project DemoApp -- --Renderer:Headless=true --Renderer:HeadlessFrames=3 --Renderer:WindowWidth=320 --Renderer:WindowHeight=180 --Renderer:HeadlessOutput=artifacts/headless.png
  ```
- Choose a renderer with `--Renderer:ActiveRenderer=BlinnPhong` or `--Renderer:ActiveRenderer=PathTracer`.
- The run writes the final headless render target to `artifacts/headless.png` via `RenderWindow.SaveHeadlessOutput()` / `RenderWindow.ReadTargetPixels()`. Read and inspect that produced texture instead of taking screenshots.
- Do not launch the app windowed or capture the screen when a headless render verifies the GPU path.
