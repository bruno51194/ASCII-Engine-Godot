using Godot;
using GlyphEngine.Core;
using NumericsVector = System.Numerics.Vector2;

namespace GlyphEngine.Editor;

internal sealed class DefaultAtlas
{
    private const int TileSize = 8;
    private const int Columns = 4;
    private const int Rows = 4;
    private const int PatternSize = 4;
    private static readonly IReadOnlyList<int> OrderedPattern = new List<int> { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    private static readonly IReadOnlyList<int> Thresholds = new List<int> { 1, 2, 4, 6, 8, 10, 12, 16 };

    internal Vector2I Size { get; } = new(Columns, Rows);
    internal ImageTexture Texture { get; }
    internal byte[] MaskPixels { get; }
    internal Vector2I PixelSize => this.Size * TileSize;
    internal IReadOnlyList<GlyphDescriptor> Descriptors { get; }

    internal DefaultAtlas()
    {
        using Image atlas = Image.CreateEmpty(Columns * TileSize, Rows * TileSize, false, Image.Format.Rgba8);
        List<GlyphDescriptor> descriptors = new(Columns * Rows);
        for (int id = 0; id < Columns * Rows; id++)
        {
            int inkPixels = 0;
            NumericsVector orientation = NumericsVector.Zero;
            float gradientEnergy = 0;
            for (int y = 0; y < TileSize; y++)
            {
                for (int x = 0; x < TileSize; x++)
                {
                    bool ink = HasInk(id, x, y);
                    inkPixels += ink ? 1 : 0;
                    atlas.SetPixel(id % Columns * TileSize + x, id / Columns * TileSize + y,
                        ink ? Colors.White : Colors.Transparent);
                    float dx = (HasInk(id, x + 1, y) ? 1 : 0) - (HasInk(id, x - 1, y) ? 1 : 0);
                    float dy = (HasInk(id, x, y + 1) ? 1 : 0) - (HasInk(id, x, y - 1) ? 1 : 0);
                    orientation += new NumericsVector(dx * dx - dy * dy, 2 * dx * dy);
                    gradientEnergy += dx * dx + dy * dy;
                }
            }

            descriptors.Add(new GlyphDescriptor(id, (float)inkPixels / (TileSize * TileSize),
                gradientEnergy > 0 ? orientation / gradientEnergy : NumericsVector.Zero));
        }

        this.MaskPixels = atlas.GetData();
        this.Texture = ImageTexture.CreateFromImage(atlas);
        this.Descriptors = descriptors.AsReadOnly();
    }

    private static bool HasInk(int id, int x, int y)
    {
        int middle = TileSize / 2;
        int diagonal = TileSize - 1 - y;
        bool ink = false;
        if (x >= 0 && x < TileSize && y >= 0 && y < TileSize)
        {
            int rank = OrderedPattern[y % PatternSize * PatternSize + x % PatternSize];
            ink = id switch
            {
                < 8 => rank < Thresholds[id],
                8 => x == middle,
                9 => y == middle,
                10 => x == y,
                11 => x == diagonal,
                12 => x == middle || x == middle - 1,
                13 => y == middle || y == middle - 1,
                14 => Math.Abs(x - y) <= 1,
                _ => Math.Abs(x - diagonal) <= 1
            };
        }

        return ink;
    }
}

