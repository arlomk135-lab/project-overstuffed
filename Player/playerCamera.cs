using System.Numerics;
using Raylib_cs;
namespace Overstuffed.Player;



public class PlayerCamera
{
  public Camera3D Camera;
  public float MoveSpeed { get; set; } = 10.0f;
  public float MouseSensitivity { get; set; } = 0.15f;

  public PlayerCamera(Vector3 startPosition, Vector3 target)
  {
    Camera = new Camera3D
    {
      Position = startPosition,
      Target = target,
      Up = Vector3.UnitY, 
        FovY = 60.0f,
      Projection = CameraProjection.Perspective

    };
    Raylib.DisableCursor();
  }
public void Update()
{
  if (Raylib.IsKeyPressed(KeyboardKey.Tab)) 
  {
if (Raylib.IsCursorHidden()) Raylib.EnableCursor();
else Raylib.DisableCursor();
  }
  if (!Raylib.IsCursorHidden()) return;
  float dt = Raylib.GetFrameTime();

  Vector3 movement = Vector3.Zero;
if (Raylib.IsKeyDown(KeyboardKey.W)) movement.X += MoveSpeed * dt;
    if (Raylib.IsKeyDown(KeyboardKey.S)) movement.X -= MoveSpeed * dt;
    if (Raylib.IsKeyDown(KeyboardKey.D)) movement.Y += MoveSpeed * dt;
    if (Raylib.IsKeyDown(KeyboardKey.A)) movement.Y -= MoveSpeed * dt;
    if (Raylib.IsKeyDown(KeyboardKey.Space)) movement.Z += MoveSpeed * dt;
    if (Raylib.IsKeyDown(KeyboardKey.LeftShift)) movement.Z -= MoveSpeed * dt;
  
Vector2 mouseDelta = Raylib.GetMouseDelta();
Vector3 rotation = new Vector3(
    mouseDelta.X * MouseSensitivity,
    mouseDelta.Y * MouseSensitivity,
    0.0f
    );
Raylib.UpdateCameraPro(ref Camera, movement, rotation, 0.0f);
  
}
}
