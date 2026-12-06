#if TOOLS
using Godot;
using GlyphEngine.Core;
using GlyphEngine.Rendering;

namespace GlyphEngine.Editor;

/// <summary>Compara una fuente PNG con el resultado y guarda el recurso.</summary>
[Tool]
public partial class GlyphImportPanel : VBoxContainer
{
    private const float PreviewMargin = 12;
    private const int MaximumPixels = 16_777_216;
    private const int MaximumAnimationCells = 1_000_000;
    private const int MaximumSuggestionFrames = 3;

    private readonly IGlyphImportService importer;
    private readonly IGlyphSettingsAdvisor advisor;
    private readonly Button suggest = new()
    {
        Text = "Sugerir ajustes",
        Disabled = true,
        TooltipText = "Prueba resoluciones y densidades según el tamaño actual de la vista previa."
    };
    private readonly TextureRect original = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
    };
    private readonly SubViewportContainer preview = new() { Stretch = true };
    private readonly GlyphRenderer2D renderer = new();
    private readonly Label status = new() { Text = "Abre un PNG para empezar." };
    private readonly Button save = new() { Text = "Guardar recurso…", Disabled = true };
    private readonly SpinBox resolution = new() { MinValue = 1, MaxValue = ConversionValidator.MaximumResolution, Value = 48 };
    private readonly SpinBox density = new() { Step = 0.05, MinValue = 0.1, MaxValue = ConversionValidator.MaximumDensity, Value = 1 };
    private readonly Godot.Timer updateTimer = new() { OneShot = true, WaitTime = 0.18 };
    private readonly FileDialog openDialog = new()
    {
        Title = "Abrir PNG",
        Access = FileDialog.AccessEnum.Filesystem,
        FileMode = FileDialog.FileModeEnum.OpenFile,
        Filters = ["*.png ; Imágenes PNG"]
    };
    private readonly FileDialog saveDialog = new()
    {
        Title = "Guardar recurso de glifos",
        Access = FileDialog.AccessEnum.Resources,
        FileMode = FileDialog.FileModeEnum.SaveFile,
        Filters = ["*.tres ; Recursos Godot"]
    };
    private readonly CheckBox sheetMode = new() { Text = "Hoja de sprites" };
    private readonly VBoxContainer sheetSettings = new() { Visible = false };
    private readonly SpinBox marginX = new() { MaxValue = SpriteSheet.MaximumInset };
    private readonly SpinBox marginY = new() { MaxValue = SpriteSheet.MaximumInset };
    private readonly SpinBox spacingX = new() { MaxValue = SpriteSheet.MaximumInset };
    private readonly SpinBox spacingY = new() { MaxValue = SpriteSheet.MaximumInset };
    private readonly SpinBox firstFrame = new() { MinValue = 1, MaxValue = SpriteSheet.MaximumGridAxis * SpriteSheet.MaximumGridAxis, Value = 1 };
    private readonly SpinBox stability = new() { Step = 0.05, MaxValue = 1, Value = 0.35 };
    private readonly SpinBox pivotX = new() { Step = 0.01, MaxValue = 1, Value = 0.5 };
    private readonly SpinBox pivotY = new() { Step = 0.01, MaxValue = 1, Value = 1 };
    private readonly CheckBox showGuide = new() { Text = "Guía de suelo", ButtonPressed = true };
    private readonly HSlider timeline = new() { Step = 1, SizeFlagsHorizontal = SizeFlags.ExpandFill, Editable = false };
    private readonly Button previous = new() { Text = "Anterior", Disabled = true };
    private readonly Button next = new() { Text = "Siguiente", Disabled = true };
    private readonly Button reimport = new() { Text = "Reimportar y guardar", Disabled = true };
    private readonly Control originalGuide = BuildGuide();
    private readonly Control glyphGuide = BuildGuide();
    private readonly FileDialog openAnimationDialog = new()
    {
        Title = "Abrir animación de glifos",
        Access = FileDialog.AccessEnum.Resources,
        FileMode = FileDialog.FileModeEnum.OpenFile,
        Filters = ["*.tres ; Recursos Godot"]
    };
    private readonly SpinBox columns = new() { MinValue = 1, MaxValue = SpriteSheet.MaximumGridAxis, Value = 1 };
    private readonly SpinBox rows = new() { MinValue = 1, MaxValue = SpriteSheet.MaximumGridAxis, Value = 1 };
    private readonly SpinBox frameLimit = new() { MinValue = 0, MaxValue = SpriteSheet.MaximumFrames, Value = 0, TooltipText = "0 usa todas las celdas, de izquierda a derecha por filas." };
    private readonly SpinBox fps = new() { MinValue = 1, MaxValue = GlyphAnimation.MaximumFramesPerSecond, Value = 8 };
    private readonly Button playback = new() { Text = "Pausar", Disabled = true };
    private readonly Label frameCounter = new();
    private readonly AtlasTexture previewFrame = new();
    private Image? source;
    private string sourcePath = string.Empty;
    private string importedResourcePath = string.Empty;
    private bool restoring;
    private Texture2D? sheetTexture;
    private GlyphAnimation? animation;
    private SpriteSheet activeSheet;
    private int frameIndex;
    private double elapsed;

    /// <summary>Crea el panel con el servicio de conversión.</summary>
    /// <param name="importer">Servicio de importación de imágenes.</param>
    /// <param name="advisor">Servicio que compara ajustes de conversión.</param>
    internal GlyphImportPanel(IGlyphImportService importer, IGlyphSettingsAdvisor advisor)
    {
        ArgumentNullException.ThrowIfNull(importer);
        ArgumentNullException.ThrowIfNull(advisor);
        this.importer = importer;
        this.advisor = advisor;
        this.suggest.Pressed += this.SuggestSettings;
        this.CustomMinimumSize = new Vector2(0, 340);
        this.BuildLayout();
        this.openDialog.FileSelected += this.LoadImage;
        this.saveDialog.FileSelected += this.SaveAsset;
        this.resolution.ValueChanged += this.ScheduleConversion;
        this.density.ValueChanged += this.ScheduleConversion;
        this.updateTimer.Timeout += this.ConvertImage;
        this.preview.Resized += this.FitPreview;
        this.original.Resized += this.FitPreview;
        this.marginX.ValueChanged += this.ScheduleConversion;
        this.marginY.ValueChanged += this.ScheduleConversion;
        this.spacingX.ValueChanged += this.ScheduleConversion;
        this.spacingY.ValueChanged += this.ScheduleConversion;
        this.firstFrame.ValueChanged += this.ScheduleConversion;
        this.stability.ValueChanged += this.ScheduleConversion;
        this.pivotX.ValueChanged += this.ChangePivot;
        this.pivotY.ValueChanged += this.ChangePivot;
        this.showGuide.Toggled += this.ToggleGuide;
        this.timeline.ValueChanged += this.Seek;
        this.previous.Pressed += this.PreviousFrame;
        this.next.Pressed += this.NextFrame;
        this.reimport.Pressed += this.ReimportAnimation;
        this.openAnimationDialog.FileSelected += this.OpenAnimation;
        this.sheetMode.Toggled += this.ToggleSheetMode;
        this.columns.ValueChanged += this.ScheduleConversion;
        this.rows.ValueChanged += this.ScheduleConversion;
        this.frameLimit.ValueChanged += this.ScheduleConversion;
        this.fps.ValueChanged += this.ChangeFrameRate;
        this.playback.Pressed += this.TogglePlayback;
        this.SetProcess(false);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        this.source?.Dispose();
        this.source = null;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (this.animation is { Frames.Count: > 1 } animation && this.IsVisibleInTree())
        {
            double duration = (double)animation.Frames.Count / animation.FramesPerSecond;
            this.elapsed = (this.elapsed + delta) % duration;
            int next = Math.Min((int)(this.elapsed * animation.FramesPerSecond), animation.Frames.Count - 1);
            if (next != this.frameIndex)
            {
                this.ShowFrame(next);
            }
        }
    }

    private void BuildLayout()
    {
        HFlowContainer toolbar = new();
        Button open = new() { Text = "Abrir PNG…" };
        open.Pressed += this.ShowOpenDialog;
        this.save.Pressed += this.ShowSaveDialog;
        toolbar.AddChild(open);
        toolbar.AddChild(new Label { Text = "Resolución" });
        toolbar.AddChild(this.resolution);
        toolbar.AddChild(new Label { Text = "Densidad" });
        toolbar.AddChild(this.density);
        toolbar.AddChild(this.suggest);
        toolbar.AddChild(this.save);
        toolbar.AddChild(this.sheetMode);
        Button openAnimation = new() { Text = "Abrir animación…" };
        openAnimation.Pressed += this.ShowAnimationDialog;
        toolbar.AddChild(openAnimation);
        this.AddChild(toolbar);

        HFlowContainer layout = new();
        AddSetting(layout, "Columnas", this.columns);
        AddSetting(layout, "Filas", this.rows);
        AddSetting(layout, "Margen X / Y", this.marginX, this.marginY);
        AddSetting(layout, "Separación X / Y", this.spacingX, this.spacingY);
        AddSetting(layout, "Inicio", this.firstFrame);
        AddSetting(layout, "Cantidad (0 = resto)", this.frameLimit);
        this.sheetSettings.AddChild(layout);

        HFlowContainer motion = new();
        AddSetting(motion, "FPS", this.fps);
        AddSetting(motion, "Estabilidad", this.stability);
        AddSetting(motion, "Pivote X / Y", this.pivotX, this.pivotY);
        motion.AddChild(this.showGuide);
        motion.AddChild(this.reimport);
        this.sheetSettings.AddChild(motion);

        HBoxContainer transport = new();
        transport.AddChild(this.playback);
        transport.AddChild(this.previous);
        transport.AddChild(this.timeline);
        transport.AddChild(this.next);
        transport.AddChild(this.frameCounter);
        this.sheetSettings.AddChild(transport);
        this.AddChild(this.sheetSettings);

        HSplitContainer split = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        SubViewport viewport = new() { TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible };
        viewport.AddChild(this.renderer);
        this.preview.AddChild(viewport);
        split.AddChild(BuildPane("Original", this.original, this.originalGuide));
        split.AddChild(BuildPane("Glifos", this.preview, this.glyphGuide));
        this.AddChild(split);
        this.AddChild(this.status);
        this.AddChild(this.openDialog);
        this.AddChild(this.saveDialog);
        this.AddChild(this.openAnimationDialog);
        this.AddChild(this.updateTimer);
    }

    private static void AddSetting(Container toolbar, string title, Control first, Control? second = null)
    {
        HBoxContainer group = new();
        group.AddChild(new Label { Text = title });
        group.AddChild(first);
        if (second != null)
        {
            group.AddChild(second);
        }

        toolbar.AddChild(group);
    }

    private static Control BuildGuide()
    {
        Control guide = new() { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        guide.AddChild(new ColorRect { Color = new Color(0.35f, 0.9f, 0.85f, 0.6f), MouseFilter = MouseFilterEnum.Ignore });
        guide.AddChild(new ColorRect { Color = new Color(0.35f, 0.9f, 0.85f), MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(3, 11) });
        return guide;
    }

    private static VBoxContainer BuildPane(string title, Control content, Control guide)
    {
        VBoxContainer pane = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        pane.AddChild(new Label { Text = title });
        Control frame = new() { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(120, 120) };
        ColorRect background = new() { Color = new Color("#202735"), MouseFilter = MouseFilterEnum.Ignore };
        frame.AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        frame.AddChild(content);
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        frame.AddChild(guide);
        pane.AddChild(frame);
        return pane;
    }

    private void ShowOpenDialog()
    {
        this.openDialog.PopupCenteredRatio();
    }

    private void ShowSaveDialog()
    {
        this.saveDialog.PopupCenteredRatio();
    }

    private void ShowAnimationDialog()
    {
        this.openAnimationDialog.PopupCenteredRatio();
    }

    private void LoadImage(string path)
    {
        if (this.TryLoadImage(path))
        {
            this.importedResourcePath = string.Empty;
            this.updateTimer.Stop();
            this.ConvertImage();
        }
    }

    private bool TryLoadImage(string path)
    {
        Image next = new();
        Error result = next.LoadPngFromBuffer(Godot.FileAccess.GetFileAsBytes(path));
        if (result == Error.Ok && !next.IsEmpty() && (long)next.GetWidth() * next.GetHeight() <= MaximumPixels)
        {
            this.source?.Dispose();
            this.source = next;
            this.suggest.Disabled = false;
            this.sourcePath = ProjectSettings.LocalizePath(path);
            this.sheetTexture = ImageTexture.CreateFromImage(next);
            this.saveDialog.CurrentFile = path.GetFile().GetBaseName() + ".tres";
        }
        else
        {
            next.Dispose();
            this.status.Text = "No se pudo abrir el PNG. Comprueba su ruta, el formato y el límite de 16 megapíxeles.";
        }

        return ReferenceEquals(this.source, next);
    }

    private void OpenAnimation(string path)
    {
        GlyphAnimation? saved = ResourceLoader.Load(path, cacheMode: ResourceLoader.CacheMode.Ignore) as GlyphAnimation;
        if (saved?.ImportSettings is GlyphAnimationImportSettings settings)
        {
            if (this.TryLoadImage(settings.SourcePath))
            {
                this.importedResourcePath = path;
                this.saveDialog.CurrentPath = path;
                this.ApplyImportSettings(saved, settings);
                this.updateTimer.Stop();
                this.ConvertImage();
            }
        }
        else
        {
            this.status.Text = "El recurso no contiene ajustes de importación de una hoja de sprites.";
        }
    }

    private void ApplyImportSettings(GlyphAnimation saved, GlyphAnimationImportSettings settings)
    {
        this.restoring = true;
        this.sheetMode.ButtonPressed = true;
        this.columns.Value = settings.Grid.X;
        this.rows.Value = settings.Grid.Y;
        this.marginX.Value = settings.Margin.X;
        this.marginY.Value = settings.Margin.Y;
        this.spacingX.Value = settings.Spacing.X;
        this.spacingY.Value = settings.Spacing.Y;
        this.firstFrame.Value = settings.FirstFrame;
        this.frameLimit.Value = settings.FrameLimit;
        this.resolution.Value = settings.Resolution;
        this.density.Value = settings.Density;
        this.stability.Value = settings.Stability;
        this.fps.Value = saved.FramesPerSecond;
        this.pivotX.Value = saved.Pivot.X;
        this.pivotY.Value = saved.Pivot.Y;
        this.restoring = false;
    }

    private void ReimportAnimation()
    {
        if (this.importedResourcePath.Length > 0 && this.TryLoadImage(this.sourcePath))
        {
            this.updateTimer.Stop();
            this.ConvertImage();
            this.SaveAsset(this.importedResourcePath);
        }
    }

    private void ScheduleConversion(double value)
    {
        if (this.source != null && !this.restoring)
        {
            this.save.Disabled = true;
            this.updateTimer.Start();
        }
    }

    private void ToggleSheetMode(bool enabled)
    {
        this.sheetSettings.Visible = enabled;
        this.ScheduleConversion(0);
    }

    private void ChangeFrameRate(double value)
    {
        if (this.animation != null && !this.restoring)
        {
            this.animation.FramesPerSecond = (int)value;
            this.elapsed = (double)this.frameIndex / this.animation.FramesPerSecond;
        }
    }

    private void TogglePlayback()
    {
        bool play = !this.IsProcessing();
        this.SetProcess(play);
        this.playback.Text = play ? "Pausar" : "Reproducir";
    }

    private void ChangePivot(double value)
    {
        if (this.animation != null && !this.restoring)
        {
            this.animation.Pivot = this.GetPivot();
            this.FitPreview();
        }
    }

    private void ToggleGuide(bool enabled)
    {
        this.FitPreview();
    }

    private Vector2 GetPivot()
    {
        return new Vector2((float)this.pivotX.Value, (float)this.pivotY.Value);
    }

    private void Seek(double value)
    {
        if (this.animation != null)
        {
            this.SetProcess(false);
            this.playback.Text = "Reproducir";
            this.elapsed = value / this.animation.FramesPerSecond;
            this.ShowFrame((int)value);
        }
    }

    private void PreviousFrame()
    {
        this.timeline.Value = (this.frameIndex + this.animation!.Frames.Count - 1) % this.animation.Frames.Count;
    }

    private void NextFrame()
    {
        this.timeline.Value = (this.frameIndex + 1) % this.animation!.Frames.Count;
    }

    private void ConvertImage()
    {
        if (this.source != null)
        {
            this.ResetPreview();
            ConversionSettings settings = new((int)this.resolution.Value, (float)this.density.Value);
            if (this.sheetMode.ButtonPressed)
            {
                this.ConvertSheet(this.source, settings);
            }
            else
            {
                GlyphAsset asset = this.importer.Convert(this.source, settings);
                this.renderer.Asset = asset;
                this.FitPreview();
                this.status.Text = $"Cuadrícula de {asset.GridSize.X} × {asset.GridSize.Y} glifos";
                this.save.Disabled = false;
            }
        }
    }

    private void ResetPreview()
    {
        this.SetProcess(false);
        this.animation = null;
        this.renderer.Asset = null;
        this.original.Texture = this.sheetTexture;
        this.frameCounter.Text = string.Empty;
        this.playback.Disabled = true;
        this.previous.Disabled = true;
        this.next.Disabled = true;
        this.timeline.Editable = false;
        this.reimport.Disabled = this.importedResourcePath.Length == 0;
        this.originalGuide.Visible = false;
        this.glyphGuide.Visible = false;
        this.save.Disabled = true;
        this.elapsed = 0;
    }

    private void SuggestSettings()
    {
        if (this.source != null)
        {
            ConversionSettings? proposal = this.FindSuggestedSettings(this.source);
            if (proposal is ConversionSettings settings)
            {
                this.resolution.SetValueNoSignal(settings.Resolution);
                this.density.SetValueNoSignal(settings.Density);
                this.updateTimer.Stop();
                this.ConvertImage();
                if (!this.save.Disabled)
                {
                    this.status.Text += $" · Sugerencia: resolución {this.resolution.Value:0}, densidad {this.density.Value:0.##}";
                }
            }
        }
    }

    private ConversionSettings? FindSuggestedSettings(Image image)
    {
        Vector2 available = this.preview.Size - Vector2.One * PreviewMargin * 2;
        ConversionSettings? proposal = null;
        if (available.X <= 0 || available.Y <= 0)
        {
            this.status.Text = "Amplía la vista previa para calcular una sugerencia a esa escala.";
        }
        else if (this.sheetMode.ButtonPressed)
        {
            SpriteSheet sheet = this.GetSheet();
            string? error = sheet.GetValidationError(image.GetSize());
            if (error == null)
            {
                proposal = this.SuggestForSheet(image, sheet, available);
                if (proposal == null)
                {
                    this.status.Text = "Los fotogramas de muestra son transparentes. Prueba otro rango.";
                }
            }
            else
            {
                this.status.Text = error;
            }
        }
        else
        {
            proposal = this.advisor.Suggest(new List<Image> { image }, available, MaximumAnimationCells);
            if (proposal == null)
            {
                this.status.Text = "El PNG es transparente. No hay glifos que evaluar.";
            }
        }

        return proposal;
    }

    private ConversionSettings? SuggestForSheet(Image image, SpriteSheet sheet, Vector2 available)
    {
        Vector2I size = image.GetSize();
        int count = Math.Min(MaximumSuggestionFrames, sheet.FrameCount);
        List<Image> frames = new(count);
        ConversionSettings? result;
        try
        {
            for (int index = 0; index < count; index++)
            {
                int frame = count == 1 ? 0 : (int)Math.Round((double)index * (sheet.FrameCount - 1) / (count - 1));
                frames.Add(image.GetRegion(sheet.GetFrameRegion(size, frame)));
            }

            result = this.advisor.Suggest(frames, available, MaximumAnimationCells / sheet.FrameCount);
        }
        finally
        {
            foreach (Image frame in frames)
            {
                frame.Dispose();
            }
        }

        return result;
    }

    private SpriteSheet GetSheet()
    {
        return new SpriteSheet(new Vector2I((int)this.columns.Value, (int)this.rows.Value),
            new Vector2I((int)this.marginX.Value, (int)this.marginY.Value),
            new Vector2I((int)this.spacingX.Value, (int)this.spacingY.Value),
            (int)this.firstFrame.Value, (int)this.frameLimit.Value);
    }

    private void ConvertSheet(Image image, ConversionSettings settings)
    {
        SpriteSheet sheet = this.GetSheet();
        Vector2I size = image.GetSize();
        string? error = sheet.GetValidationError(size);
        if (error == null)
        {
            Vector2I frameSize = sheet.GetFrameRegion(size, 0).Size;
            int longestAxis = Math.Max(frameSize.X, frameSize.Y);
            int shortestAxis = Math.Min(frameSize.X, frameSize.Y);
            int shortestGridAxis = Math.Max(1, (int)Math.Round((double)shortestAxis * settings.Resolution / longestAxis));
            if (sheet.FrameCount * settings.Resolution * shortestGridAxis > MaximumAnimationCells)
            {
                error = "La animación supera un millón de celdas. Reduce la resolución o el número de fotogramas.";
            }
        }

        if (error == null)
        {
            this.BuildAnimation(image, settings, sheet);
        }
        else
        {
            this.status.Text = error;
        }
    }

    private void BuildAnimation(Image image, ConversionSettings settings, SpriteSheet sheet)
    {
        GlyphAnimation result = new()
        {
            FramesPerSecond = (int)this.fps.Value,
            Pivot = this.GetPivot(),
            ImportSettings = new GlyphAnimationImportSettings
            {
                SourcePath = this.sourcePath,
                Grid = sheet.Grid,
                Margin = sheet.Margin,
                Spacing = sheet.Spacing,
                FirstFrame = sheet.FirstFrame,
                FrameLimit = sheet.FrameLimit,
                Resolution = settings.Resolution,
                Density = settings.Density,
                Stability = (float)this.stability.Value
            }
        };
        IReadOnlyList<int>? previousGlyphs = null;
        for (int index = 0; index < sheet.FrameCount; index++)
        {
            using Image frame = image.GetRegion(sheet.GetFrameRegion(image.GetSize(), index));
            GlyphAsset converted = this.importer.Convert(frame, settings with
            {
                Stability = result.ImportSettings.Stability,
                PreviousGlyphs = previousGlyphs
            });
            result.Frames.Add(converted);
            previousGlyphs = converted.GlyphIds;
        }

        this.activeSheet = sheet;
        this.animation = result;
        this.previewFrame.Atlas = this.sheetTexture;
        this.timeline.MaxValue = result.Frames.Count - 1;
        this.ShowFrame(0);
        this.previous.Disabled = result.Frames.Count <= 1;
        this.next.Disabled = this.previous.Disabled;
        this.timeline.Editable = !this.previous.Disabled;
        Vector2I grid = result.Frames[0].GridSize;
        this.status.Text = $"{result.Frames.Count} fotogramas de {grid.X} × {grid.Y} glifos";
        this.save.Disabled = false;
        this.playback.Disabled = result.Frames.Count <= 1;
        this.playback.Text = "Pausar";
        this.SetProcess(!this.playback.Disabled);
    }

    private void ShowFrame(int index)
    {
        if (this.animation != null && this.source != null)
        {
            this.frameIndex = index;
            this.timeline.SetValueNoSignal(index);
            Rect2I region = this.activeSheet.GetFrameRegion(this.source.GetSize(), index);
            this.previewFrame.Region = new Rect2(region.Position, region.Size);
            this.original.Texture = this.previewFrame;
            this.renderer.Asset = this.animation.Frames[index];
            this.FitPreview();
            this.frameCounter.Text = $"{index + 1} / {this.animation.Frames.Count}";
        }
    }
    private void FitPreview()
    {
        this.UpdateGuide(this.originalGuide, this.original.Size, this.original.Texture?.GetSize() ?? Vector2.Zero, 0);
        GlyphAsset? asset = this.renderer.Asset;
        Vector2 available = this.preview.Size - Vector2.One * PreviewMargin * 2;
        if (asset != null && available.X > 0 && available.Y > 0)
        {
            Vector2 gridPixels = (Vector2)asset.GridSize * this.renderer.CellSize;
            float scale = Math.Min(available.X / gridPixels.X, available.Y / gridPixels.Y);
            this.renderer.Scale = Vector2.One * scale;
            this.renderer.Position = (this.preview.Size - gridPixels * scale) / 2;
            this.UpdateGuide(this.glyphGuide, this.preview.Size, gridPixels, PreviewMargin);
        }
    }

    private void UpdateGuide(Control guide, Vector2 paneSize, Vector2 content, float margin)
    {
        Vector2 available = paneSize - Vector2.One * margin * 2;
        guide.Visible = this.animation != null && this.showGuide.ButtonPressed &&
            content.X > 0 && content.Y > 0 && available.X > 0 && available.Y > 0;
        if (guide.Visible)
        {
            Vector2 size = content * Math.Min(available.X / content.X, available.Y / content.Y);
            Vector2 corner = (paneSize - size) / 2;
            Vector2 anchor = corner + size * this.animation!.Pivot;
            ColorRect horizontal = (ColorRect)guide.GetChild(0);
            ColorRect marker = (ColorRect)guide.GetChild(1);
            horizontal.Position = new Vector2(corner.X, anchor.Y);
            horizontal.Size = new Vector2(size.X, 1);
            marker.Position = anchor - marker.Size / 2;
        }
    }

    private void SaveAsset(string path)
    {
        Resource? asset = (Resource?)this.animation ?? this.renderer.Asset;
        if (asset != null && !this.save.Disabled)
        {
            Error result = ResourceSaver.Save(asset, path);
            this.status.Text = result == Error.Ok ? $"Recurso guardado en {path}." : $"No se pudo guardar el recurso ({result}).";
            if (result == Error.Ok)
            {
                if (asset is GlyphAnimation)
                {
                    this.importedResourcePath = path;
                    this.reimport.Disabled = false;
                }

                EditorInterface.Singleton.GetResourceFilesystem().Scan();
            }
        }
    }
}
#endif
