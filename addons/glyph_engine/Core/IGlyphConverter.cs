namespace GlyphEngine.Core;

/// <summary>Convierte muestras RGBA y métricas de atlas en una cuadrícula estática.</summary>
public interface IGlyphConverter
{
    /// <summary>Genera una cuadrícula determinista con la proporción de la fuente.</summary>
    /// <param name="source">Imagen de origen.</param>
    /// <param name="settings">Resolución y densidad.</param>
    /// <param name="atlas">Métricas de las máscaras disponibles.</param>
    /// <returns>Cuadrícula lista para almacenar o dibujar.</returns>
    /// <exception cref="ArgumentException">La imagen, los ajustes o el atlas son inválidos.</exception>
    GlyphGrid Convert(SourceImage source, ConversionSettings settings, IReadOnlyList<GlyphDescriptor> atlas);
}
