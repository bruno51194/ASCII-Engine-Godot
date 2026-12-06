using Godot;
using GlyphEngine.Core;

namespace GlyphEngine.Editor;

internal interface IGlyphSettingsAdvisor
{
    /// <summary>Compara conversiones y devuelve una sugerencia común para los fotogramas visibles.</summary>
    ConversionSettings? Suggest(IReadOnlyList<Image> frames, Vector2 availablePixels, int maximumCellsPerFrame);
}

internal sealed class GlyphSettingsAdvisor : IGlyphSettingsAdvisor
{
    private const int MaximumEvaluationSide = 256;
    private const int BlockSide = 4;
    private const float MinimumReadableCell = 4;
    private const float ReadabilityWeight = 0.08f;
    private const float SilhouetteWeight = 0.4f;
    private const float DensityWeight = 0.02f;
    private const float MissingInkWeight = 0.15f;
    private const float MinimumInkRatio = 0.25f;
    private static readonly IReadOnlyList<int> Resolutions = new List<int> { 8, 16, 24, 32, 48, 64, 96, 128 };
    private static readonly IReadOnlyList<float> Densities = new List<float> { 0.55f, 0.8f, 1, 1.3f, 1.65f, 2 };
    private readonly IGlyphConverter converter;
    private readonly DefaultAtlas atlas;
    private readonly SourceImageReader reader = new();

    internal GlyphSettingsAdvisor(IGlyphConverter converter, DefaultAtlas atlas)
    {
        ArgumentNullException.ThrowIfNull(converter);
        ArgumentNullException.ThrowIfNull(atlas);
        this.converter = converter;
        this.atlas = atlas;
    }

    /// <inheritdoc />
    public ConversionSettings? Suggest(IReadOnlyList<Image> frames, Vector2 availablePixels, int maximumCellsPerFrame)
    {
        ArgumentNullException.ThrowIfNull(frames);
        ConversionSettings? suggested = null;
        if (frames.Count > 0 && availablePixels.X > 0 && availablePixels.Y > 0 && maximumCellsPerFrame > 0)
        {
            Vector2 frameSize = (Vector2)frames[0].GetSize();
            float screenScale = Math.Min(availablePixels.X / frameSize.X, availablePixels.Y / frameSize.Y);
            Vector2 screenSize = frameSize * screenScale;
            float longestScreenSide = Math.Max(screenSize.X, screenSize.Y);
            Vector2 evaluationSize = screenSize * Math.Min(1, MaximumEvaluationSide / longestScreenSide);
            Vector2I pixels = new(Math.Max(1, (int)Math.Round(evaluationSize.X)), Math.Max(1, (int)Math.Round(evaluationSize.Y)));
            int maxResolution = GetMaximumResolution(frameSize, longestScreenSide, maximumCellsPerFrame);
            suggested = this.CompareCandidates(frames, pixels, screenSize, maxResolution);
        }

        return suggested;
    }

    private ConversionSettings? CompareCandidates(IReadOnlyList<Image> frames, Vector2I pixels, Vector2 screenSize, int maxResolution)
    {
        List<Sample> samples = new(frames.Count);
        ConversionSettings? best = null;
        double bestScore = double.PositiveInfinity;
        foreach (Image frame in frames.Where(frame => !frame.IsInvisible()))
        {
            samples.Add(new Sample(frame, pixels, this.reader));
        }

        if (samples.Count > 0)
        {
            AtlasMask mask = new(this.atlas);
            IEnumerable<int> resolutions = Resolutions.Where(value => value <= maxResolution).Append(maxResolution).Distinct();
            foreach (int resolution in resolutions)
            {
                foreach (float density in Densities)
                {
                    ConversionSettings settings = new(resolution, density);
                    double score = 0;
                    foreach (Sample sample in samples)
                    {
                        GlyphGrid grid = this.converter.Convert(sample.Source, settings, this.atlas.Descriptors);
                        score += Score(sample, grid, mask, screenSize);
                    }

                    score = score / samples.Count + DensityWeight * Math.Abs(1 - density);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = settings;
                    }
                }
            }
        }

