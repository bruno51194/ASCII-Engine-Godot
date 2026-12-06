using System.Numerics;

namespace GlyphEngine.Core;

/// <summary>Representa un píxel sRGB con alfa recto.</summary>
/// <param name="Red">Canal rojo.</param>
/// <param name="Green">Canal verde.</param>
/// <param name="Blue">Canal azul.</param>
/// <param name="Alpha">Opacidad.</param>
public readonly record struct Rgba32(byte Red, byte Green, byte Blue, byte Alpha);

/// <summary>Describe la cobertura de tinta y la orientación del gradiente de una máscara.</summary>
/// <param name="Id">Índice de la máscara en el atlas.</param>
/// <param name="Coverage">Fracción de tinta entre cero y uno.</param>
/// <param name="Orientation">Orientación de frecuencia doble, de longitud máxima uno.</param>
public readonly record struct GlyphDescriptor(int Id, float Coverage, Vector2 Orientation);

/// <summary>Describe una celda estática.</summary>
/// <param name="GlyphId">Índice de atlas, o menos uno para una celda vacía.</param>
/// <param name="Color">Tinta en sRGB y opacidad media del área.</param>
/// <param name="Normal">Normal unitaria con X hacia la derecha e Y hacia abajo.</param>
public readonly record struct GlyphCell(int GlyphId, Rgba32 Color, Vector3 Normal);

/// <summary>Contiene las celdas en orden de filas, desde arriba a la izquierda.</summary>
/// <param name="Width">Columnas.</param>
/// <param name="Height">Filas.</param>
/// <param name="Cells">Celdas de la cuadrícula.</param>
public sealed record GlyphGrid(int Width, int Height, IReadOnlyList<GlyphCell> Cells);

/// <summary>Contiene los píxeles de la fuente y sus dimensiones.</summary>
/// <param name="Width">Ancho de la fuente en píxeles.</param>
/// <param name="Height">Alto de la fuente en píxeles.</param>
/// <param name="Pixels">Píxeles en orden de filas.</param>
public sealed record SourceImage(int Width, int Height, IReadOnlyList<Rgba32> Pixels);

/// <summary>Configura el muestreo y la selección.</summary>
/// <param name="Resolution">Número de celdas en el eje más largo.</param>
/// <param name="Density">Multiplicador de cobertura de tinta.</param>
/// <param name="Stability">Preferencia temporal entre cero y uno.</param>
/// <param name="PreviousGlyphs">Índices del fotograma anterior en orden de celdas.</param>
public readonly record struct ConversionSettings(int Resolution, float Density, float Stability = 0, IReadOnlyList<int>? PreviousGlyphs = null);
