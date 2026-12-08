param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class DvPaycheckFontArt
{
    public static void Generate(string directory)
    {
        using (var glyphs = new Bitmap(768, 1960, PixelFormat.Format32bppArgb))
        using (var graphics = Graphics.FromImage(glyphs))
        using (var font = new Font("Consolas", 33, FontStyle.Regular, GraphicsUnit.Pixel))
        {
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            const int contiguous = 0x0530 - 32;
            for (int index = 0; index < contiguous + 256; index++)
            {
                char glyph = (char)(index < contiguous ? index + 32 : index - contiguous + 0x1E00);
                graphics.DrawString(glyph.ToString(), font, Brushes.White,
                    index % 32 * 24 + 1, index / 32 * 40 + 1, StringFormat.GenericTypographic);
            }
            WriteMask(glyphs, System.IO.Path.Combine(directory, "Glyphs.dvpx"));
        }
        using (var signature = new Bitmap(300, 80, PixelFormat.Format32bppArgb))
        using (var graphics = Graphics.FromImage(signature))
        using (var font = new Font("Segoe Script", 48, FontStyle.Regular, GraphicsUnit.Pixel))
        {
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.DrawString("Alt Future", font, Brushes.White, 6, 6, StringFormat.GenericTypographic);
            WriteMask(signature, System.IO.Path.Combine(directory, "Signature.dvpx"));
        }
    }

    private static void WriteMask(Bitmap bitmap, string path)
    {
        var bounds = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var locked = bitmap.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write((ushort)bitmap.Width);
                writer.Write((ushort)bitmap.Height);
                var row = new byte[bitmap.Width * 4];
                for (int y = 0; y < bitmap.Height; y++)
                {
                    Marshal.Copy(IntPtr.Add(locked.Scan0, y * locked.Stride), row, 0, row.Length);
                    for (int x = 0; x < bitmap.Width; x++)
                        writer.Write(row[x * 4 + 3]);
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(locked);
        }
    }
}
'@ -ReferencedAssemblies System.Drawing
[DvPaycheckFontArt]::Generate($Output)
