
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Raylib_cs;

namespace Overstuffed.world;

public static class ChunkMesher
{
    private enum Face
    {
        Top,
        Right,
        Left,
        Front,
        Back
    }

    private static bool IsLodCellSolid(
        Chunk chunk, int x, int y, int z, int step)
    {
        for (int dx = 0; dx < step; dx++)
        for (int dy = 0; dy < step; dy++)
        for (int dz = 0; dz < step; dz++)
        {
            if (chunk.IsSolid(x + dx, y + dy, z + dz))
                return true;
        }

        return false;
    }

    private static bool IsOccluded(
        Chunk chunk,
        Chunk? east, Chunk? west,
        Chunk? south, Chunk? north,
        int nx, int ny, int nz,
        int step)
    {
        if (ny >= Chunk.Size)
            return false;

        if (ny < 0)
            return true;

        if (nx >= 0 && nx < Chunk.Size &&
            nz >= 0 && nz < Chunk.Size)
        {
            return IsLodCellSolid(chunk, nx, ny, nz, step);
        }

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

        if (target == null || target.CurrentLodStep != step)
            return false;

        return IsLodCellSolid(target, bx, ny, bz, step);
    }

    public static void BuildMesh(
        Chunk chunk,
        Chunk? east,
        Chunk? west,
        Chunk? south,
        Chunk? north,
        Shader shader,
        int step = 1)
    {
        if (chunk.HasModel && chunk.CurrentLodStep == step)
            return;

        chunk.Unload();
        chunk.CurrentLodStep = step;

        List<float> vertices = new();
        List<float> normals = new();
        List<byte> colors = new();

        Color grassColor = new(92, 214, 112, 255);
        Color dirtColor = new(186, 122, 82, 255);

        BuildGreedyFaces(
            chunk, east, west, south, north,
            step, vertices, normals, colors,
            grassColor, dirtColor);

        if (vertices.Count == 0)
            return;

        Mesh mesh = new()
        {
            VertexCount = vertices.Count / 3,
            TriangleCount = vertices.Count / 9
        };

        unsafe
        {
            mesh.Vertices = (float*)NativeMemory.Alloc(
                (nuint)(vertices.Count * sizeof(float)));

            mesh.Normals = (float*)NativeMemory.Alloc(
                (nuint)(normals.Count * sizeof(float)));

            mesh.Colors = (byte*)NativeMemory.Alloc(
                (nuint)(colors.Count * sizeof(byte)));

            CollectionsMarshal.AsSpan(vertices).CopyTo(
                new Span<float>(mesh.Vertices, vertices.Count));

            CollectionsMarshal.AsSpan(normals).CopyTo(
                new Span<float>(mesh.Normals, normals.Count));

            CollectionsMarshal.AsSpan(colors).CopyTo(
                new Span<byte>(mesh.Colors, colors.Count));
        }

        Raylib.UploadMesh(ref mesh, false);
        Console.WriteLine($"Triangles: {mesh.TriangleCount}");
        chunk.Model = Raylib.LoadModelFromMesh(mesh);

        unsafe
        {
            chunk.Model.Materials[0].Shader = shader;
        }

        chunk.HasModel = true;
    }

    private static void BuildGreedyFaces(
        Chunk chunk,
        Chunk? east, Chunk? west,
        Chunk? south, Chunk? north,
        int step,
        List<float> vertices,
        List<float> normals,
        List<byte> colors,
        Color grassColor,
        Color dirtColor)
    {
        int cells = Chunk.Size / step;

        Face[] faces =
        {
            Face.Top,
            Face.Right,
            Face.Left,
            Face.Front,
            Face.Back
        };

        foreach (Face face in faces)
        {
            // Each plane gets its own 2D mask.
            for (int plane = 0; plane < cells; plane++)
            {
                byte[,] mask = new byte[cells, cells];

                // 0 = no face
                // 1 = grass-colored face
                // 2 = dirt-colored face

                for (int v = 0; v < cells; v++)
                {
                    for (int u = 0; u < cells; u++)
                    {
                        // Convert 2D mask coordinates into 3D chunk coordinates.
                        (int x, int y, int z) = face switch
                        {
                            Face.Top =>
                                (u * step, plane * step, v * step),

                            Face.Right or Face.Left =>
                                (plane * step, v * step, u * step),

                            Face.Front or Face.Back =>
                                (u * step, v * step, plane * step),

                            _ => throw new ArgumentOutOfRangeException()
                        };

                        if (!IsLodCellSolid(chunk, x, y, z, step))
                            continue;

                        // Find the neighboring cell in this face's direction.
                        (int nx, int ny, int nz) = face switch
                        {
                            Face.Top =>
                                (x, y + step, z),

                            Face.Right =>
                                (x + step, y, z),

                            Face.Left =>
                                (x - step, y, z),

                            Face.Front =>
                                (x, y, z + step),

                            Face.Back =>
                                (x, y, z - step),

                            _ => throw new ArgumentOutOfRangeException()
                        };

                        if (IsOccluded(
                            chunk, east, west, south, north,
                            nx, ny, nz, step))
                        {
                            continue;
                        }

                        // Preserve the original mesher's color rule:
                        // exposed tops are grass-colored; other faces
                        // inherit the cell's top-exposure color.
                        bool isTop = !IsOccluded(
                            chunk, east, west, south, north,
                            x, y + step, z, step);

                        mask[u, v] = isTop ? (byte)1 : (byte)2;
                    }
                }

                // Greedily merge matching mask entries.
                for (int v = 0; v < cells; v++)
                {
                    for (int u = 0; u < cells; u++)
                    {
                        byte key = mask[u, v];

                        if (key == 0)
                            continue;

                        // First expand horizontally.
                        int width = 1;

                        while (u + width < cells &&
                               mask[u + width, v] == key)
                        {
                            width++;
                        }

                        // Then expand vertically.
                        // Every cell across the width must match.
                        int height = 1;

                        bool canExpand = true;

                        while (v + height < cells && canExpand)
                        {
                            for (int i = 0; i < width; i++)
                            {
                                if (mask[u + i, v + height] != key)
                                {
                                    canExpand = false;
                                    break;
                                }
                            }

                            if (canExpand)
                                height++;
                        }

                        // Mark the rectangle as processed.
                        for (int dy = 0; dy < height; dy++)
                        {
                            for (int dx = 0; dx < width; dx++)
                            {
                                mask[u + dx, v + dy] = 0;
                            }
                        }

                        Color color = key == 1
                            ? grassColor
                            : dirtColor;

                        AddGreedyQuad(
                            vertices, normals, colors,
                            face, plane, u, v,
                            width, height, step, color);
                    }
                }
            }
        }
    }

