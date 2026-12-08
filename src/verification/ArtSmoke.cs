using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using DVPaycheck;

internal static class ArtSmoke
{
    private static void Main(string[] args)
    {
        PaperArt.Initialize(args[0]);
        var first = new OrderPay { Order = "HB-FH-99", Base = 24765, Bonus = 12345, Total = 37110 };
        var second = new OrderPay { Order = "SM-SU-17", Base = 6400, Bonus = 3200, Total = 9600 };
        var ledger = new Ledger();
        ledger.Pending.Add(first);
        ledger.Pending.Add(second);
        if (ledger.Total != 46710)
            throw new Exception("Ledger total mismatch.");
        Save(PaperArt.Receipt(first), args[1], "Receipt");
        Save(PaperArt.Check(ledger, "Train Engineer")[0], args[1], "Paycheck");

        for (int i = 0; i < 14; i++)
            ledger.Pending.Add(new OrderPay { Order = "HB-LH-" + i, Total = i * 5 });
        var pages = PaperArt.Check(ledger, "Élodie Nguyễn");
        if (pages.Length != 2)
            throw new Exception("Pagination mismatch.");
        Save(pages[0], args[1], "Full_Paycheck");
        Save(pages[1], args[1], "Continuation");
        Console.WriteLine("Receipt, paycheck, ledger total, and continuation page verified.");
    }

    private static void Save(UnityEngine.Texture texture, string directory, string name)
    {
        ((UnityEngine.Texture2D)texture).Save(Path.Combine(directory, name + ".png"));
    }
}

namespace UnityEngine
{
    internal struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte red, byte green, byte blue, byte alpha)
        {
            r = red;
            g = green;
            b = blue;
            a = alpha;
        }
    }

    internal class Object { public static void Destroy(Object obj) { } }
    internal class Texture : Object { public static implicit operator bool(Texture texture) => texture != null; }
    internal enum TextureFormat { RGBA32 }
    internal enum TextureWrapMode { Clamp }
    internal enum FilterMode { Trilinear }
    internal sealed class Texture2D : Texture
    {
        internal string name;
        internal TextureWrapMode wrapMode;
        internal FilterMode filterMode;
        private readonly int width;
        private readonly int height;
        private Color32[] pixels;
        internal Texture2D(int w, int h, TextureFormat format, bool useMipmaps)
        {
            width = w;
            height = h;
        }
        internal void SetPixels32(Color32[] input) => pixels = input;
        internal void Apply(bool updateMipmaps, bool noLongerReadable) { }
        internal void Save(string path)
        {
            using (var image = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        var pixel = pixels[(height - 1 - y) * width + x];
                        image.SetPixel(x, y, Color.FromArgb(pixel.a, pixel.r, pixel.g, pixel.b));
                    }
                image.Save(path, ImageFormat.Png);
            }
        }
    }
}
