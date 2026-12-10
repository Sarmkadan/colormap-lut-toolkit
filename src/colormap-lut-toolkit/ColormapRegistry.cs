using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace ColormapLutToolkit;

/// <summary>
/// A thread-safe, case-insensitive name lookup for colormaps. Names ending in <c>_r</c> resolve to reversed maps.
/// </summary>
public sealed class ColormapRegistry
{
    private readonly ConcurrentDictionary<string, Colormap> _maps = new(StringComparer.OrdinalIgnoreCase);

    // Reversed instances keyed by base name; the source reference is kept so an overwritten base map is never served stale.
    private readonly ConcurrentDictionary<string, (Colormap Source, Colormap Reversed)> _reversed = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets a shared registry pre-populated with <see cref="Colormaps.All"/>.
    /// </summary>
    public static ColormapRegistry Default { get; } = CreateWithBuiltIns();

    /// <summary>
    /// Gets the registered names in alphabetical order.
    /// </summary>
    public IReadOnlyList<string> Names => _maps.Keys.Order(StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>
    /// Creates a registry containing all built-in colormaps.
    /// </summary>
    public static ColormapRegistry CreateWithBuiltIns()
    {
        var registry = new ColormapRegistry();
        foreach (var map in Colormaps.All)
        {
            registry.Register(map);
        }

        return registry;
    }

    /// <summary>
    /// Registers a colormap under its name.
    /// </summary>
    /// <param name="colormap">The colormap.</param>
    /// <param name="overwrite">Whether to replace an existing map with the same name.</param>
    /// <exception cref="InvalidOperationException">A map with the same name exists and <paramref name="overwrite"/> is false.</exception>
    public void Register(Colormap colormap, bool overwrite = false)
    {
        ArgumentNullException.ThrowIfNull(colormap);
        if (overwrite)
        {
            _maps[colormap.Name] = colormap;
        }
        else if (!_maps.TryAdd(colormap.Name, colormap))
        {
            throw new InvalidOperationException($"A colormap named '{colormap.Name}' is already registered.");
        }
    }

    /// <summary>
    /// Tries to find a colormap by name; <c>name_r</c> yields the reversed map.
    /// </summary>
    /// <remarks>
    /// An exact registered name (including one ending in <c>_r</c>) takes precedence over the reversed form of a shorter name.
    /// Reversed maps are cached per base map, so repeated lookups of the same name return the same instance until the base map is overwritten.
    /// </remarks>
    public bool TryGet(string name, [NotNullWhen(true)] out Colormap? colormap)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (_maps.TryGetValue(name, out colormap))
        {
            return true;
        }

        if (name.EndsWith("_r", StringComparison.OrdinalIgnoreCase) && _maps.TryGetValue(name[..^2], out var baseMap))
        {
            colormap = GetReversed(baseMap);
            return true;
        }

        colormap = null;
        return false;
    }

    /// <summary>
    /// Gets a colormap by name.
    /// </summary>
    /// <exception cref="KeyNotFoundException">No colormap with this name is registered.</exception>
    public Colormap Get(string name) =>
        TryGet(name, out var map) ? map : throw new KeyNotFoundException($"Unknown colormap '{name}'.");

    private Colormap GetReversed(Colormap source) =>
        _reversed.AddOrUpdate(
            source.Name,
            static (_, src) => (src, src.Reversed()),
            static (_, existing, src) => ReferenceEquals(existing.Source, src) ? existing : (src, src.Reversed()),
            source).Reversed;
}
