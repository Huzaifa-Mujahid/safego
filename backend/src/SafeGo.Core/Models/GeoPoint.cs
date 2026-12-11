namespace SafeGo.Core.Models;

/// <summary>
/// A WGS-84 coordinate (latitude/longitude in degrees).
/// Small value type — copying it is cheaper than allocating a class.
/// </summary>
public readonly record struct GeoPoint(double Lat, double Lng)
{
    private const double EarthRadiusMetres = 6_371_000.0;

    /// <summary>
    /// Great-circle distance in metres using the haversine formula.
    /// Time: O(1). Accurate to roughly 0.5%, which is well below street width.
    /// </summary>
    public double DistanceTo(GeoPoint other)
    {
        double dLat = ToRadians(other.Lat - Lat);
        double dLng = ToRadians(other.Lng - Lng);

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                 + Math.Cos(ToRadians(Lat)) * Math.Cos(ToRadians(other.Lat))
                   * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);

        return 2 * EarthRadiusMetres * Math.Asin(Math.Min(1.0, Math.Sqrt(a)));
    }

    /// <summary>Stable key used as a graph node name: "33.66877,72.99891".</summary>
    public override string ToString()
        => FormattableString.Invariant($"{Lat:F5},{Lng:F5}");

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
