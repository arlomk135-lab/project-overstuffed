// See https://aka.ms/new-console-template for more information
using System.Numerics;
using Raylib_cs;
using Overstuffed.Player;
using Overstuffed.world;
using System.Diagnostics;




const int screenWidth = 2560;
const int screenHeight = 1440;

Raylib.InitWindow(screenWidth, screenHeight, "project");
Rlgl.SetClipPlanes(0.1, 2000.0);
//Raylib.SetTargetFPS(60);
Raylib.ChangeDirectory(AppContext.BaseDirectory);

// 1. Load & configure shaders
Shader celShader = Raylib.LoadShader("Shaders/cel.vs", "Shaders/cel.fs");
int lightDirLoc = Raylib.GetShaderLocation(celShader, "lightDir");
Raylib.SetShaderValue(celShader, lightDirLoc, new Vector3(0.4f, 0.85f, 0.2f), ShaderUniformDataType.Vec3);

Shader sobelShader = Raylib.LoadShader(null, "Shaders/sobel.fs");
Raylib.SetShaderValue(sobelShader, Raylib.GetShaderLocation(sobelShader, "resolution"),
    new Vector2(screenWidth, screenHeight), ShaderUniformDataType.Vec2);
Raylib.SetShaderValue(sobelShader, Raylib.GetShaderLocation(sobelShader, "edgeThickness"),
    1.5f, ShaderUniformDataType.Float);
Raylib.SetShaderValue(sobelShader, Raylib.GetShaderLocation(sobelShader, "threshold"),
    0.25f, ShaderUniformDataType.Float);
Raylib.SetShaderValue(sobelShader, Raylib.GetShaderLocation(sobelShader, "outlineColor"),
    new Vector4(0.05f, 0.05f, 0.1f, 1.0f), ShaderUniformDataType.Vec4);


// 2. Initialize render target, player, and world
RenderTexture2D target = Raylib.LoadRenderTexture(screenWidth, screenHeight);
PlayerCamera player = new PlayerCamera(new Vector3(512f, 40f, 512f), new Vector3(8f, 4f, 8f));
WorldManager world = new WorldManager(celShader);


double lastStatTime = -1.0;
string perfText = "";
// 3. Main game loop
while (!Raylib.WindowShouldClose())
{
  // Update
    player.Update();
    world.Update(player.Camera.Position);

    if (Raylib.IsKeyPressed(KeyboardKey.R))
    {
        world.Unload();
        world = new WorldManager(celShader);
    }

    if (Raylib.GetTime() - lastStatTime >= 1.0)
    {
        lastStatTime = Raylib.GetTime();
        double ramMB = Process.GetCurrentProcess().WorkingSet64 / (1024.0 * 1024.0);
        perfText = $"RAM: {ramMB:F1} MB | CPU: {GetCpuTemp()} | GPU: {GetGpuTemp()}";
    }

    // Draw directly to screen (no RenderTexture or Sobel outlines)
    Raylib.BeginDrawing();
    Raylib.ClearBackground(Color.SkyBlue);

    Raylib.BeginMode3D(player.Camera);
        world.Draw(player.Camera);
    Raylib.EndMode3D();

    // FPS counter in top-left corner
    Raylib.DrawFPS(10, 10);
    Raylib.DrawText($"Drawn Chunks: {world.VisibleChunksDrawn} / {WorldManager.ChunksPerSide * WorldManager.ChunksPerSide}", 10, 85, 20, Color.DarkGray);
    Raylib.DrawText(perfText, 10, 35, 20, Color.DarkGray);
    Raylib.DrawText($"Pos: {player.Camera.Position:F1} | Target: {player.Camera.Target:F1}", 10, 60, 20, Color.DarkGray);

    Raylib.EndDrawing();
}



// 4. Cleanup
world.Unload();
Raylib.UnloadRenderTexture(target);
Raylib.UnloadShader(celShader);
Raylib.UnloadShader(sobelShader);
Raylib.CloseWindow();

static string GetCpuTemp()
{
    try
    {
        string raw = File.ReadAllText("/sys/class/thermal/thermal_zone0/temp").Trim();
        if (double.TryParse(raw, out double milliC))
            return $"{milliC / 1000.0:F1}C";
    }
    catch { }
    return "N/A";
}

static string GetGpuTemp()
{
    try
    {
        var psi = new ProcessStartInfo("nvidia-smi", "--query-gpu=temperature.gpu --format=csv,noheader,nounits")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var proc = Process.Start(psi);
        string output = proc?.StandardOutput.ReadToEnd().Trim() ?? "";
        return string.IsNullOrEmpty(output) ? "N/A" : $"{output}C";
    }
    catch { return "N/A"; }
}


