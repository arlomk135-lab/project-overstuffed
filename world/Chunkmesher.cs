using System.Numerics;
using System.Runtime.InteropServices;
using Raylib_cs;

namespace Overstuffed.world;

public static class ChunkMesher
{
  int step)
  {
    for (int dx = 0; dx < step; dx++)
    {
      for (int dy = 0; dy < step; dy++)
      {
        for(int dz = 0; dz < step; dz++)
        {
          if (chunk.IsSolid(
                x + dx,
                y + dy,
                x + dz))
          {
            return true;
          }
        }
      }
    }
    return false;
  }
    public static void BuildMesh(Chunk chunk, Chunk? east, Chunk? west, Chunk? south, Chunk? north, Shader shader, int step = 1)
    {
        if (chunk.HasModel && chunk.CurrentLodStep == step) return;

        chunk.Unload();
        chunk.CurrentLodStep = step;


bool IsOccluded(int x, int z, int nx, int ny, int nz)
{
    if (ny >= Chunk.Size) return false;
    if (ny < 0) return true;

    // Same chunk
    if (nx >= 0 && nx < Chunk.Size &&
        nz >= 0 && nz < Chunk.Size)
    {
        return IsLodCellSolid(chunk, nx, ny, nz, step);
    }

    // Neighboring chunk
    Chunk? target = null;

    int bx = nx;
    int bz = nz;

    if (nx >= Chunk.Size)
    {
        target = east;
        bx = 0;
    }
    else if (nx < 0)
    {
        target = west;
        bx = Chunk.Size - step;
    }
    else if (nz >= Chunk.Size)
    {
        target = south;
        bz = 0;
    }
    else if (nz < 0)
    {
        target = north;
        bz = Chunk.Size - step;
    }

    // Don't cull against chunks with a different LOD.
    if (target == null || target.CurrentLodStep != step)
        return false;

    return IsLodCellSolid(target, bx, ny, bz, step);
}


        List<float> vertices = new();
        List<float> normals = new();
        List<byte> colors = new();

        Color grassColor = new(92, 214, 112, 255);
        Color dirtColor  = new(186, 122, 82, 255);

        for (int x = 0; x < Chunk.Size; x += step)
        {
            for (int y = 0; y < Chunk.Size; y += step)
            {
                for (int z = 0; z < Chunk.Size; z += step)
                {
                    if (!IsLodCellSolid(chunk, x, y, z, step)) continue;

                    bool isTop = !IsOccluded(x, z, x, y + step, z);
                    Color col = isTop ? grassColor : dirtColor;

                     if (!IsOccluded(x, z, x, y + step, z)) AddFace(vertices, normals, colors, x, y, z, step, Face.Top, col);
                     if (!IsOccluded(x, z, x + step, y, z)) AddFace(vertices, normals, colors, x, y, z, step, Face.Right, col);
                     if (!IsOccluded(x, z, x - step, y, z)) AddFace(vertices, normals, colors, x, y, z, step, Face.Left, col);
                     if (!IsOccluded(x, z, x, y, z + step)) AddFace(vertices, normals, colors, x, y, z, step, Face.Front, col);
                     if (!IsOccluded(x, z, x, y, z - step)) AddFace(vertices, normals, colors, x, y, z, step, Face.Back, col);
               }
            }
        }

        if (vertices.Count == 0) return;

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
        chunk.Model = Raylib.LoadModelFromMesh(mesh);

        unsafe
        {
            chunk.Model.Materials[0].Shader = shader;
        }
        chunk.HasModel = true;
    }

    private enum Face { Top, Bottom, Right, Left, Front, Back }

    private static void AddFace(List<float> verts, List<float> norms, List<byte> cols, int x, int y, int z, int step, Face face, Color color)
    {
        float x0 = x - 0.5f, x1 = x - 0.5f + step;
        float y0 = y - 0.5f, y1 = y - 0.5f + step;
        float z0 = z - 0.5f, z1 = z - 0.5f + step;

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
            verts.Add(p[i].X); verts.Add(p[i].Y); verts.Add(p[i].Z);
            norms.Add(n.X);    norms.Add(n.Y);    norms.Add(n.Z);
            cols.Add(color.R); cols.Add(color.G); cols.Add(color.B); cols.Add(color.A);
        }
    }
}
