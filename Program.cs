// See https://aka.ms/new-console-template for more information
using System.Numerics;
using Raylib_cs;
using Overstuffed.Player;
using Overstuffed.world;

const int screenWidth = 800;
const int screenHeight = 450;

Raylib.InitWindow(screenWidth, screenHeight, "project");
Raylib.SetTargetFPS(60);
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
PlayerCamera player = new PlayerCamera(new Vector3(20f, 20f, 20f), new Vector3(8f, 4f, 8f));
Terrain terrain = new Terrain(celShader);
// 3. Main game loop
while (!Raylib.WindowShouldClose())
{
    // Update
    player.Update();

    if (Raylib.IsKeyPressed(KeyboardKey.R))
    {
        terrain.Generate();
    }

    // Draw 3D scene into the render texture
    Raylib.BeginTextureMode(target);
    Raylib.ClearBackground(Color.SkyBlue);
    Raylib.BeginMode3D(player.Camera);

    terrain.Draw();

    Raylib.EndMode3D();
    Raylib.EndTextureMode();

    // Draw render texture to screen with Sobel post-processing
    Raylib.BeginDrawing();
    Raylib.ClearBackground(Color.Black);
    Raylib.BeginShaderMode(sobelShader);

    Raylib.DrawTextureRec(
        target.Texture,
        new Rectangle(0, 0, target.Texture.Width, -target.Texture.Height),
        Vector2.Zero,
        Color.White
    );

    Raylib.EndShaderMode();
    Raylib.EndDrawing();
}

// 4. Cleanup
terrain.Unload();
Raylib.UnloadRenderTexture(target);
Raylib.UnloadShader(celShader);
Raylib.UnloadShader(sobelShader);
Raylib.CloseWindow();


