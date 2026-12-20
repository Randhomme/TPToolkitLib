using Pfim;
using StbImageWriteSharp;
using System;
using System.IO;

namespace TPToolkitLib.Utils
{
    /// <summary>
    /// Some methods to treat dds files
    /// </summary>
    public static class DDSUtils
    {
        public static byte[] ConvertDdsToPngBytes(string ddsPath)
        {
            using var dds = Pfimage.FromFile(ddsPath);
            byte[] rgba;

            switch (dds.Format)
            {
                case ImageFormat.Rgba32:
                    rgba = FixBgraToRgba(dds);
                    break;

                case ImageFormat.Rgb24:
                    rgba = new byte[dds.Width * dds.Height * 4];

                    for (int y = 0, j = 0; y < dds.Height; y++)
                    {
                        int row = y * dds.Stride;
                        for (int x = 0; x < dds.Width; x++, j += 4)
                        {
                            int i = row + x * 3;
                            rgba[j + 0] = dds.Data[i + 2]; // R
                            rgba[j + 1] = dds.Data[i + 1]; // G
                            rgba[j + 2] = dds.Data[i + 0]; // B
                            rgba[j + 3] = 255;             // A
                        }
                    }
                    break;

                case ImageFormat.Rgb8:
                    rgba = new byte[dds.Width * dds.Height * 4];
                    for (int y = 0, j = 0; y < dds.Height; y++)
                    {
                        int row = y * dds.Stride;
                        for (int x = 0; x < dds.Width; x++, j += 4)
                        {
                            byte gray = dds.Data[row + x];
                            rgba[j + 0] = gray;
                            rgba[j + 1] = gray;
                            rgba[j + 2] = gray;
                            rgba[j + 3] = 255;
                        }
                    }
                    break;

                case ImageFormat.R5g5b5:
                case ImageFormat.R5g5b5a1:
                    rgba = ConvertR5g5b5ToRgba(dds, dds.Format == ImageFormat.R5g5b5a1);
                    break;

                case ImageFormat.Rgba16:
                    rgba = ConvertRgba16ToRgba(dds);
                    break;

                case ImageFormat.R16f:
                case ImageFormat.R32f:
                    rgba = ConvertFloatToRgba(dds, dds.Format == ImageFormat.R16f);
                    break;

                case ImageFormat.R5g6b5:
                    rgba = new byte[dds.Width * dds.Height * 4];
                    for (int y = 0, j = 0; y < dds.Height; y++)
                    {
                        int row = y * dds.Stride;
                        for (int x = 0; x < dds.Width; x++, j += 4)
                        {
                            ushort pixel = BitConverter.ToUInt16(dds.Data, row + x * 2);
                            int red = (pixel >> 11) & 0x1F;
                            int green = (pixel >> 5) & 0x3F;
                            int blue = pixel & 0x1F;
                            rgba[j + 0] = (byte)((red << 3) | (red >> 2));       // R (5 bits -> 8 bits)
                            rgba[j + 1] = (byte)((green << 2) | (green >> 4));   // G (6 bits -> 8 bits)
                            rgba[j + 2] = (byte)((blue << 3) | (blue >> 2));     // B (5 bits -> 8 bits)
                            rgba[j + 3] = 255;                                  // A
                        }
                    }
                    break;

                default:
                    throw new NotSupportedException(
                        $"Unsupported format : {dds.Format}");
            }
            return EncodePng(rgba, dds.Width, dds.Height);

        }

        private static byte[] ConvertR5g5b5ToRgba(IImage dds, bool hasAlpha)
        {
            var rgba = new byte[dds.Width * dds.Height * 4];
            for (int y = 0, j = 0; y < dds.Height; y++)
            {
                int row = y * dds.Stride;
                for (int x = 0; x < dds.Width; x++, j += 4)
                {
                    ushort pixel = BitConverter.ToUInt16(dds.Data, row + x * 2);
                    byte red = (byte)((pixel >> 10) & 0x1F);
                    byte green = (byte)((pixel >> 5) & 0x1F);
                    byte blue = (byte)(pixel & 0x1F);

                    rgba[j + 0] = (byte)((red << 3) | (red >> 2));
                    rgba[j + 1] = (byte)((green << 3) | (green >> 2));
                    rgba[j + 2] = (byte)((blue << 3) | (blue >> 2));
                    rgba[j + 3] = hasAlpha ? (byte)((pixel & 0x8000) != 0 ? 255 : 0) : (byte)255;
                }
            }

            return rgba;
        }

