using System.Globalization;

namespace ColormapLutToolkit;

/// <summary>
/// A gamma-encoded sRGB colour with channels in the range [0, 1].
/// </summary>
/// <param name="R">Red channel.</param>
/// <param name="G">Green channel.</param>
/// <param name="B">Blue channel.</param>
public readonly record struct Rgb(double R, double G, double B)
{
    /// <summary>
    /// Returns a copy with every channel clamped to [0, 1].
    /// </summary>
    public Rgb Clamp() => new(Math.Clamp(R, 0, 1), Math.Clamp(G, 0, 1), Math.Clamp(B, 0, 1));

    /// <summary>
    /// Gets a value indicating whether all channels lie within [0, 1] (with a small tolerance).
    /// </summary>
    public bool IsInGamut => R >= -1e-9 && R <= 1 + 1e-9 && G >= -1e-9 && G <= 1 + 1e-9 && B >= -1e-9 && B <= 1 + 1e-9;

    /// <summary>
    /// Converts a channel value to an 8-bit integer with rounding and clamping.
    /// </summary>
    public static byte ToByte(double channel) => (byte)Math.Round(Math.Clamp(channel, 0, 1) * 255.0);

    /// <summary>
    /// Packs the colour as 0xAARRGGBB with full opacity (the SkiaSharp <c>SKColor</c> layout).
    /// </summary>
    public uint ToArgb() => 0xFF000000u | ((uint)ToByte(R) << 16) | ((uint)ToByte(G) << 8) | ToByte(B);

    /// <summary>
    /// Creates a colour from a packed 0xAARRGGBB value; alpha is ignored.
    /// </summary>
    public static Rgb FromArgb(uint argb) =>
        new(((argb >> 16) & 0xFF) / 255.0, ((argb >> 8) & 0xFF) / 255.0, (argb & 0xFF) / 255.0);

    /// <summary>
    /// Creates a colour from 8-bit channel values.
    /// </summary>
    public static Rgb FromBytes(byte r, byte g, byte b) => new(r / 255.0, g / 255.0, b / 255.0);

    /// <summary>
    /// Parses a <c>#RRGGBB</c> or <c>RRGGBB</c> hex string.
    /// </summary>
    /// <exception cref="FormatException">The string is not a valid six-digit hex colour.</exception>
    public static Rgb FromHex(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        var span = hex.AsSpan().Trim();
        if (span.StartsWith("#"))
        {
            span = span[1..];
        }

        if (span.Length != 6 || !uint.TryParse(span, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"'{hex}' is not a valid #RRGGBB colour.");
        }

        return FromArgb(value);
    }

    /// <summary>
    /// Formats the colour as <c>#RRGGBB</c>.
    /// </summary>
    public string ToHex() => string.Create(CultureInfo.InvariantCulture, $"#{ToByte(R):X2}{ToByte(G):X2}{ToByte(B):X2}");
}