        return best;
    }

    private static int GetMaximumResolution(Vector2 size, float screenSide, int maximumCellsPerFrame)
    {
        float longest = Math.Max(size.X, size.Y);
        float shortest = Math.Min(size.X, size.Y);
        int upperBound = Math.Min((int)longest, ConversionValidator.MaximumResolution);
        int limit = Math.Clamp((int)(screenSide / 2), 1, upperBound);
        while (limit * Math.Max(1, (int)Math.Round(shortest * limit / longest)) > maximumCellsPerFrame)
        {
            limit--;
        }

        return limit;
    }

    private static double Score(Sample sample, GlyphGrid grid, AtlasMask mask, Vector2 screenSize)
    {
        Vector2I pixels = sample.Pixels;
        double shapeError = 0;
        double appearanceError = 0;
        float sourceOpacity = 0;
        float inkOpacity = 0;

        for (int blockY = 0; blockY < pixels.Y; blockY += BlockSide)
        {
            int bottom = Math.Min(blockY + BlockSide, pixels.Y);
            for (int blockX = 0; blockX < pixels.X; blockX += BlockSide)
            {
                int right = Math.Min(blockX + BlockSide, pixels.X);
                Vector3 reference = Vector3.Zero;
                Vector3 rendered = Vector3.Zero;
                for (int y = blockY; y < bottom; y++)
                {
                    for (int x = blockX; x < right; x++)
                    {
                        int offset = (y * pixels.X + x) * 4;
                        float alpha = sample.Reference[offset + 3] / 255f;
                        float u = (x + 0.5f) * grid.Width / pixels.X;
                        float v = (y + 0.5f) * grid.Height / pixels.Y;
                        int column = (int)u;
                        int row = (int)v;
                        GlyphCell cell = grid.Cells[row * grid.Width + column];
                        Rgba32 color = cell.Color;
                        float coverage = color.Alpha / 255f;
                        float ink = cell.GlyphId >= 0 ? coverage * mask.Sample(cell.GlyphId, u - column, v - row) : 0;
                        reference += new Vector3(sample.Reference[offset], sample.Reference[offset + 1], sample.Reference[offset + 2]) * (alpha / 255f);
                        rendered += new Vector3(color.Red, color.Green, color.Blue) * (ink / 255f);
                        sourceOpacity += alpha;
                        inkOpacity += ink;
                        shapeError += Math.Abs(alpha - coverage);
                    }
                }

                appearanceError += (reference - rendered).Length() / Math.Sqrt(3);
            }
        }

        float smallestCell = Math.Min(screenSize.X / grid.Width, screenSize.Y / grid.Height);
        double tinyCellPenalty = ReadabilityWeight * Math.Max(0, 1 - smallestCell / MinimumReadableCell);
        double opacity = Math.Max(sourceOpacity, 1);
        double missingInk = MissingInkWeight * Math.Max(0, MinimumInkRatio - inkOpacity / opacity);
        return (appearanceError + SilhouetteWeight * shapeError) / opacity + tinyCellPenalty + missingInk;
    }

    private sealed class Sample
    {
        internal Vector2I Pixels { get; }
        internal byte[] Reference { get; }
        internal SourceImage Source { get; }

        internal Sample(Image frame, Vector2I pixels, SourceImageReader reader)
        {
            this.Pixels = pixels;
            using Image reference = (Image)frame.Duplicate();
            reference.Convert(Image.Format.Rgba8);
            float scale = Math.Min(1, (float)MaximumEvaluationSide / Math.Max(frame.GetWidth(), frame.GetHeight()));
            using Image scoringSource = (Image)reference.Duplicate();
            if (scale < 1)
            {
                scoringSource.Resize(Math.Max(1, (int)Math.Round(frame.GetWidth() * scale)),
                    Math.Max(1, (int)Math.Round(frame.GetHeight() * scale)), Image.Interpolation.Lanczos);
            }

            this.Source = reader.Read(scoringSource);
            reference.Resize(pixels.X, pixels.Y, Image.Interpolation.Lanczos);
            this.Reference = reference.GetData();
        }
    }

    private sealed class AtlasMask
    {
        private readonly byte[] pixels;
        private readonly Vector2I tile;
        private readonly int width;
        private readonly int columns;

        internal AtlasMask(DefaultAtlas atlas)
        {
            this.pixels = atlas.MaskPixels;
            this.width = atlas.PixelSize.X;
            this.columns = atlas.Size.X;
            this.tile = atlas.PixelSize / atlas.Size;
        }

        internal float Sample(int id, float u, float v)
        {
            int x = id % this.columns * this.tile.X + (int)(0.5f + u * (this.tile.X - 1));
            int y = id / this.columns * this.tile.Y + (int)(0.5f + v * (this.tile.Y - 1));
            return this.pixels[(y * this.width + x) * 4 + 3] / 255f;
        }
    }
}
