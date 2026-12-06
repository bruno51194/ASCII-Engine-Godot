using Godot;

namespace GlyphEngine.Rendering;

/// <summary>Reproduce un recurso GlyphAnimation sobre una cuadrícula 2D instanciada.</summary>
[GlobalClass]
public partial class GlyphAnimationPlayer2D : Node2D
{
    private readonly GlyphRenderer2D renderer = new();
    private GlyphAnimation? animation;
    private double elapsed;

    /// <summary>Secuencia que se muestra desde el origen local.</summary>
    [Export]
    public GlyphAnimation? Animation
    {
        get => this.animation;
        set
        {
            this.animation = value;
            this.elapsed = 0;
            if (this.IsNodeReady())
            {
                this.ShowFrame();
            }
        }
    }

    /// <summary>Tamaño local de cada celda.</summary>
    [Export]
    public Vector2 CellSize
    {
        get => this.renderer.CellSize;
        set
        {
            this.renderer.CellSize = value;
            this.UpdatePivot();
        }
    }

    /// <summary>Indica si la reproducción avanza al procesar el nodo.</summary>
    [Export] public bool Playing { get; set; } = true;

    /// <inheritdoc />
    public override void _Ready()
    {
        if (this.renderer.GetParent() == null)
        {
            this.AddChild(this.renderer);
        }

        this.ShowFrame();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (this.Playing && this.animation is { Frames.Count: > 1 } animation)
        {
            double duration = (double)animation.Frames.Count / GetFrameRate(animation);
            this.elapsed = (this.elapsed + delta) % duration;
            this.ShowFrame();
        }
    }

    private void ShowFrame()
    {
        GlyphAsset? frame = null;
        if (this.animation is { Frames.Count: > 0 } animation)
        {
            int index = Math.Min((int)(this.elapsed * GetFrameRate(animation)), animation.Frames.Count - 1);
            frame = animation.Frames[index];
        }

        if (this.renderer.Asset != frame)
        {
            this.renderer.Asset = frame;
            this.UpdatePivot();
        }
    }

    private void UpdatePivot()
    {
        this.renderer.Position = this.animation != null && this.renderer.Asset != null
            ? -this.animation.Pivot * (Vector2)this.renderer.Asset.GridSize * this.renderer.CellSize
            : Vector2.Zero;
    }

    private static int GetFrameRate(GlyphAnimation animation)
    {
        return Math.Clamp(animation.FramesPerSecond, 1, GlyphAnimation.MaximumFramesPerSecond);
    }
}
