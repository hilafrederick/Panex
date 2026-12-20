using Panex.Models;
using Panex.Services;
using Xunit;

namespace Panex.Tests;

public class XcomDataServiceTests
{
    private static Element Load(int z)
    {
        var element = new Element { Z = z };
        var directory = Path.Combine(AppContext.BaseDirectory, "Data", "PA_NIST_XCOM");
        new XcomDataService().LoadCrossSections(new[] { element }, directory);
        return element;
    }

    [Theory]
    [InlineData(71, 196.8)]
    [InlineData(72, 9.702)]
    public void Selenium_ScatteringIsSmoothBelowKGroup(int channel, double nistBarns)
    {
        // Se has two different knots only 0.1 eV apart at the K edge.
        var curve = Assert.IsType<CrossSectionCurve>(Load(34).GetPhotoatomicCurve(channel, 0));
        Assert.InRange(Math.Abs(curve.Interpolate(0.01134) / nistBarns - 1), 0, 0.0005);
        Assert.Contains(curve.Energies, e => Math.Abs(e - 0.0126577) < 1e-12);
        Assert.Contains(curve.Energies, e => Math.Abs(e - 0.0126578) < 1e-12);
    }

    [Fact]
    public void Rubidium_PhotoelectricUsesPostEdgeKnotDespiteRoundedIntervalEndpoint()
    {
        var curve = Assert.IsType<CrossSectionCurve>(Load(37).GetPhotoatomicCurve(73, 0));
        // The interval endpoint is rounded to 15.2000 keV in MDATX3.037.
        Assert.InRange(curve.Interpolate(0.0151996), 2433, 2436);
        Assert.Equal(16970, curve.Interpolate(0.0151997), 6);
        Assert.InRange(curve.Interpolate(0.01556), 15975, 15985);
        Assert.InRange(curve.Interpolate(0.01922), 9271, 9281);
        Assert.Equal(8357, curve.Interpolate(0.020), 6);
    }

    [Fact]
    public void AllBundledEdges_SwitchToUpperPhotoelectricBranchAtDeclaredEnergy()
    {
        int count = 0;
        for (int z = 1; z <= 100; z++)
        {
            var element = Load(z);
            var curve = Assert.IsType<CrossSectionCurve>(element.GetPhotoatomicCurve(73, 0));
            foreach (var edge in element.AbsorptionEdges)
            {
                double e = edge.EnergyMeV;
                double below = curve.Interpolate(e * (1 - 1e-6));
                double at = curve.Interpolate(e);
                double above = curve.Interpolate(e * (1 + 1e-6));
                Assert.True(below > 0 && above > below && Math.Abs(at / above - 1) < 1e-4,
                    $"Z={z}, {edge.Subshell} at {e} MeV: {below}, {at}, {above} b");
                count++;
            }
        }
        Assert.Equal(568, count);
    }
}
