using System.Globalization;
using System.Text.Json;

namespace Agrosens.Services;

/// <summary>
/// Geometria pura para áreas marcadas no mapa. Sem dependências Android.
/// Pontos são (lat, lng) em graus decimais.
/// </summary>
public static class GeoMath
{
    private const double MetersPerDegree = 111320.0;

    /// <summary>Área do polígono em hectares. 0 se houver menos de 3 pontos.</summary>
    public static double AreaHectares(IReadOnlyList<(double lat, double lng)> pts)
    {
        if (pts == null || pts.Count < 3) return 0;

        double latMean = 0;
        foreach (var p in pts) latMean += p.lat;
        latMean /= pts.Count;

        double cosLat = Math.Cos(latMean * Math.PI / 180.0);
        double lng0 = pts[0].lng;

        // Projeção equiretangular local, em metros.
        var xs = new double[pts.Count];
        var ys = new double[pts.Count];
        for (int i = 0; i < pts.Count; i++)
        {
            xs[i] = (pts[i].lng - lng0) * cosLat * MetersPerDegree;
            ys[i] = pts[i].lat * MetersPerDegree;
        }

        // Fórmula do polígono (shoelace).
        double sum = 0;
        for (int i = 0; i < pts.Count; i++)
        {
            int j = (i + 1) % pts.Count;
            sum += xs[i] * ys[j] - xs[j] * ys[i];
        }

        double areaM2 = Math.Abs(sum) / 2.0;
        return areaM2 / 10000.0;
    }

    /// <summary>Média aritmética dos vértices.</summary>
    public static (double lat, double lng) Centroid(IReadOnlyList<(double lat, double lng)> pts)
    {
        if (pts == null || pts.Count == 0) return (0, 0);

        double lat = 0, lng = 0;
        foreach (var p in pts)
        {
            lat += p.lat;
            lng += p.lng;
        }
        return (lat / pts.Count, lng / pts.Count);
    }

    /// <summary>Formata hectares com 2 casas e vírgula decimal (pt-BR). Ex.: "12,34".</summary>
    public static string FormatHectares(double ha)
    {
        return ha.ToString("F2", CultureInfo.InvariantCulture).Replace('.', ',');
    }

    /// <summary>
    /// Lê JSON no formato [[lat,lng],...]. Retorna null se o JSON for inválido
    /// ou o formato estiver errado; lista vazia para "[]".
    /// </summary>
    public static List<(double lat, double lng)>? ParsePoints(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;

            var result = new List<(double lat, double lng)>();
            foreach (var p in doc.RootElement.EnumerateArray())
            {
                if (p.ValueKind == JsonValueKind.Array && p.GetArrayLength() == 2 &&
                    p[0].ValueKind == JsonValueKind.Number &&
                    p[1].ValueKind == JsonValueKind.Number)
                {
                    double lat = p[0].GetDouble();
                    double lng = p[1].GetDouble();
                    // 1e400 vira Infinity sem exceção; coordenada não finita é inválida.
                    if (!double.IsFinite(lat) || !double.IsFinite(lng)) return null;
                    result.Add((lat, lng));
                }
                else
                {
                    return null;
                }
            }
            return result;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or OverflowException)
        {
            return null;
        }
    }
}
