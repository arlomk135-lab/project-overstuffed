using System.Numerics;
using Raylib_cs;

namespace Overstuffed.world;

public readonly struct Frustum
{
  private readonly Vector4 _left;
  private readonly Vector4 _right;
  private readonly Vector4 _bottom;
  private readonly Vector4 _top;
  private readonly Vector4 _near;
  private readonly Vector4 _far;

  private Frustum(Vector4 left, Vector4 right, Vector4 bottom, Vector4 top, Vector4 near, Vector4 far)
  {
    _left = NormalizePlane(left);
    _right = NormalizePlane(right);
    _bottom = NormalizePlane(bottom);
    _top = NormalizePlane(top);
    _near = NormalizePlane(near);
    _far = NormalizePlane(far);
  }
  public static Frustum FromCamera(Camera3D camera, float aspectRatio, float nearClip = 0.1f, float farClip = 2000.0f)
  {
    Matrix4x4 view = Matrix4x4.CreateLookAt(camera.Position, camera.Target, camera.Up);
    Matrix4x4 proj = Matrix4x4.CreatePerspectiveFieldOfView(
        camera.FovY * (MathF.PI / 180f),
        aspectRatio,
        nearClip,
        farClip
        );

    Matrix4x4 vp = view * proj;

    Vector4 left   = new(vp.M14 + vp.M11, vp.M24 + vp.M21, vp.M34 + vp.M31, vp.M44 + vp.M41);
        Vector4 right  = new(vp.M14 - vp.M11, vp.M24 - vp.M21, vp.M34 - vp.M31, vp.M44 - vp.M41);
        Vector4 bottom = new(vp.M14 + vp.M12, vp.M24 + vp.M22, vp.M34 + vp.M32, vp.M44 + vp.M42);
        Vector4 top    = new(vp.M14 - vp.M12, vp.M24 - vp.M22, vp.M34 - vp.M32, vp.M44 - vp.M42);
        Vector4 near   = new(vp.M13,          vp.M23,          vp.M33,          vp.M43);
        Vector4 far    = new(vp.M14 - vp.M13, vp.M24 - vp.M23, vp.M34 - vp.M33, vp.M44 - vp.M43);

        return new Frustum(left, right, bottom, top, near, far);
  }
  public bool IsBoxVisible(Vector3 min, Vector3 max)
    {
        return IsBoxInFrontOfPlane(_left, min, max) &&
               IsBoxInFrontOfPlane(_right, min, max) &&
               IsBoxInFrontOfPlane(_bottom, min, max) &&
               IsBoxInFrontOfPlane(_top, min, max) &&
               IsBoxInFrontOfPlane(_near, min, max) &&
               IsBoxInFrontOfPlane(_far, min, max);
    }
  private static bool IsBoxInFrontOfPlane(Vector4 plane, Vector3 min, Vector3 max)
  {
    // Find the box corner furthest in the direction of the plane's normal (the "p-vertex")
        float px = plane.X >= 0 ? max.X : min.X;
        float py = plane.Y >= 0 ? max.Y : min.Y;
        float pz = plane.Z >= 0 ? max.Z : min.Z;

        // If even the furthest corner is behind the plane (< 0), the entire box is outside the camera view
        return (plane.X * px + plane.Y * py + plane.Z * pz + plane.W) >= 0f;
  }
  private static Vector4 NormalizePlane(Vector4 p)
    {
        float length = MathF.Sqrt(p.X * p.X + p.Y * p.Y + p.Z * p.Z);
        return length > 0f ? p / length : p;
    }
} 
