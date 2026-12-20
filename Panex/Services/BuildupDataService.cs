using System.Collections.Generic;
using System.IO;
using System.Linq;
using Panex.Models;

namespace Panex.Services;

public class BuildupDataService
{
    public void LoadParameters(IEnumerable<Element> elements, string ebfCsvPath, string eabfCsvPath)
    {
        var elementDict = elements.ToDictionary(e => e.Z);

        LoadFile(ebfCsvPath, elementDict, BuildupFactorType.Exposure);
        LoadFile(eabfCsvPath, elementDict, BuildupFactorType.EnergyAbsorption);
    }

    private void LoadFile(string path, Dictionary<int, Element> elements, BuildupFactorType type)
    {
        if (!File.Exists(path)) return;

        // Assumes CSV format: Z, Energy_MeV, a, b, c, d, Xk
        foreach (var line in File.ReadAllLines(path).Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.Split(',');
            if (parts.Length < 7) continue;

            if (!int.TryParse(parts[0], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int z))
                continue;

            if (elements.TryGetValue(z, out Element? element) &&
                double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double energyMeV) &&
                double.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double a) &&
                double.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double b) &&
                double.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double c) &&
                double.TryParse(parts[5], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double d) &&
                double.TryParse(parts[6], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double xk))
            {
                var gp = new GpParameters
                {
                    EnergyMeV = energyMeV,
                    A = a,
                    B = b,
                    C = c,
                    D = d,
                    Xk = xk
                };

                if (type == BuildupFactorType.Exposure)
                    element.EbfParameters[gp.EnergyMeV] = gp;
                else
                    element.EabfParameters[gp.EnergyMeV] = gp;
            }
        }
    }
}