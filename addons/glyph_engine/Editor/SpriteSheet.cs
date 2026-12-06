using Godot;

namespace GlyphEngine.Editor;

internal readonly record struct SpriteSheet(Vector2I Grid, Vector2I Margin, Vector2I Spacing, int FirstFrame, int FrameLimit)
{
    internal const int MaximumFrames = 128;
    internal const int MaximumGridAxis = 128;
    internal const int MaximumInset = 8192;

    internal int FrameCount => this.FrameLimit == 0 ? this.Grid.X * this.Grid.Y - this.FirstFrame + 1 : this.FrameLimit;

    internal string? GetValidationError(Vector2I size)
    {
        int total = this.Grid.X * this.Grid.Y;
        string? error = null;
        if (this.Grid.X is < 1 or > MaximumGridAxis || this.Grid.Y is < 1 or > MaximumGridAxis ||
            this.FirstFrame < 1 || this.FirstFrame > total || this.FrameLimit < 0 ||
            this.FrameCount > MaximumFrames || this.FrameCount > total - this.FirstFrame + 1)
        {
            error = $"El rango debe estar dentro de la hoja y contener entre 1 y {MaximumFrames} fotogramas.";
        }
        else
        {
            Vector2I usable = size - this.Margin * 2 - this.Spacing * (this.Grid - Vector2I.One);
            if (usable.X <= 0 || usable.Y <= 0 || usable.X % this.Grid.X != 0 || usable.Y % this.Grid.Y != 0)
            {
                error = "El área útil debe ser positiva y divisible por las columnas y filas. Revisa el margen y la separación.";
            }
        }

        return error;
    }

    internal Rect2I GetFrameRegion(Vector2I size, int index)
    {
        Vector2I usable = size - this.Margin * 2 - this.Spacing * (this.Grid - Vector2I.One);
        Vector2I frameSize = usable / this.Grid;
        int cellIndex = this.FirstFrame - 1 + index;
        Vector2I cell = new(cellIndex % this.Grid.X, cellIndex / this.Grid.X);
        return new Rect2I(this.Margin + cell * (frameSize + this.Spacing), frameSize);
    }
}
