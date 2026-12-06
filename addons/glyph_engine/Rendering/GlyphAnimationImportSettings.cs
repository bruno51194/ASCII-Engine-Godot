using Godot;

namespace GlyphEngine.Rendering;

/// <summary>Ajustes de origen que permiten regenerar una animación.</summary>
[Tool, GlobalClass]
public partial class GlyphAnimationImportSettings : Resource
{
    /// <summary>Ruta del PNG relativo al proyecto o externa.</summary>
    [Export] public string SourcePath { get; set; } = string.Empty;

    /// <summary>Columnas y filas de la hoja.</summary>
    [Export] public Vector2I Grid { get; set; } = Vector2I.One;

    /// <summary>Margen simétrico a ambos lados de cada eje, en píxeles.</summary>
    [Export] public Vector2I Margin { get; set; }

    /// <summary>Separación entre celdas, en píxeles.</summary>
    [Export] public Vector2I Spacing { get; set; }

    /// <summary>Índice inicial de la hoja, contado desde uno.</summary>
    [Export] public int FirstFrame { get; set; } = 1;

    /// <summary>Número de fotogramas, o cero para usar todos los restantes.</summary>
    [Export] public int FrameLimit { get; set; }

    /// <summary>Número de celdas en el eje largo del fotograma.</summary>
    [Export] public int Resolution { get; set; } = 48;

    /// <summary>Multiplicador de cobertura de tinta.</summary>
    [Export] public float Density { get; set; } = 1;

    /// <summary>Preferencia temporal entre cero y uno.</summary>
    [Export] public float Stability { get; set; }
}
