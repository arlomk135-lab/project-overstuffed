using System.Numerics;
using Raylib_cs;
using System.Runtime.InteropServices;
namespace Overstuffed.world;

public class Terrain
{
  private const int Size = 16;
  private readonly bool [,,] _blocks = new bool[Size, Size, Size];
  private readonly Shader _celShader;
  private Model _chunkModel;
  private bool _hasModel = false;

  public Terrain(Shader celShader, float scale = 1.5f)
  {
    _celShader = celShader;
    Generate(scale);
  }

  public void Generate(float scale = 1.5f)
  {
    int offsetX = Random.Shared.Next(0,10000);
    int offsetZ = Random.Shared.Next(0,10000);

    Image noise = Raylib.GenImagePerlinNoise(Size, Size, offsetX, offsetZ, scale);

    for (int x = 0; x < Size; x++)
    {
      for(int z = 0; z < Size; z++)
      {
        Color pixel = Raylib.GetImageColor(noise, x, z);
        int height = (int)((pixel.R / 255f) * (Size - 2)) + 1;

        for (int y = 0; y < Size; y++)
        {
          _blocks[x, y, z] = (y <= height);
        }
      }
    }
    Raylib.UnloadImage(noise);
    BuildCulledMesh();
  }
  private void BuildCulledMesh()
  {
    if (_hasModel)
    {
      Raylib.UnloadModel(_chunkModel);

    }
    List<float> vertices = new();
    List<float> normals = new();
    List<byte> colors = new();

    for (int x = 0; x < Size; x++)
    {
      for (int y = 0; y < Size; y++)
      {
        for(int z = 0; z < Size; z++)
        {
          if (!_blocks[x, y, z]) continue;

                    bool isTop = (y == Size - 1 || !_blocks[x, y + 1, z]);
                    Color col = isTop ? Color.Green : Color.Brown;

                    // Only add each of the 6 faces if the neighbor in that direction is empty
                    if (IsAir(x, y + 1, z)) AddFace(vertices, normals, colors, x, y, z, Face.Top, col);
                    if (IsAir(x, y - 1, z)) AddFace(vertices, normals, colors, x, y, z, Face.Bottom, col);
                    if (IsAir(x + 1, y, z)) AddFace(vertices, normals, colors, x, y, z, Face.Right, col);
                    if (IsAir(x - 1, y, z)) AddFace(vertices, normals, colors, x, y, z, Face.Left, col);
                    if (IsAir(x, y, z + 1)) AddFace(vertices, normals, colors, x, y, z, Face.Front, col);
                    if (IsAir(x, y, z - 1)) AddFace(vertices, normals, colors, x, y, z, Face.Back, col);
        }
      }
    }
    Mesh mesh = new()
    {
      VertexCount = vertices.Count / 3,
      TriangleCount = vertices.Count / 9
    };

    unsafe
    {
        mesh.Vertices = (float*)NativeMemory.Alloc((nuint)(vertices.Count * sizeof(float)));
            mesh.Normals = (float*)NativeMemory.Alloc((nuint)(normals.Count * sizeof(float)));
            mesh.Colors = (byte*)NativeMemory.Alloc((nuint)(colors.Count * sizeof(byte)));

            CollectionsMarshal.AsSpan(vertices).CopyTo(new Span<float>(mesh.Vertices, vertices.Count));
            CollectionsMarshal.AsSpan(normals).CopyTo(new Span<float>(mesh.Normals, normals.Count));
            CollectionsMarshal.AsSpan(colors).CopyTo(new Span<byte>(mesh.Colors, colors.Count));
    }
    Raylib.UploadMesh(ref mesh, false);
    _chunkModel = Raylib.LoadModelFromMesh(mesh);

    unsafe
    {
        _chunkModel.Materials[0].Shader = _celShader;
    }
    _hasModel = true;
  }
private bool IsAir(int x, int y, int z)
{
  if (x < 0 || x >= Size || y < 0 || y >= Size || z < 0 || z >= Size)
            return true;
        return !_blocks[x, y, z];
}

  public void Draw()
  {
   if (_hasModel)
   {
     Raylib.DrawModel(_chunkModel, Vector3.Zero, 1f, Color.White);
   }
  }




  public void Unload()
  {
    if (_hasModel)
    {
      Raylib.UnloadModel(_chunkModel);
      _hasModel = false;
    }
  }
private enum Face { Top, Bottom, Right, Left, Front, Back }

private static void AddFace(List<float> verts, List<float> norms, List<byte> cols, int x, int y, int z, Face face, Color color)
    {
        float x0 = x - 0.5f, x1 = x + 0.5f;
        float y0 = y - 0.5f, y1 = y + 0.5f;
        float z0 = z - 0.5f, z1 = z + 0.5f;

        (Vector3 n, Vector3[] p) = face switch
        {
            Face.Top    => (new Vector3(0, 1, 0),  new[] { new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0) }),
            Face.Bottom => (new Vector3(0, -1, 0), new[] { new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1) }),
            Face.Right  => (new Vector3(1, 0, 0),  new[] { new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1) }),
            Face.Left   => (new Vector3(-1, 0, 0), new[] { new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0) }),
            Face.Front  => (new Vector3(0, 0, 1),  new[] { new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1) }),
            Face.Back   => (new Vector3(0, 0, -1), new[] { new Vector3(x1, y0, z0), new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0) }),
            _ => throw new ArgumentOutOfRangeException()
        };

        int[] indices = { 0, 1, 2, 0, 2, 3 };
        foreach (int i in indices)
        {
            verts.Add(p[i].X);
            verts.Add(p[i].Y);
            verts.Add(p[i].Z);

            norms.Add(n.X);
            norms.Add(n.Y);
            norms.Add(n.Z);

            cols.Add(color.R);
            cols.Add(color.G);
            cols.Add(color.B);
            cols.Add(color.A);
}       }
}
