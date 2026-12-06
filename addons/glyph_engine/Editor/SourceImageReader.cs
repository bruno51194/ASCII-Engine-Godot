using Godot;
using GlyphEngine.Core;

namespace GlyphEngine.Editor;

internal sealed class SourceImageReader
{
    internal SourceImage Read(Image image)
    {
        ArgumentNullException.ThrowIfNull(image);
        using Image rgba = (Image)image.Duplicate();
        rgba.Convert(Image.Format.Rgba8);
        byte[] bytes = rgba.GetData();
        List<Rgba32> pixels = new(bytes.Length / 4);
        for (int offset = 0; offset < bytes.Length; offset += 4)
        {
            pixels.Add(new Rgba32(bytes[offset], bytes[offset + 1], bytes[offset + 2], bytes[offset + 3]));
        }

        return new SourceImage(rgba.GetWidth(), rgba.GetHeight(), pixels);
    }
}
