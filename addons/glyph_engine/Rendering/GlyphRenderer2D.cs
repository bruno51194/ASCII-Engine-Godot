using Godot;

namespace GlyphEngine.Rendering;

/// <summary>Dibuja un recurso estático como un lote de cuadriláteros instanciados.</summary>
[Tool, GlobalClass]
public partial class GlyphRenderer2D : MultiMeshInstance2D
{
    private const float SlotEncodingScale = 255;

    private GlyphAsset? asset;
    private Vector2 cellSize = new(8, 8);

    /// <summary>Recurso que se dibuja a partir del origen local.</summary>
    [Export]
    public GlyphAsset? Asset
    {
        get => this.asset;
        set
        {
            this.asset = value;
            if (this.IsNodeReady())
            {
                this.Rebuild();
            }
        }
    }

    /// <summary>Dimensiones de una celda en coordenadas 2D locales.</summary>
    [Export]
    public Vector2 CellSize
    {
        get => this.cellSize;
        set
        {
            this.cellSize = value;
            if (this.IsNodeReady())
            {
                this.Rebuild();
            }
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        this.Rebuild();
    }

    private void Rebuild()
    {
        GlyphAsset? current = this.asset;
        this.Multimesh = null;
        this.Material = null;
        if (current?.Atlas is Texture2D texture && current.IsValid() && this.cellSize.X > 0 && this.cellSize.Y > 0)
        {
            int instanceCount = Enumerable.Range(0, current.GlyphIds.Length)
                .Count(index => current.GlyphIds[index] >= 0 && current.Colors[index].A > 0);
            MultiMesh mesh = new()
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform2D,
                UseColors = true,
                UseCustomData = true,
                Mesh = new QuadMesh { Size = this.cellSize },
                InstanceCount = instanceCount
            };
            this.FillInstances(mesh, current);
            string scriptPath = (this.GetScript().As<Script>()).ResourcePath;
            string directory = scriptPath.GetBaseDir();
            ShaderMaterial material = new() { Shader = GD.Load<Shader>(directory.PathJoin("glyph_canvas.gdshader")) };
            material.SetShaderParameter("glyph_atlas", texture);
            material.SetShaderParameter("atlas_slots", (Vector2)current.AtlasSize);
            this.Material = material;
            this.Multimesh = mesh;
        }
    }

    private void FillInstances(MultiMesh mesh, GlyphAsset current)
    {
        int instanceIndex = 0;
        for (int index = 0; index < current.GlyphIds.Length; index++)
        {
            int glyphId = current.GlyphIds[index];
            Color color = current.Colors[index];
            if (glyphId >= 0 && color.A > 0)
            {
                int column = index % current.GridSize.X;
                int row = index / current.GridSize.X;
                Vector2 center = new Vector2(column + 0.5f, row + 0.5f) * this.cellSize;
                mesh.SetInstanceTransform2D(instanceIndex, new Transform2D(0, center));
                mesh.SetInstanceColor(instanceIndex, color);
                mesh.SetInstanceCustomData(instanceIndex, new Color(
                    glyphId % current.AtlasSize.X / SlotEncodingScale,
                    glyphId / current.AtlasSize.X / SlotEncodingScale, 0, 0));
                instanceIndex++;
            }
        }
    }
}

