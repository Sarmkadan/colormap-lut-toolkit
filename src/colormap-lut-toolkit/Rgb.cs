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
    /// Parses a <c>#RGB</c>, <c>RGB</c>, <c>#RRGGBB</c> or <c>RRGGBB</c> hex string, ignoring surrounding whitespace.
    /// Each short-form digit is doubled (<c>#abc</c> is <c>#aabbcc</c>). Alpha forms (4 or 8 digits) are not accepted.
    /// </summary>
    /// <param name="hex">The text to parse.</param>
    /// <param name="color">When this method returns <see langword="true"/>, the parsed colour; otherwise the default value.</param>
    /// <returns><see langword="true"/> if the text is a valid hex colour; otherwise <see langword="false"/>.</returns>
    public static bool TryFromHex(ReadOnlySpan<char> hex, out Rgb color)
    {
        color = default;
        var digits = hex.Trim();
        if (digits.Length > 0 && digits[0] == '#')
        {
            digits = digits[1..];
        }

        if (digits.Length != 3 && digits.Length != 6)
        {
            return false;
        }

        foreach (var c in digits)
        {
            if (!char.IsAsciiHexDigit(c))
            {
                return false;
            }
        }

        var packed = uint.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        if (digits.Length == 3)
        {
            var r = (packed >> 8) & 0xF;
            var g = (packed >> 4) & 0xF;
            var b = packed & 0xF;
            packed = (r * 0x11u << 16) | (g * 0x11u << 8) | (b * 0x11u);
        }

        color = FromArgb(packed);
        return true;
    }

    /// <summary>
    /// Parses a <c>#RGB</c>, <c>RGB</c>, <c>#RRGGBB</c> or <c>RRGGBB</c> hex string.
    /// </summary>
    /// <param name="hex">The text to parse; must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="hex"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">The string is not a valid #RGB or #RRGGBB colour.</exception>
    public static Rgb FromHex(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        if (!TryFromHex(hex, out var color))
        {
            throw new FormatException($"'{hex}' is not a valid #RGB or #RRGGBB colour.");
        }

        return color;
    }

    /// <summary>
    /// Formats the colour as <c>#RRGGBB</c>.
    /// </summary>
    public string ToHex() => string.Create(CultureInfo.InvariantCulture, $"#{ToByte(R):X2}{ToByte(G):X2}{ToByte(B):X2}");
}
