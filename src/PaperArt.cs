using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace DVPaycheck
{
    internal static class PaperArt
    {
        private static Raster glyphs;
        private static Raster signature;
        private static Color32[] logo;
        private const int LogoWidth = 226;
        private const int LogoHeight = 115;
        private static readonly Color32 Ink = new Color32(22, 25, 27, 255);
        private static readonly Color32 Navy = new Color32(24, 55, 88, 255);
        private static readonly Color32 Muted = new Color32(73, 95, 117, 255);
        private static readonly Color32 Rule = new Color32(166, 180, 191, 255);
        private static readonly Color32 White = new Color32(255, 255, 255, 255);
        private const int RowsPerPage = 14;

        internal static void Initialize(string modPath)
        {
            glyphs = ReadRaster(Path.Combine(modPath, "Glyphs.dvpx"));
            signature = ReadRaster(Path.Combine(modPath, "Signature.dvpx"));
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(modPath, "Logo.dvpx"))))
            {
                logo = new Color32[LogoWidth * LogoHeight];
                for (int i = 0; i < logo.Length; i++)
                    logo[i] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            }
            if (glyphs.Width != 768 || glyphs.Height != 1960)
                throw new InvalidDataException("Invalid DV Paycheck font atlas.");
        }

        private static Raster ReadRaster(string path)
        {
            using (var reader = new BinaryReader(File.OpenRead(path)))
            {
                int width = reader.ReadUInt16();
                int height = reader.ReadUInt16();
                byte[] alpha = reader.ReadBytes(checked(width * height));
                if (alpha.Length != width * height)
                    throw new EndOfStreamException(path);
                return new Raster(width, height, alpha);
            }
        }

        internal static Texture Receipt(OrderPay order)
        {
            var sheet = new Sheet(White, 450);
            const int left = 30;
            const int right = 420;
            sheet.Text("DERAIL VALLEY", 225, 102, 34, Ink, Align.Center);
            sheet.Text("SIMULATOR", 225, 166, 34, Ink, Align.Center);
            sheet.Fit(order.Order, left, 292, 34, right - left, Ink);
            sheet.Text("Base", left, 396, 27, Ink);
            sheet.Text("Bonus", left, 459, 27, Ink);
            sheet.Text("Total Received", left, 559, 27, Ink);
            sheet.Fit(MoneyText.Format(order.Base), right, 396, 27, 150, Ink, Align.Right);
            sheet.Fit(MoneyText.Format(order.Bonus), right, 459, 27, 150, Ink, Align.Right);
            sheet.Fit(MoneyText.Format(order.Total), right, 559, 27, 150, Ink, Align.Right);
            string[] message =
            {
                "This amount has been",
                "added to your account.",
                "Your paycheck is",
                "mailed to your home",
                "address."
            };
            for (int i = 0; i < message.Length; i++)
                sheet.Text(message[i], left, 685 + i * 40, 30, Ink);
            return sheet.ToTexture("DV Paycheck Receipt");
        }

        internal static Texture[] Check(Ledger ledger, string payee)
        {
            int count = (ledger.Pending.Count + RowsPerPage - 1) / RowsPerPage;
            var pages = new Texture[count];
            try
            {
                for (int pageIndex = 0; pageIndex < pages.Length; pageIndex++)
                {
                    var sheet = new Sheet(new Color32(251, 249, 244, 255));
                    if (pageIndex == 0)
                        DrawCheck(sheet, ledger, payee);
                    else
                    {
                        sheet.Text("DERAIL VALLEY SIMULATOR", 52, 75, 40, Navy);
                        sheet.Text("PAY STUB CONTINUED", 52, 133, 29, Muted);
                        sheet.Box(52, 197, 796, 2, Rule);
                    }
                    DrawStub(sheet, ledger, pageIndex, count);
                    pages[pageIndex] = sheet.ToTexture("DV Paycheck");
                }
                return pages;
            }
            catch
            {
                foreach (Texture page in pages)
                    if (page)
                        UnityEngine.Object.Destroy(page);
                throw;
            }
        }

        private static void DrawCheck(Sheet sheet, Ledger ledger, string payee)
        {
            sheet.Box(32, 36, 836, 403, Navy);
            sheet.Box(35, 39, 830, 397, new Color32(234, 240, 246, 255));
            // Offset the overlapping waves to echo the printed stock in the reference.
            for (int row = 0; row < 27; row++)
                for (int x = 36; x < 864; x++)
                {
                    int y = 56 + row * 14 +
                        (int)(5 * Math.Sin(x * 0.032 + row * 0.71) + 2 * Math.Sin(x * 0.09 - row * 0.43));
                    sheet.Box(x, y, 1, 1, new Color32(211, 223, 237, 255));
                }
            sheet.Box(35, 39, 830, 26, Navy);
            sheet.Text("DERAIL VALLEY RAIL TRANSPORT  /  PAYROLL", 450, 40, 17, White, Align.Center);
            sheet.DrawLogo(52, 70);
            sheet.Text("PAYCHECK", 847, 85, 30, Navy, Align.Right);
            sheet.Text("DATE", 847, 135, 17, Muted, Align.Right);
            sheet.Text(DateTime.Now.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
                847, 155, 22, Navy, Align.Right);
            sheet.Text("PAY TO THE ORDER OF", 52, 191, 18, Muted);
            sheet.Fit(payee.Normalize(NormalizationForm.FormC), 52, 216, 35, 510, Ink);
            sheet.Box(52, 264, 520, 2, Navy);
            sheet.Box(592, 219, 255, 47, Navy);
            sheet.Box(594, 221, 251, 43, White);
            sheet.Fit(MoneyText.Format(ledger.Total, true), 836, 225, 31, 235, Navy, Align.Right);
            sheet.Text("AMOUNT", 52, 278, 17, Muted);
            sheet.Fit(AmountInWords(ledger.Total), 52, 298, 24, 790, Ink);
            sheet.Box(52, 332, 795, 1, Navy);
            sheet.Text("MEMO", 52, 369, 17, Muted);
            sheet.Text("ORDER PAYROLL", 118, 367, 22, Ink);
            sheet.Box(52, 396, 322, 1, Navy);
            sheet.Blit(signature, 565, 343, 225, 53, Navy);
            sheet.Box(536, 396, 311, 1, Navy);
            sheet.Text("AUTHORIZED SIGNATURE", 692, 403, 17, Muted, Align.Center);
        }

        private static void DrawStub(Sheet sheet, Ledger ledger, int pageIndex, int pageCount)
        {
            int top = pageIndex == 0 ? 465 : 232;
            for (int x = 34; x < 866; x += 14)
                sheet.Box(x, top, 8, 1, Rule);
            sheet.Text("PAY STUB", 52, top + 24, 31, Navy);
            sheet.Text("ORDERS INCLUDED", 847, top + 31, 22, Muted, Align.Right);
            sheet.Box(52, top + 74, 795, 33, Navy);
            sheet.Text("ORDER", 65, top + 77, 21, White);
            sheet.Text("EARNINGS", 835, top + 77, 21, White, Align.Right);
            int first = pageIndex * RowsPerPage;
            int end = Math.Min(first + RowsPerPage, ledger.Pending.Count);
            for (int i = first; i < end; i++)
            {
                int y = top + 111 + (i - first) * 33;
                if (i % 2 == 0)
                    sheet.Box(52, y, 795, 33, new Color32(238, 242, 247, 255));
                OrderPay order = ledger.Pending[i];
                sheet.Fit(order.Order, 65, y + 4, 23, 440, Ink);
                sheet.Text(MoneyText.Format(order.Total, true), 835, y + 4, 23, Ink, Align.Right);
            }
            int totalLine = top + 120 + (end - first) * 33;
            sheet.Box(52, totalLine, 795, 2, Rule);
            sheet.Text("PAYCHECK TOTAL", 52, totalLine + 10, 24, Navy);
            sheet.Fit(MoneyText.Format(ledger.Total, true), 847, totalLine + 10, 26, 340, Navy, Align.Right);
            if (pageCount > 1)
                sheet.Text("PAGE " + (pageIndex + 1) + " OF " + pageCount, 847, 1145, 20, Muted, Align.Right);
        }

        private static string AmountInWords(double amount)
        {
            if (amount >= 1_000_000_000_000d)
                return MoneyText.Format(amount, true) + " USD";
            long cents = (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);
            return Words(cents / 100) + " and " + (cents % 100).ToString("00", CultureInfo.InvariantCulture) + "/100 dollars";
        }

        private static string Words(long number)
        {
            string[] units =
            {
                "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine",
                "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen",
                "eighteen", "nineteen"
            };
            string[] tens = { "", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety" };
            if (number < 20)
                return units[number];
            if (number < 100)
                return tens[number / 10] + (number % 10 == 0 ? "" : "-" + units[number % 10]);
            if (number < 1000)
                return Group(number, 100, "hundred");
            if (number < 1_000_000)
                return Group(number, 1000, "thousand");
            if (number < 1_000_000_000)
                return Group(number, 1_000_000, "million");
            return Group(number, 1_000_000_000, "billion");
        }

        private static string Group(long number, long size, string name)
        {
            long remainder = number % size;
            return Words(number / size) + " " + name + (remainder == 0 ? "" : " " + Words(remainder));
        }

        private enum Align { Left, Center, Right }

        private sealed class Raster
        {
            internal readonly int Width;
            internal readonly int Height;
            internal readonly byte[] Alpha;

            internal Raster(int width, int height, byte[] alpha)
            {
                Width = width;
                Height = height;
                Alpha = alpha;
            }
        }

        private sealed class Sheet
        {
            private readonly int Width;
            private const int Height = 1200;
            private const int GlyphWidth = 24;
            private const int GlyphHeight = 40;
            private const int Columns = 32;
            private const int FirstGlyph = 32;
            private const int LastGlyph = 0x052F;
            private const int AdditionalGlyph = 0x1E00;
            private const int LastAdditionalGlyph = 0x1EFF;
            private readonly Color32[] pixels;

            internal Sheet(Color32 background, int width = 900)
            {
                Width = width;
                pixels = new Color32[Width * Height];
                Box(0, 0, Width, Height, background);
            }

            internal void Box(int x, int y, int width, int height, Color32 color)
            {
                for (int row = y; row < y + height; row++)
                {
                    int offset = (Height - 1 - row) * Width + x;
                    for (int column = 0; column < width; column++)
                        pixels[offset + column] = color;
                }
            }

            internal void Fit(string value, int x, int y, int maxSize, int width, Color32 color, Align align = Align.Left)
            {
                if (value.Length == 0)
                    return;
                int size = Math.Max(2, Math.Min(maxSize, (width * GlyphHeight) / (GlyphWidth * value.Length)));
                Text(value, x, y, size, color, align);
            }

            internal void Text(string value, int x, int y, int size, Color32 color, Align align = Align.Left)
            {
                int advance = Math.Max(1, size * GlyphWidth / GlyphHeight);
                int lineWidth = advance * value.Length;
                if (align == Align.Center)
                    x -= lineWidth / 2;
                else if (align == Align.Right)
                    x -= lineWidth;

                foreach (char letter in value)
                {
                    int glyph = letter >= AdditionalGlyph && letter <= LastAdditionalGlyph
                        ? LastGlyph - FirstGlyph + 1 + letter - AdditionalGlyph
                        : (letter >= FirstGlyph && letter <= LastGlyph ? letter : '?') - FirstGlyph;
                    Draw(glyphs, (glyph % Columns) * GlyphWidth, (glyph / Columns) * GlyphHeight,
                        GlyphWidth, GlyphHeight, x, y, advance, size, color);
                    x += advance;
                }
            }

            internal void Blit(Raster source, int x, int y, int width, int height, Color32 color)
            {
                Draw(source, 0, 0, source.Width, source.Height, x, y, width, height, color);
            }

            internal void DrawLogo(int x, int y)
            {
                for (int row = 0; row < LogoHeight; row++)
                {
                    int offset = (Height - 1 - y - row) * Width + x;
                    for (int col = 0; col < LogoWidth; col++)
                    {
                        Color32 source = logo[row * LogoWidth + col];
                        if (source.a == 0)
                            continue;
                        int index = offset + col;
                        Color32 background = pixels[index];
                        pixels[index] = new Color32(Mix(background.r, source.r, source.a),
                            Mix(background.g, source.g, source.a), Mix(background.b, source.b, source.a), 255);
                    }
                }
            }

            private void Draw(Raster source, int sx, int sy, int sw, int sh,
                int x, int y, int width, int height, Color32 ink)
            {
                for (int row = Math.Max(0, -y); row < height && y + row < Height; row++)
                {
                    int sourceRow = (sy + row * sh / height) * source.Width + sx;
                    int destinationRow = (Height - 1 - y - row) * Width + x;
                    for (int col = Math.Max(0, -x); col < width && x + col < Width; col++)
                    {
                        int alpha = source.Alpha[sourceRow + col * sw / width];
                        if (alpha == 0)
                            continue;
                        int index = destinationRow + col;
                        Color32 background = pixels[index];
                        pixels[index] = new Color32(Mix(background.r, ink.r, alpha),
                            Mix(background.g, ink.g, alpha), Mix(background.b, ink.b, alpha), 255);
                    }
                }
            }

            private static byte Mix(byte paper, byte ink, int alpha)
            {
                return (byte)((paper * (255 - alpha) + ink * alpha + 127) / 255);
            }

            internal Texture ToTexture(string name)
            {
                var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, true);
                texture.name = name;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Trilinear;
                texture.SetPixels32(pixels);
                texture.Apply(true, true);
                return texture;
            }
        }
    }
}
