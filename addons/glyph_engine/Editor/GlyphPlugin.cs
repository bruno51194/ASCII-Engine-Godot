#if TOOLS
using Godot;
using GlyphEngine.Core;

namespace GlyphEngine.Editor;

/// <summary>Registra el panel de importación de Glyph Engine.</summary>
[Tool]
public partial class GlyphPlugin : EditorPlugin
{
    private GlyphImportPanel? panel;

    /// <inheritdoc />
    public override void _EnterTree()
    {
        IGlyphConverter converter = new GlyphConverter();
        DefaultAtlas atlas = new();
        IGlyphImportService importer = new GlyphImportService(converter, atlas);
        this.panel = new GlyphImportPanel(importer, new GlyphSettingsAdvisor(converter, atlas));
        this.AddControlToBottomPanel(this.panel, "Glyph Engine");
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        if (this.panel != null)
        {
            this.RemoveControlFromBottomPanel(this.panel);
            this.panel.QueueFree();
            this.panel = null;
        }
    }
}
#endif
