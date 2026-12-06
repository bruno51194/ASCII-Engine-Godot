using Godot;
using GlyphEngine.Core;
using GlyphEngine.Rendering;

namespace GlyphEngine.Editor;

internal interface IGlyphImportService
{
    /// <summary>Convierte una imagen de Godot en un recurso de glifos.</summary>
    GlyphAsset Convert(Image image, ConversionSettings settings);
}

internal sealed class GlyphImportService : IGlyphImportService
{
    private readonly IGlyphConverter converter;
    private readonly DefaultAtlas atlas;
    private readonly SourceImageReader reader = new();

    internal GlyphImportService(IGlyphConverter converter, DefaultAtlas? atlas = null)
    {
        ArgumentNullException.ThrowIfNull(converter);
        this.converter = converter;
        this.atlas = atlas ?? new DefaultAtlas();
    }

    /// <inheritdoc />
    public GlyphAsset Convert(Image image, ConversionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(image);
        GlyphGrid grid = this.converter.Convert(this.reader.Read(image),
            settings, this.atlas.Descriptors);
        return new GlyphAsset
        {
            GridSize = new Vector2I(grid.Width, grid.Height),
            Atlas = this.atlas.Texture,
            AtlasSize = this.atlas.Size,
            GlyphIds = grid.Cells.Select(cell => cell.GlyphId).ToArray(),
            Colors = grid.Cells.Select(cell => new Color(cell.Color.Red / 255f, cell.Color.Green / 255f,
                cell.Color.Blue / 255f, cell.Color.Alpha / 255f)).ToArray(),
            Normals = grid.Cells.Select(cell => new Vector3(cell.Normal.X, cell.Normal.Y, cell.Normal.Z)).ToArray()
        };
    }
}