        private static byte[] ConvertRgba16ToRgba(IImage dds)
        {
            var rgba = new byte[dds.Width * dds.Height * 4];
            for (int y = 0, j = 0; y < dds.Height; y++)
            {
                int row = y * dds.Stride;
                for (int x = 0; x < dds.Width; x++, j += 4)
                {
                    ushort pixel = BitConverter.ToUInt16(dds.Data, row + x * 2);
                    rgba[j + 0] = (byte)(((pixel >> 8) & 0x0F) * 17);
                    rgba[j + 1] = (byte)(((pixel >> 4) & 0x0F) * 17);
                    rgba[j + 2] = (byte)((pixel & 0x0F) * 17);
                    rgba[j + 3] = (byte)(((pixel >> 12) & 0x0F) * 17);
                }
            }

            return rgba;
        }

        private static byte[] ConvertFloatToRgba(IImage dds, bool isHalf)
        {
            var rgba = new byte[dds.Width * dds.Height * 4];
            int bytesPerChannel = isHalf ? 2 : 4;
            for (int y = 0, j = 0; y < dds.Height; y++)
            {
                int row = y * dds.Stride;
                for (int x = 0; x < dds.Width; x++, j += 4)
                {
                    int offset = row + x * bytesPerChannel;
                    float value = isHalf
                        ? HalfToSingle(BitConverter.ToUInt16(dds.Data, offset))
                        : BitConverter.ToSingle(dds.Data, offset);
                    byte gray = ToByte(value);
                    rgba[j + 0] = gray;
                    rgba[j + 1] = gray;
                    rgba[j + 2] = gray;
                    rgba[j + 3] = 255;
                }
            }

            return rgba;
        }

        private static float HalfToSingle(ushort value)
        {
            int sign = (value & 0x8000) == 0 ? 1 : -1;
            int exponent = (value >> 10) & 0x1F;
            int fraction = value & 0x03FF;

            if (exponent == 0)
            {
                return sign * fraction * (1f / 16777216f);
            }

            if (exponent == 0x1F)
            {
                return fraction == 0 ? sign * float.PositiveInfinity : float.NaN;
            }

            return sign * (1024 + fraction) * (float)Math.Pow(2, exponent - 25);
        }

        private static byte ToByte(float value)
        {
            if (float.IsNaN(value) || value <= 0)
            {
                return 0;
            }

            if (value >= 1)
            {
                return 255;
            }

            return (byte)(value * 255 + 0.5f);
        }

        private static byte[] FixBgraToRgba(IImage dds)
        {
            var result = new byte[dds.Width * dds.Height * 4];

            for (int y = 0; y < dds.Height; y++)
            {
                int sourceRow = y * dds.Stride;
                int targetRow = y * dds.Width * 4;
                for (int x = 0; x < dds.Width; x++)
                {
                    int sourcePixel = sourceRow + x * 4;
                    int targetPixel = targetRow + x * 4;
                    result[targetPixel + 0] = dds.Data[sourcePixel + 2]; // R
                    result[targetPixel + 1] = dds.Data[sourcePixel + 1]; // G
                    result[targetPixel + 2] = dds.Data[sourcePixel + 0]; // B
                    result[targetPixel + 3] = dds.Data[sourcePixel + 3]; // A
                }
            }

            return result;
        }

        private static byte[] EncodePng(byte[] rgba, int width, int height)
        {
            using var stream = new MemoryStream();

            var writer = new ImageWriter();

            writer.WritePng(
                rgba,
                width,
                height,
                StbImageWriteSharp.ColorComponents.RedGreenBlueAlpha,
                stream);

            return stream.ToArray();
        }
    }
}