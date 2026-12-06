using Godot;

namespace GlyphEngine.Rendering;

/// <summary>Recurso de glifos estáticos con su atlas y los datos de las celdas.</summary>
[Tool, GlobalClass]
public partial class GlyphAsset : Resource
{
    internal const int CurrentVersion = 1;

    /// <summary>Versión del formato de almacenamiento.</summary>
    [Export] public int FormatVersion { get; set; } = CurrentVersion;

    /// <summary>Dimensiones de la cuadrícula en celdas.</summary>
    [Export] public Vector2I GridSize { get; set; }

    /// <summary>Textura de máscaras del atlas.</summary>
    [Export] public Texture2D? Atlas { get; set; }

    /// <summary>Dimensiones del atlas en ranuras.</summary>
    [Export] public Vector2I AtlasSize { get; set; }

    /// <summary>Índices en orden de filas. Menos uno identifica una celda vacía.</summary>
    [Export] public int[] GlyphIds { get; set; } = [];

    /// <summary>Tinta sRGB y opacidad de cada celda.</summary>
    [Export] public Color[] Colors { get; set; } = [];

    /// <summary>Normales unitarias de las celdas con Y hacia abajo.</summary>
    [Export] public Vector3[] Normals { get; set; } = [];

    internal bool IsValid()
    {
        long count = (long)this.GridSize.X * this.GridSize.Y;
        return this.FormatVersion == CurrentVersion && this.Atlas != null &&
            this.AtlasSize.X is > 0 and <= 256 && this.AtlasSize.Y is > 0 and <= 256 &&
            this.GridSize.X > 0 && this.GridSize.Y > 0 &&
            this.GlyphIds.Length == count && this.Colors.Length == count && this.Normals.Length == count &&
            this.GlyphIds.All(id => id >= -1 && id < this.AtlasSize.X * this.AtlasSize.Y);
    }
}
