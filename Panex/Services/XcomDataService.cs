using Panex.Models;
using Panex.ViewModels;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Panex.Services;

public class XcomDataService : IPhotoatomicDataService
{
    public void LoadCrossSections(IEnumerable<Element> elements, string rootPath)
    {
        if (!Directory.Exists(rootPath)) return;

        foreach (var element in elements)
        {
            string filePath = Path.Combine(rootPath, $"MDATX3.{element.Z:D3}");

            if (File.Exists(filePath))
            {
                element.PhotoatomicData = ParseMdatx3(filePath, element);
            }
        }
    }

    private List<CrossSectionCurve> ParseMdatx3(string filePath, Element element)
    {
        var curves = new List<CrossSectionCurve>();
        string text = File.ReadAllText(filePath);
        string[] tokens = text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 4)
            throw new FormatException($"Invalid XCOM file '{Path.GetFileName(filePath)}': header too short.");

        int cursor = 2; // Skip Z and Atomic Weight

        int maxEdg = ParseInt(tokens, ref cursor, filePath);
        int maxE = ParseInt(tokens, ref cursor, filePath);
        if (maxEdg < 0 || maxE <= 0)
            throw new FormatException($"Invalid XCOM header dimensions in '{Path.GetFileName(filePath)}'.");

        // IDG contains one-based post-edge indices, ordered from the K edge down.
        var edges = new (int PostIndex, double EnergyMeV)[maxEdg];
        if (maxEdg > 0)
        {
            if (cursor + maxEdg > tokens.Length)
                throw new FormatException($"Unexpected end of XCOM edge indices in '{Path.GetFileName(filePath)}'.");
            for (int i = 0; i < maxEdg; i++)
            {
                int index = ParseInt(tokens, ref cursor, filePath) - 1;
                if (index < 1 || index >= maxE || (i > 0 && index >= edges[i - 1].PostIndex))
                    throw new FormatException($"Invalid XCOM edge index in '{Path.GetFileName(filePath)}'.");
                edges[i].PostIndex = index;
            }

            string[] labels = new string[maxEdg];
            for (int i = 0; i < maxEdg; i++) labels[i] = NextToken(tokens, ref cursor, filePath); // Read ADG labels (e.g. "K", "L1")

            double[] edgeEnergies_eV = new double[maxEdg];
            for (int i = 0; i < maxEdg; i++) edgeEnergies_eV[i] = ParseDouble(tokens, ref cursor, filePath);

            for (int i = 0; i < maxEdg; i++)
            {
                edges[i].EnergyMeV = edgeEnergies_eV[i] * 1.0e-6;
                element.AbsorptionEdges.Add(new AbsorptionEdgeRow
                {
                    Element = element.Symbol,
                    Subshell = labels[i].Trim(),
                    EnergyMeV = edges[i].EnergyMeV
                });
            }
        }

        double[] energies_eV = ExtractArray(tokens, ref cursor, maxE, filePath);
        double[] coherent = ExtractArray(tokens, ref cursor, maxE, filePath);
        double[] incoherent = ExtractArray(tokens, ref cursor, maxE, filePath);
        double[] photoelectric = ExtractArray(tokens, ref cursor, maxE, filePath);
        double[] pairNuclear = ExtractArray(tokens, ref cursor, maxE, filePath);
        double[] pairElectron = ExtractArray(tokens, ref cursor, maxE, filePath);

        double[] energies_MeV = energies_eV.Select(e => e * 1.0e-6).ToArray();

        // Trailing piecewise grids used for XCOM photoelectric hybrid interpolation
        var piecewiseGrids = new List<(double[] E, double[] Xs)>();
        if (cursor < tokens.Length)
        {
            int lax = ParseInt(tokens, ref cursor, filePath);
            if (lax < 0)
                throw new FormatException($"Invalid XCOM piecewise grid count in '{Path.GetFileName(filePath)}'.");

            int[] kmx = new int[lax];
            for (int l = 0; l < lax; l++) kmx[l] = ParseInt(tokens, ref cursor, filePath);

            double[][] pEnergies = new double[lax][];
            for (int l = 0; l < lax; l++)
            {
                // Piecewise grid energies in MDATX3 are already in MeV (unlike the main grid in eV).
                pEnergies[l] = ExtractArray(tokens, ref cursor, kmx[l], filePath);
            }

            double[][] pCrossSections = new double[lax][];
            for (int l = 0; l < lax; l++) pCrossSections[l] = ExtractArray(tokens, ref cursor, kmx[l], filePath);

            for (int l = 0; l < lax; l++) piecewiseGrids.Add((pEnergies[l], pCrossSections[l]));
        }

        if (piecewiseGrids.Count != edges.Length)
            throw new FormatException($"Inconsistent XCOM edge and interval counts in '{Path.GetFileName(filePath)}'.");

        // Map standard interactions to ENDL C-codes with isXcom: true.
        curves.Add(new CrossSectionCurve(71, 0, 0, energies_MeV, coherent, isXcom: true, xcomEdges: edges));
        curves.Add(new CrossSectionCurve(72, 0, 0, energies_MeV, incoherent, isXcom: true, xcomEdges: edges));
        curves.Add(new CrossSectionCurve(73, 0, 0, energies_MeV, photoelectric, isXcom: true, xcomPiecewiseGrids: piecewiseGrids, xcomEdges: edges));
        curves.Add(new CrossSectionCurve(74, 0, 0, energies_MeV, pairNuclear, isXcom: true));
        curves.Add(new CrossSectionCurve(75, 0, 0, energies_MeV, pairElectron, isXcom: true));

        return curves;
    }

    private static string NextToken(string[] tokens, ref int cursor, string filePath)
    {
        if (cursor >= tokens.Length)
            throw new FormatException($"Unexpected end of XCOM file '{Path.GetFileName(filePath)}' at token {cursor}.");
        return tokens[cursor++];
    }

    private static int ParseInt(string[] tokens, ref int cursor, string filePath)
        => int.Parse(NextToken(tokens, ref cursor, filePath), NumberStyles.Integer, CultureInfo.InvariantCulture);

    private static double ParseDouble(string[] tokens, ref int cursor, string filePath)
        => double.Parse(NextToken(tokens, ref cursor, filePath), NumberStyles.Float, CultureInfo.InvariantCulture);

    private static double[] ExtractArray(string[] tokens, ref int cursor, int length, string filePath)
    {
        if (length < 0 || cursor + length > tokens.Length)
            throw new FormatException($"Invalid XCOM array length {length} at token {cursor} in '{Path.GetFileName(filePath)}'.");

        double[] arr = new double[length];
        for (int i = 0; i < length; i++)
        {
            arr[i] = ParseDouble(tokens, ref cursor, filePath);
        }
        return arr;
    }
}