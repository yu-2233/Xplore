using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Xplore
{
    internal sealed class ElementScattering
    {
        public string Symbol;
        public int Z;
        public double A0, B0, A1, B1, A2, B2, A3, B3;

        public double Factor(double s2)
        {
            double sum =
                A0 * Math.Exp(-B0 * s2) +
                A1 * Math.Exp(-B1 * s2) +
                A2 * Math.Exp(-B2 * s2) +
                A3 * Math.Exp(-B3 * s2);
            return Z - 41.78214 * s2 * sum;
        }
    }

    internal static class ScatteringFactors
    {
        private static Dictionary<string, ElementScattering> _bySymbol;

        private static void Init()
        {
            Dictionary<string, ElementScattering> map =
                new Dictionary<string, ElementScattering>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < ScatteringData.Entries.Length; i++)
            {
                string entry = ScatteringData.Entries[i];
                string[] parts = entry.Split('|');
                if (parts.Length != 3) continue;
                ElementScattering element = new ElementScattering();
                element.Symbol = parts[0];
                int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out element.Z);
                string[] coeffs = parts[2].Split(',');
                if (coeffs.Length >= 8)
                {
                    double[] values = new double[8];
                    for (int k = 0; k < 8; k++)
                    {
                        double.TryParse(coeffs[k], NumberStyles.Float, CultureInfo.InvariantCulture, out values[k]);
                    }
                    element.A0 = values[0]; element.B0 = values[1];
                    element.A1 = values[2]; element.B1 = values[3];
                    element.A2 = values[4]; element.B2 = values[5];
                    element.A3 = values[6]; element.B3 = values[7];
                }
                map[element.Symbol] = element;
            }
            _bySymbol = map;
        }

        public static ElementScattering Get(string symbol)
        {
            if (_bySymbol == null) Init();
            ElementScattering element;
            if (_bySymbol.TryGetValue((symbol ?? "").Trim(), out element)) return element;
            throw new ArgumentException(L.F("Unknown element symbol: {0}", symbol));
        }

        public static bool TryGet(string symbol, out ElementScattering element)
        {
            if (_bySymbol == null) Init();
            return _bySymbol.TryGetValue((symbol ?? "").Trim(), out element);
        }

        public static string NormalizeSymbol(string raw)
        {
            if (_bySymbol == null) Init();
            if (string.IsNullOrEmpty(raw)) return "";
            string text = raw.Trim();
            StringBuilder letters = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsLetter(c)) letters.Append(c);
                else if (letters.Length > 0) break;
            }
            if (letters.Length == 0) return "";
            string two = letters.Length >= 2 ? letters.ToString(0, 2) : letters.ToString();
            ElementScattering element;
            if (_bySymbol.TryGetValue(two, out element)) return element.Symbol;
            string one = letters.ToString(0, 1);
            if (_bySymbol.TryGetValue(one, out element)) return element.Symbol;
            if (_bySymbol.TryGetValue(letters.ToString(), out element)) return element.Symbol;
            return two.Length > 0 ? char.ToUpperInvariant(two[0]) + two.Substring(1).ToLowerInvariant() : "";
        }
    }
}
