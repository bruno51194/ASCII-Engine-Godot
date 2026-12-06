using System.Numerics;

namespace GlyphEngine.Core;

/// <summary>Convierte imágenes mediante filtrado de área y análisis de gradientes.</summary>
public sealed class GlyphConverter : IGlyphConverter
{
    private const float MinimumInk = 0.035f;
    private const float MaximumInk = 0.75f;
    private const float ShapeWeight = 0.55f;
    private const float NormalStrength = 2;
    private const float StabilityWeight = 0.12f;

    private readonly ConversionValidator validator = new();

    /// <inheritdoc />
    public GlyphGrid Convert(SourceImage source, ConversionSettings settings, IReadOnlyList<GlyphDescriptor> atlas)
    {
        this.validator.Validate(source, settings, atlas);
        int longestAxis = Math.Max(source.Width, source.Height);
        int width = Math.Max(1, (int)Math.Round((double)source.Width * settings.Resolution / longestAxis));
        int height = Math.Max(1, (int)Math.Round((double)source.Height * settings.Resolution / longestAxis));
        List<Sample> samples = new(width * height);
        List<GlyphCell> cells = new(width * height);

        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                samples.Add(SampleArea(source, column, row, width, height));
            }
        }

        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                cells.Add(BuildCell(samples, new GridPosition(column, row, width, height), settings, atlas));
            }
        }

        return new GlyphGrid(width, height, cells.AsReadOnly());
    }

    private static Sample SampleArea(SourceImage source, int column, int row, int width, int height)
    {
        double left = (double)column * source.Width / width;
        double right = (double)(column + 1) * source.Width / width;
        double top = (double)row * source.Height / height;
        double bottom = (double)(row + 1) * source.Height / height;
        Vector3 color = Vector3.Zero;
        float opacity = 0;

        for (int y = (int)top; y < Math.Ceiling(bottom); y++)
        {
            double overlapY = Math.Min(y + 1, bottom) - Math.Max(y, top);
            for (int x = (int)left; x < Math.Ceiling(right); x++)
            {
                double overlapX = Math.Min(x + 1, right) - Math.Max(x, left);
                Rgba32 pixel = source.Pixels[y * source.Width + x];
                float weight = (float)(overlapX * overlapY) * (pixel.Alpha / 255f);
                if (weight > 0)
                {
                    color += new Vector3(ToLinear(pixel.Red), ToLinear(pixel.Green), ToLinear(pixel.Blue)) * weight;
                    opacity += weight;
                }
            }
        }

        Vector3 linear = opacity > 0 ? color / opacity : Vector3.Zero;
        float alpha = opacity / (float)((right - left) * (bottom - top));
        return new Sample(linear, alpha);
    }

    private static GlyphCell BuildCell(IReadOnlyList<Sample> samples, GridPosition position, ConversionSettings settings, IReadOnlyList<GlyphDescriptor> atlas)
    {
        Sample center = GetSample(samples, position, 0, 0);
        byte alpha = ToByte(center.Alpha);
        GlyphCell cell = new(-1, default, Vector3.UnitZ);
        if (alpha > 0)
        {
            Vector2 silhouette = Gradient(samples, position, center, true);
            Vector2 detail = Gradient(samples, position, center, false);
            Vector2 edge = silhouette.LengthSquared() >= detail.LengthSquared() ? silhouette : detail;
            float target = Math.Clamp((MinimumInk + center.Luminance * (MaximumInk - MinimumInk)) * settings.Density, 0, 1);
            int previousId = settings.PreviousGlyphs?.Count == (long)position.Width * position.Height
                ? settings.PreviousGlyphs[position.Row * position.Width + position.Column]
                : -1;
            int glyphId = SelectGlyph(atlas, target, edge, previousId, settings.Stability);
            Vector3 normal = Vector3.Normalize(new Vector3(-detail * NormalStrength, 1));
            Vector3 color = center.Color;
            cell = new GlyphCell(glyphId, new Rgba32(ToSrgb(color.X), ToSrgb(color.Y), ToSrgb(color.Z), alpha), normal);
        }

        return cell;
    }

    private static Vector2 Gradient(IReadOnlyList<Sample> samples, GridPosition position, Sample center, bool silhouette)
    {
        Vector2 gradient = Vector2.Zero;
        for (int offset = -1; offset <= 1; offset++)
        {
            float weight = offset == 0 ? 2 : 1;
            Sample left = GetSample(samples, position, -1, offset);
            Sample right = GetSample(samples, position, 1, offset);
            Sample top = GetSample(samples, position, offset, -1);
            Sample bottom = GetSample(samples, position, offset, 1);
            gradient += new Vector2(
                SampleSignal(right, center, silhouette) - SampleSignal(left, center, silhouette),
                SampleSignal(bottom, center, silhouette) - SampleSignal(top, center, silhouette)) * weight;
        }

        return gradient / 4;
    }

    private static float SampleSignal(Sample sample, Sample center, bool silhouette)
    {
        return silhouette ? sample.Alpha : center.Luminance + (sample.Luminance - center.Luminance) * sample.Alpha;
    }

    private static Sample GetSample(IReadOnlyList<Sample> samples, GridPosition position, int offsetX, int offsetY)
    {
        int x = Math.Clamp(position.Column + offsetX, 0, position.Width - 1);
        int y = Math.Clamp(position.Row + offsetY, 0, position.Height - 1);
        return samples[y * position.Width + x];
    }

    private static int SelectGlyph(IReadOnlyList<GlyphDescriptor> atlas, float target, Vector2 edge, int previousId, float stability)
    {
        float magnitudeSquared = edge.LengthSquared();
        Vector2 orientation = magnitudeSquared > 0 ? new Vector2(
            edge.X * edge.X - edge.Y * edge.Y, 2 * edge.X * edge.Y) / magnitudeSquared : Vector2.Zero;
        float weight = ShapeWeight * Math.Min(1, MathF.Sqrt(magnitudeSquared));
        float bestScore = float.PositiveInfinity;
        int bestId = int.MaxValue;
        foreach (GlyphDescriptor glyph in atlas)
        {
            float score = Math.Abs(glyph.Coverage - target) - weight * Vector2.Dot(orientation, glyph.Orientation);
            if (glyph.Id == previousId)
            {
                score -= StabilityWeight * stability * (1 - Math.Min(1, MathF.Sqrt(magnitudeSquared)));
            }

            if (score < bestScore || (score == bestScore && glyph.Id < bestId))
            {
                bestId = glyph.Id;
                bestScore = score;
            }
        }

        return bestId;
    }

    private static float ToLinear(byte value)
    {
        float srgb = value / 255f;
        return srgb <= 0.04045f ? srgb / 12.92f : MathF.Pow((srgb + 0.055f) / 1.055f, 2.4f);
    }

    private static byte ToSrgb(float linear)
    {
        float srgb = linear <= 0.0031308f ? linear * 12.92f : 1.055f * MathF.Pow(linear, 1f / 2.4f) - 0.055f;
        return ToByte(srgb);
    }

    private static byte ToByte(float value)
    {
        return (byte)Math.Clamp(MathF.Round(value * 255), 0, 255);
    }

    private readonly record struct GridPosition(int Column, int Row, int Width, int Height);

    private readonly record struct Sample(Vector3 Color, float Alpha)
    {
        internal float Luminance => Vector3.Dot(this.Color, new Vector3(0.2126f, 0.7152f, 0.0722f));
    }
}
