using Godot;

namespace GlyphEngine.Rendering;

/// <summary>Secuencia de cuadrículas estáticas reproducida a una velocidad constante.</summary>
[Tool, GlobalClass]
public partial class GlyphAnimation : Resource
{
    internal const int MaximumFramesPerSecond = 60;

    /// <summary>Pivote normalizado dentro del fotograma, con el origen en la esquina superior izquierda.</summary>
    [Export] public Vector2 Pivot { get; set; }

    /// <summary>Ajustes para recuperar el PNG y regenerar la secuencia.</summary>
    [Export] public GlyphAnimationImportSettings? ImportSettings { get; set; }

    /// <summary>Fotogramas en orden de reproducción.</summary>
    [Export] public Godot.Collections.Array<GlyphAsset> Frames { get; set; } = new();

    /// <summary>Fotogramas que se reproducen por segundo.</summary>
    [Export(PropertyHint.Range, "1,60,1")] public int FramesPerSecond { get; set; } = 8;
}
