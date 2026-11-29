using Raylib_cs;

namespace Overstuffed.world;

public class Chunk
{
    public const int Size = 16;
    public readonly int ChunkX;
    public readonly int ChunkZ;
    public int CurrentLodStep { get; set; } = -1;
    public Model Model;
    public bool HasModel = false;

    private readonly bool[,,] _blocks = new bool[Size, Size, Size];

    public Chunk(int chunkX, int chunkZ, int seedX, int seedZ, float scale = 1.5f)
    {
        ChunkX = chunkX;
        ChunkZ = chunkZ;

        int worldOffsetX = seedX + (chunkX * Size);
        int worldOffsetZ = seedZ + (chunkZ * Size);

        Image noise = Raylib.GenImagePerlinNoise(Size, Size, worldOffsetX, worldOffsetZ, scale);

        for (int x = 0; x < Size; x++)
        {
            for (int z = 0; z < Size; z++)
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
    }

    public bool IsSolid(int x, int y, int z)
    {
        if (x < 0 || x >= Size || y < 0 || y >= Size || z < 0 || z >= Size)
            return false;
        return _blocks[x, y, z];
    }

    public void InvalidateMesh()
    {
      CurrentLodStep = -1;
    }

    public void Unload()
    {
        if (HasModel)
        {
            Raylib.UnloadModel(Model);
            HasModel = false;
        }
    }
}
