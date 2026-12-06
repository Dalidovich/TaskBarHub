using System.Runtime.InteropServices;
using TaskBarHub.Interop.Win32;

namespace TaskBarHub.Graphics;

internal static class IconConverter
{
    public static IntPtr FromRgba(byte[] rgba, int width, int height)
    {
        var info = Gdi32.BitmapInfo.TopDown32(width, height);
        var screen = User32.GetDC(IntPtr.Zero);
        var color = Gdi32.CreateDIBSection(screen, ref info, Gdi32.DibRgbColors, out var bits, IntPtr.Zero, 0);
        User32.ReleaseDC(IntPtr.Zero, screen);
        if (color == IntPtr.Zero)
            return IntPtr.Zero;

        Marshal.Copy(SwapRedBlue(rgba), 0, bits, width * height * 4);
        var maskBytes = new byte[((width + 15) / 16) * 2 * height];
        var maskHandle = GCHandle.Alloc(maskBytes, GCHandleType.Pinned);
        var mask = Gdi32.CreateBitmap(width, height, 1, 1, maskHandle.AddrOfPinnedObject());
        maskHandle.Free();

        var iconInfo = new User32.IconInfo { IsIcon = true, MaskBitmap = mask, ColorBitmap = color };
        var icon = User32.CreateIconIndirect(ref iconInfo);
        Gdi32.DeleteObject(mask);
        Gdi32.DeleteObject(color);
        return icon;
    }

    public static byte[]? ToRgba(IntPtr icon, out int width, out int height)
    {
        width = height = 0;
        if (icon == IntPtr.Zero || !User32.GetIconInfo(icon, out var info))
            return null;
        try
        {
            if (info.ColorBitmap == IntPtr.Zero || Gdi32.GetObject(info.ColorBitmap, Marshal.SizeOf<Gdi32.Bitmap>(), out var bitmap) == 0)
                return null;
            width = bitmap.Width;
            height = bitmap.Height;
            var pixels = ReadBits(info.ColorBitmap, width, height);
            if (pixels is null)
                return null;
            if (!HasAlpha(pixels))
                ApplyMask(pixels, ReadBits(info.MaskBitmap, width, height));
            return SwapRedBlue(pixels);
        }
        finally
        {
            if (info.ColorBitmap != IntPtr.Zero)
                Gdi32.DeleteObject(info.ColorBitmap);
            if (info.MaskBitmap != IntPtr.Zero)
                Gdi32.DeleteObject(info.MaskBitmap);
        }
    }

    static byte[]? ReadBits(IntPtr bitmap, int width, int height)
    {
        if (bitmap == IntPtr.Zero)
            return null;
        var info = Gdi32.BitmapInfo.TopDown32(width, height);
        var bits = new byte[width * height * 4];
        var screen = User32.GetDC(IntPtr.Zero);
        var lines = Gdi32.GetDIBits(screen, bitmap, 0, (uint)height, bits, ref info, Gdi32.DibRgbColors);
        User32.ReleaseDC(IntPtr.Zero, screen);
        return lines == 0 ? null : bits;
    }

    static bool HasAlpha(byte[] pixels)
    {
        for (var i = 3; i < pixels.Length; i += 4)
            if (pixels[i] != 0)
                return true;
        return false;
    }

    static void ApplyMask(byte[] pixels, byte[]? mask)
    {
        for (var i = 0; i < pixels.Length; i += 4)
            pixels[i + 3] = mask is null || mask[i] == 0 ? (byte)255 : (byte)0;
    }

    static byte[] SwapRedBlue(byte[] source)
    {
        var result = new byte[source.Length];
        for (var i = 0; i < source.Length; i += 4)
        {
            result[i] = source[i + 2];
            result[i + 1] = source[i + 1];
            result[i + 2] = source[i];
            result[i + 3] = source[i + 3];
        }
        return result;
    }
}
