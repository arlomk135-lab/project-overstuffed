using System.Numerics;
using Raylib_cs;

namespace Overstuffed.world;

public class WorldManager
{
  public const int WorldSizeBlocks = 1024;
  public const int ChunksPerSide = WorldSizeBlocks / Chunk.Size;

  public int Lod0MaxChunks { get; set; } = 6;
  public int Lod1MaxChunks { get; set; } = 16;
  public int Lod2MaxChunks { get; set; } = 32;

  public int RenderDistanceChunks { get; set; } = 64;

  private readonly Chunk[,] _chunks = new Chunk[ChunksPerSide, ChunksPerSide];
  private readonly Shader _shader;
  private readonly int _maxRebuildsPerFrame;

  public WorldManager(Shader shader, int maxRebuildsPerFrame = 32)
  {

    _shader = shader;
    _maxRebuildsPerFrame = maxRebuildsPerFrame;

    int seedX = Random.Shared.Next(0, 10000);
    int seedZ = Random.Shared.Next(0, 10000);

    for (int cx = 0; cx < ChunksPerSide; cx++)
    {
      for(int cz = 0; cz < ChunksPerSide; cz++)
      {
        _chunks[cx, cz] = new Chunk(cx, cz, seedX, seedZ);
      }
    }
  }

  private Chunk? GetChunk(int cx, int cz)
{
    if (cx < 0 || cx >= ChunksPerSide || cz < 0 || cz >= ChunksPerSide)
        return null;
    return _chunks[cx, cz];
}

  public void Update(Vector3 cameraPosition)
  {
    int camChunkX = (int)MathF.Floor(cameraPosition.X / Chunk.Size);
    int camChunkZ = (int)MathF.Floor(cameraPosition.Z / Chunk.Size);

    int rebuildsThisFrame = 0;
    
    for (int cx = 0; cx < ChunksPerSide; cx++)
    {
      for (int cz = 0; cz < ChunksPerSide; cz++)
      {
        Chunk chunk = _chunks[cx, cz];
        int dist = Math.Max(Math.Abs(cx - camChunkX), Math.Abs(cz - camChunkZ));

        if(dist > RenderDistanceChunks)
        {
          if (chunk.HasModel)
          {
            chunk.Unload();
            chunk.CurrentLodStep = -1;

          }
          continue;
        }
        int targetStep;
                if (dist <= Lod0MaxChunks)      targetStep = 1;
                else if (dist <= Lod1MaxChunks) targetStep = 2;
                else if (dist <= Lod2MaxChunks) targetStep = 4;
                else                            targetStep = 8;

                int oldStep = chunk.CurrentLodStep;
                if (oldStep != targetStep && rebuildsThisFrame < _maxRebuildsPerFrame)
                {
                    ChunkMesher.BuildMesh(chunk, 
                                          GetChunk(cx + 1, cz),
                                          GetChunk(cx - 1, cz),
                                          GetChunk(cx, cz + 1),
                                          GetChunk(cx, cz - 1),
                                          _shader,
                                          targetStep);
                    rebuildsThisFrame++;
                    if (oldStep != -1)
                    {
                      GetChunk(cx + 1, cz)?.InvalidateMesh();
                        GetChunk(cx - 1, cz)?.InvalidateMesh();
                        GetChunk(cx, cz + 1)?.InvalidateMesh();
                        GetChunk(cx, cz - 1)?.InvalidateMesh();
                    }
                }
      }
    }}
    public int VisibleChunksDrawn { get; private set; }

    public void Draw(Camera3D camera)
    {
        float aspect = (float)Raylib.GetScreenWidth() / Raylib.GetScreenHeight();
        Frustum frustum = Frustum.FromCamera(camera, aspect, 0.1f, 2000.0f);

        int drawn = 0;

        for (int cx = 0; cx < ChunksPerSide; cx++)
        {
            for (int cz = 0; cz < ChunksPerSide; cz++)
            {
                Chunk chunk = _chunks[cx, cz];
                if (!chunk.HasModel) continue;

                // World-space bounding box of this 16x16x16 chunk
                Vector3 min = new(cx * Chunk.Size - 0.5f, -0.5f, cz * Chunk.Size - 0.5f);
                Vector3 max = new((cx + 1) * Chunk.Size - 0.5f, Chunk.Size - 0.5f, (cz + 1) * Chunk.Size - 0.5f);

                // Skip drawing if completely outside the camera's 6 frustum planes
                if (!frustum.IsBoxVisible(min, max)) continue;

                Vector3 worldPos = new(cx * Chunk.Size, 0, cz * Chunk.Size);
                Raylib.DrawModel(chunk.Model, worldPos, 1f, Color.White);
                drawn++;
            }
        }

        VisibleChunksDrawn = drawn;
    }

    public void Unload()
    {
      for (int cx = 0; cx < ChunksPerSide; cx++)
      {
        for(int cz = 0; cz < ChunksPerSide; cz++)
        {
          _chunks[cx,cz].Unload();
        }
      }
    }
} 



