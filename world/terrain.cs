using System.Numerics;
using Raylib_cs;
namespace Overstuffed.world;

public class Terrain
{
  private const int Size = 16;
  private readonly bool [,,] _blocks = new bool[Size, Size, Size];
  private readonly Model _cubeModel;

  public Terrain(Shader celShader, float scale = 1.5f)
  {
    _cubeModel = Raylib.LoadModelFromMesh(Raylib.GenMeshCube(1f, 1f, 1f));
    unsafe
    {
        _cubeModel.Materials[0].Shader = celShader;
    }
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
  }
  public void Draw()
  {
    for(int x = 0; x < Size; x++)
    {
      for(int y = 0; y < Size; y++)
      {
        for(int z = 0; z < Size; z++)
        {
          if (!_blocks[x, y, z]) continue;

          bool buried = x > 0 && x < Size - 1 && _blocks[x - 1, y, z] && _blocks [x + 1, y, z] &&
                        y > 0 && y < Size - 1 && _blocks[x, y - 1, z] && _blocks[x, y + 1, z] &&
                        z > 0 && z < Size - 1 && _blocks[x, y, z - 1] && _blocks[x, y, z + 1];
          if (!buried)
          {
            bool isTopBlock = (y == Size - 1 || !_blocks[x, y + 1, z]);
            Color color = isTopBlock ? Color.Green : Color.Brown;
            Raylib.DrawModel(_cubeModel, new Vector3(x,y,z), 1f, color);

          }
        }
      }
    }
  }
  public void Unload()
  {
    Raylib.UnloadModel(_cubeModel);
  }
}