    private static void AddGreedyQuad(
        List<float> verts,
        List<float> norms,
        List<byte> cols,
        Face face,
        int plane,
        int u,
        int v,
        int width,
        int height,
        int step,
        Color color)
    {
        Vector3 normal;

        Vector3[] points;

        switch (face)
        {
            case Face.Top:
            {
                float x0 = u * step - 0.5f;
                float x1 = x0 + width * step;

                float z0 = v * step - 0.5f;
                float z1 = z0 + height * step;

                float y = plane * step - 0.5f + step;

                normal = new Vector3(0, 1, 0);

                points = new[]
                {
                    new Vector3(x0, y, z1),
                    new Vector3(x1, y, z1),
                    new Vector3(x1, y, z0),
                    new Vector3(x0, y, z0)
                };

                break;
            }

            case Face.Right:
            {
                float x = plane * step - 0.5f + step;

                float y0 = v * step - 0.5f;
                float y1 = y0 + height * step;

                float z0 = u * step - 0.5f;
                float z1 = z0 + width * step;

                normal = new Vector3(1, 0, 0);

                points = new[]
                {
                    new Vector3(x, y0, z1),
                    new Vector3(x, y0, z0),
                    new Vector3(x, y1, z0),
                    new Vector3(x, y1, z1)
                };

                break;
            }

            case Face.Left:
            {
                float x = plane * step - 0.5f;

                float y0 = v * step - 0.5f;
                float y1 = y0 + height * step;

                float z0 = u * step - 0.5f;
                float z1 = z0 + width * step;

                normal = new Vector3(-1, 0, 0);

                points = new[]
                {
                    new Vector3(x, y0, z0),
                    new Vector3(x, y0, z1),
                    new Vector3(x, y1, z1),
                    new Vector3(x, y1, z0)
                };

                break;
            }

            case Face.Front:
            {
                float x0 = u * step - 0.5f;
                float x1 = x0 + width * step;

                float y0 = v * step - 0.5f;
                float y1 = y0 + height * step;

                float z = plane * step - 0.5f + step;

                normal = new Vector3(0, 0, 1);

                points = new[]
                {
                    new Vector3(x0, y0, z),
                    new Vector3(x1, y0, z),
                    new Vector3(x1, y1, z),
                    new Vector3(x0, y1, z)
                };

                break;
            }

            case Face.Back:
            {
                float x0 = u * step - 0.5f;
                float x1 = x0 + width * step;

                float y0 = v * step - 0.5f;
                float y1 = y0 + height * step;

                float z = plane * step - 0.5f;

                normal = new Vector3(0, 0, -1);

                points = new[]
                {
                    new Vector3(x1, y0, z),
                    new Vector3(x0, y0, z),
                    new Vector3(x0, y1, z),
                    new Vector3(x1, y1, z)
                };

                break;
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(face));
        }

        // Two triangles make one quad.
        int[] indices = { 0, 1, 2, 0, 2, 3 };

        foreach (int index in indices)
        {
            verts.Add(points[index].X);
            verts.Add(points[index].Y);
            verts.Add(points[index].Z);

            norms.Add(normal.X);
            norms.Add(normal.Y);
            norms.Add(normal.Z);

            cols.Add(color.R);
            cols.Add(color.G);
            cols.Add(color.B);
            cols.Add(color.A);
        }
    }
}

