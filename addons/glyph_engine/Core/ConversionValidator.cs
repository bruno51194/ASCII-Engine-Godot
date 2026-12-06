namespace GlyphEngine.Core;

internal sealed class ConversionValidator
{
    internal const int MaximumResolution = 256;
    internal const float MaximumDensity = 2;

    internal void Validate(SourceImage source, ConversionSettings settings, IReadOnlyList<GlyphDescriptor> atlas)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(source.Pixels);
        ArgumentNullException.ThrowIfNull(atlas);

        if (source.Width <= 0 || source.Height <= 0 || (long)source.Width * source.Height != source.Pixels.Count)
        {
            throw new ArgumentException("Las dimensiones no coinciden con los píxeles.", nameof(source));
        }

        if (settings.Resolution is < 1 or > MaximumResolution ||
            !float.IsFinite(settings.Stability) || settings.Stability is < 0 or > 1 || !float.IsFinite(settings.Density) || settings.Density is <= 0 or > MaximumDensity)
        {
            throw new ArgumentException("La resolución o la densidad están fuera del rango permitido.", nameof(settings));
        }

        if (atlas.Count == 0 || atlas.Any(glyph => glyph.Id < 0 ||
            !float.IsFinite(glyph.Coverage) || glyph.Coverage is <= 0 or > 1 ||
            !float.IsFinite(glyph.Orientation.LengthSquared()) || glyph.Orientation.LengthSquared() > 1.001f) ||
            atlas.Select(glyph => glyph.Id).Distinct().Count() != atlas.Count)
        {
            throw new ArgumentException("El atlas requiere identificadores únicos y métricas válidas.", nameof(atlas));
        }
    }
}
