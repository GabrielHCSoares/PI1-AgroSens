using Agrosens.Services;
using Xunit;

namespace Agrosens.Tests;

public class GeoMathTests
{
    [Fact]
    public void AreaHectares_QuadradoDe100m_Retorna1Ha()
    {
        const double lat = -15.78;
        const double dLat = 0.000899;
        const double dLng = 0.000935;
        var pts = new List<(double lat, double lng)>
        {
            (lat, -47.9),
            (lat + dLat, -47.9),
            (lat + dLat, -47.9 + dLng),
            (lat, -47.9 + dLng),
        };

        var ha = GeoMath.AreaHectares(pts);

        Assert.InRange(ha, 0.98, 1.02);
    }

    [Fact]
    public void AreaHectares_MenosDe3Pontos_Retorna0()
    {
        var pts = new List<(double lat, double lng)> { (-15.1, -47.2), (-15.2, -47.3) };

        Assert.Equal(0, GeoMath.AreaHectares(pts));
    }

    [Fact]
    public void AreaHectares_Colineares_Retorna0()
    {
        var pts = new List<(double lat, double lng)>
        {
            (-15.1, -47.2),
            (-15.2, -47.3),
            (-15.3, -47.4),
        };

        Assert.Equal(0, GeoMath.AreaHectares(pts), 6);
    }

    [Fact]
    public void Centroid_Quadrado_RetornaCentro()
    {
        var pts = new List<(double lat, double lng)>
        {
            (0, 0),
            (0, 2),
            (2, 2),
            (2, 0),
        };

        var c = GeoMath.Centroid(pts);

        Assert.Equal(1.0, c.lat, 9);
        Assert.Equal(1.0, c.lng, 9);
    }

    [Fact]
    public void FormatHectares_UsaVirgula()
    {
        Assert.Equal("1,23", GeoMath.FormatHectares(1.2345));
    }

    [Fact]
    public void ParsePoints_Invalido_RetornaNull()
    {
        Assert.Null(GeoMath.ParsePoints("abc"));
        Assert.Null(GeoMath.ParsePoints("[[1]]"));
        Assert.Null(GeoMath.ParsePoints("{}"));
    }

    [Fact]
    public void FormatHectares_Zero_Retorna0Virgula00()
    {
        Assert.Equal("0,00", GeoMath.FormatHectares(0));
    }

    [Fact]
    public void ParsePoints_Null_RetornaNull()
    {
        Assert.Null(GeoMath.ParsePoints(null));
    }

    [Fact]
    public void ParsePoints_ValorForaDoRange_RetornaNull()
    {
        Assert.Null(GeoMath.ParsePoints("[[1e400,1]]"));
    }

    [Fact]
    public void ParsePoints_Vazio_RetornaListaVazia()
    {
        var pts = GeoMath.ParsePoints("[]");

        Assert.NotNull(pts);
        Assert.Empty(pts);
    }

    [Fact]
    public void ParsePoints_Valido_Retorna2Pontos()
    {
        var pts = GeoMath.ParsePoints("[[-15.1,-47.2],[-15.2,-47.3]]");

        Assert.NotNull(pts);
        Assert.Equal(2, pts!.Count);
        Assert.Equal(-15.1, pts[0].lat, 9);
        Assert.Equal(-47.2, pts[0].lng, 9);
        Assert.Equal(-15.2, pts[1].lat, 9);
        Assert.Equal(-47.3, pts[1].lng, 9);
    }
}
