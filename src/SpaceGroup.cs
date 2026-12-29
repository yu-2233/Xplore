// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Xplore
{
    internal sealed class SymOp
    {
        public const int Denominator = 24;
        public readonly int[] Rotation = new int[9];
        public readonly int[] Translation = new int[3];

        public SymOp(int[] rotation, int[] translation)
        {
            for (int i = 0; i < 9; i++) Rotation[i] = rotation[i];
            for (int i = 0; i < 3; i++) Translation[i] = Wrap(translation[i]);
        }

        public string Key
        {
            get
            {
                StringBuilder sb = new StringBuilder(24);
                for (int i = 0; i < 9; i++)
                {
                    sb.Append(Rotation[i].ToString(CultureInfo.InvariantCulture));
                    sb.Append(',');
                }
                for (int i = 0; i < 3; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(Translation[i].ToString(CultureInfo.InvariantCulture));
                }
                return sb.ToString();
            }
        }

        public static int Wrap(int value)
        {
            int result = value % Denominator;
            if (result < 0) result += Denominator;
            return result;
        }

        public void Apply(double x, double y, double z, out double ox, out double oy, out double oz)
        {
            double scale = 1.0 / Denominator;
            ox = Rotation[0] * x + Rotation[1] * y + Rotation[2] * z + Translation[0] * scale;
            oy = Rotation[3] * x + Rotation[4] * y + Rotation[5] * z + Translation[1] * scale;
            oz = Rotation[6] * x + Rotation[7] * y + Rotation[8] * z + Translation[2] * scale;
        }

        public static SymOp Identity()
        {
            return new SymOp(
                new int[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 },
                new int[] { 0, 0, 0 });
        }

        public static SymOp Compose(SymOp first, SymOp second)
        {
            int[] rotation = new int[9];
            int[] translation = new int[3];
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    int sum = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        sum += first.Rotation[i * 3 + k] * second.Rotation[k * 3 + j];
                    }
                    rotation[i * 3 + j] = sum;
                }
                int t = first.Translation[i];
                for (int k = 0; k < 3; k++)
                {
                    t += first.Rotation[i * 3 + k] * second.Translation[k];
                }
                translation[i] = Wrap(t);
            }
            return new SymOp(rotation, translation);
        }
    }

    internal static class SpaceGroups
    {
        private const string Digits = "0123456789abcdefghijklmnopqrstuv";
        private static readonly Dictionary<int, SymOp[]> Cache = new Dictionary<int, SymOp[]>();
        private static Dictionary<string, int> _hmMap;
        private static Dictionary<string, int> _standardHmMap;

        public static SymOp[] FromNumber(int number)
        {
            if (number < 1 || number > 230)
            {
                throw new ArgumentOutOfRangeException("number", L.F("Space group number must be 1-230 (got {0}).", number));
            }
            SymOp[] cached;
            if (Cache.TryGetValue(number, out cached)) return cached;

            string data = SpaceGroupData.Generators[number];
            List<SymOp> generators = new List<SymOp>();
            if (!string.IsNullOrEmpty(data))
            {
                string[] codes = data.Split('/');
                for (int c = 0; c < codes.Length; c++)
                {
                    string code = codes[c].Trim();
                    if (code.Length != 12) continue;
                    int[] rotation = new int[9];
                    int[] translation = new int[3];
                    for (int i = 0; i < 9; i++)
                    {
                        char ch = code[i];
                        rotation[i] = ch == '1' ? 1 : (ch == '2' ? -1 : 0);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        int index = Digits.IndexOf(code[9 + i]);
                        translation[i] = index < 0 ? 0 : index;
                    }
                    generators.Add(new SymOp(rotation, translation));
                }
            }
            SymOp identity = SymOp.Identity();
            List<SymOp> ops = new List<SymOp>();
            Dictionary<string, bool> seen = new Dictionary<string, bool>();
            Queue<SymOp> queue = new Queue<SymOp>();
            ops.Add(identity);
            seen[identity.Key] = true;
            queue.Enqueue(identity);
            while (queue.Count > 0)
            {
                SymOp current = queue.Dequeue();
                for (int g = 0; g < generators.Count; g++)
                {
                    SymOp[] next = new SymOp[]
                    {
                        SymOp.Compose(generators[g], current),
                        SymOp.Compose(current, generators[g])
                    };
                    for (int n = 0; n < next.Length; n++)
                    {
                        string key = next[n].Key;
                        if (seen.ContainsKey(key)) continue;
                        if (ops.Count > 512)
                        {
                            throw new InvalidOperationException(
                                L.F("Symmetry generators for space group {0} did not close.", number));
                        }
                        seen[key] = true;
                        ops.Add(next[n]);
                        queue.Enqueue(next[n]);
                    }
                }
            }
            cached = ops.ToArray();
            Cache[number] = cached;
            return cached;
        }

        // Close the group generated by the supplied operations so partial
        // generator lists can be detected and completed instead of silently
        // treating the raw list as the full symmetry of the structure.
        public static SymOp[] CloseSymOps(IList<SymOp> operations)
        {
            if (operations == null) throw new ArgumentNullException("operations");
            List<SymOp> ops = new List<SymOp>();
            Dictionary<string, bool> seen = new Dictionary<string, bool>();
            Queue<SymOp> queue = new Queue<SymOp>();
            SymOp identity = SymOp.Identity();
            ops.Add(identity);
            seen[identity.Key] = true;
            queue.Enqueue(identity);
            for (int i = 0; i < operations.Count; i++)
            {
                SymOp op = operations[i];
                if (op == null) continue;
                string key = op.Key;
                if (seen.ContainsKey(key)) continue;
                seen[key] = true;
                ops.Add(op);
                queue.Enqueue(op);
            }
            List<SymOp> generators = new List<SymOp>(operations);
            for (int i = 0; i < generators.Count; i++)
            {
                if (generators[i] != null) continue;
                generators.RemoveAt(i);
                i--;
            }
            while (queue.Count > 0)
            {
                SymOp current = queue.Dequeue();
                for (int g = 0; g < generators.Count; g++)
                {
                    SymOp[] next = new SymOp[]
                    {
                        SymOp.Compose(generators[g], current),
                        SymOp.Compose(current, generators[g])
                    };
                    for (int n = 0; n < next.Length; n++)
                    {
                        string key = next[n].Key;
                        if (seen.ContainsKey(key)) continue;
                        if (ops.Count > 512)
                        {
                            throw new InvalidOperationException(
                                L.T("Symmetry operations did not close to a finite group."));
                        }
                        seen[key] = true;
                        ops.Add(next[n]);
                        queue.Enqueue(next[n]);
                    }
                }
            }
            return ops.ToArray();
        }

        public static bool SameOperationSet(SymOp[] first, SymOp[] second)
        {
            if (first == null || second == null) return false;
            if (first.Length != second.Length) return false;
            HashSet<string> keys = new HashSet<string>();
            for (int i = 0; i < second.Length; i++)
            {
                if (second[i] == null) return false;
                keys.Add(second[i].Key);
            }
            for (int i = 0; i < first.Length; i++)
            {
                if (first[i] == null || !keys.Contains(first[i].Key)) return false;
            }
            return true;
        }

        public static SymOp[] ParseSymOpStrings(IList<string> expressions)
        {
            if (expressions == null) throw new ArgumentNullException("expressions");
            List<SymOp> ops = new List<SymOp>();
            Dictionary<string, bool> seen = new Dictionary<string, bool>();
            for (int i = 0; i < expressions.Count; i++)
            {
                SymOp op = ParseXyz(expressions[i]);
                string key = op.Key;
                if (seen.ContainsKey(key)) continue;
                seen[key] = true;
                ops.Add(op);
            }
            return ops.ToArray();
        }

        public static SymOp ParseXyz(string expression)
        {
            if (string.IsNullOrEmpty(expression))
            {
                throw new FormatException(L.F("Invalid symmetry operation: {0}", expression ?? ""));
            }
            string text = expression.Trim().Replace("\u2212", "-").ToLowerInvariant();
            text = System.Text.RegularExpressions.Regex.Replace(text, "\\s+", "");
            string[] parts = text.Split(',');
            if (parts.Length != 3)
            {
                throw new FormatException(L.F("Invalid symmetry operation: {0}", expression));
            }

            int[] rotation = new int[9];
            int[] translation = new int[3];
            for (int row = 0; row < 3; row++)
            {
                int[] coefficients = new int[3];
                bool[] seenVariable = new bool[3];
                Rational constant = new Rational(0, 1);
                string part = parts[row];
                int pos = 0;
                while (pos < part.Length)
                {
                    int sign = 1;
                    if (part[pos] == '+' || part[pos] == '-')
                    {
                        if (part[pos] == '-') sign = -1;
                        pos++;
                    }
                    if (pos >= part.Length)
                    {
                        throw new FormatException(L.F("Invalid symmetry operation: {0}", expression));
                    }
                    int start = pos;
                    while (pos < part.Length && part[pos] != '+' && part[pos] != '-') pos++;
                    string token = part.Substring(start, pos - start);
                    if (token.Length == 0)
                    {
                        throw new FormatException(L.F("Invalid symmetry operation: {0}", expression));
                    }

                    int variable = VariableIndex(token);
                    if (variable >= 0)
                    {
                        if (seenVariable[variable])
                        {
                            throw new FormatException(L.F("Invalid symmetry operation: {0}", expression));
                        }
                        seenVariable[variable] = true;
                        coefficients[variable] = sign;
                    }
                    else
                    {
                        Rational value;
                        if (!TryParseRational(token, out value))
                        {
                            throw new FormatException(L.F("Invalid symmetry operation: {0}", expression));
                        }
                        if (sign < 0) value = new Rational(-value.Numerator, value.Denominator);
                        try
                        {
                            constant = constant.Add(value);
                        }
                        catch (OverflowException)
                        {
                            throw new FormatException(L.F("Invalid symmetry operation: {0}", expression));
                        }
                    }
                }
                if (part.Length == 0)
                {
                    throw new FormatException(L.F("Invalid symmetry operation: {0}", expression));
                }
                for (int col = 0; col < 3; col++) rotation[row * 3 + col] = coefficients[col];

                // SymOp stores translations exactly on a 1/24 grid.  Reduce first so
                // 2/48 is accepted as 1/24 while 1/7 is rejected rather than rounded.
                long numerator = constant.Numerator % constant.Denominator;
                if (numerator < 0) numerator += constant.Denominator;
                if (constant.Denominator > SymOp.Denominator ||
                    SymOp.Denominator % constant.Denominator != 0)
                {
                    throw new FormatException(L.F("Invalid symmetry operation: {0}", expression));
                }
                translation[row] = (int)(numerator * (SymOp.Denominator / constant.Denominator));
            }

            int determinant =
                rotation[0] * (rotation[4] * rotation[8] - rotation[5] * rotation[7]) -
                rotation[1] * (rotation[3] * rotation[8] - rotation[5] * rotation[6]) +
                rotation[2] * (rotation[3] * rotation[7] - rotation[4] * rotation[6]);
            if ((determinant != 1 && determinant != -1) ||
                !IsCrystallographicRotation(rotation))
            {
                throw new FormatException(L.F("Invalid symmetry operation: {0}", expression));
            }
            return new SymOp(rotation, translation);
        }

        private static int VariableIndex(string token)
        {
            if (token.Length == 1)
            {
                if (token[0] == 'x') return 0;
                if (token[0] == 'y') return 1;
                if (token[0] == 'z') return 2;
            }
            if (token.Length == 2 && token[0] == '1')
            {
                if (token[1] == 'x') return 0;
                if (token[1] == 'y') return 1;
                if (token[1] == 'z') return 2;
            }
            return -1;
        }

        private static bool TryParseRational(string token, out Rational value)
        {
            value = new Rational(0, 1);
            if (string.IsNullOrEmpty(token)) return false;
            int slash = token.IndexOf('/');
            if (slash >= 0)
            {
                if (slash != token.LastIndexOf('/') || slash == 0 || slash == token.Length - 1) return false;
                long numerator;
                long denominator;
                if (!TryParseInteger(token.Substring(0, slash), out numerator)) return false;
                if (!TryParseInteger(token.Substring(slash + 1), out denominator)) return false;
                if (denominator <= 0) return false;
                try { value = new Rational(numerator, denominator); }
                catch (OverflowException) { return false; }
                return true;
            }

            int point = token.IndexOf('.');
            if (point < 0)
            {
                long integer;
                if (!TryParseInteger(token, out integer)) return false;
                try { value = new Rational(integer, 1); }
                catch (OverflowException) { return false; }
                return true;
            }
            if (point != token.LastIndexOf('.')) return false;
            string wholeText = token.Substring(0, point);
            string fractionText = token.Substring(point + 1);
            if (wholeText.Length == 0 && fractionText.Length == 0) return false;
            if (wholeText.Length > 0 && !IsDigits(wholeText)) return false;
            if (fractionText.Length > 0 && !IsDigits(fractionText)) return false;
            long whole = 0;
            if (wholeText.Length > 0 && !TryParseInteger(wholeText, out whole)) return false;
            long fraction = 0;
            if (fractionText.Length > 0 && !TryParseInteger(fractionText, out fraction)) return false;
            long decimalDenominator = 1;
            try
            {
                for (int i = 0; i < fractionText.Length; i++) checked { decimalDenominator *= 10; }
                long numerator = checked(whole * decimalDenominator + fraction);
                value = new Rational(numerator, decimalDenominator);
            }
            catch (OverflowException) { return false; }
            return true;
        }

        private static bool TryParseInteger(string text, out long value)
        {
            return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static bool IsDigits(string text)
        {
            if (text.Length == 0) return false;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9') return false;
            }
            return true;
        }

        private sealed class Rational
        {
            public long Numerator;
            public long Denominator;

            public Rational(long numerator, long denominator)
            {
                if (denominator == 0 || numerator == long.MinValue) throw new OverflowException();
                if (denominator < 0)
                {
                    numerator = -numerator;
                    denominator = -denominator;
                }
                long a = numerator < 0 ? -numerator : numerator;
                long b = denominator;
                while (b != 0)
                {
                    long remainder = a % b;
                    a = b;
                    b = remainder;
                }
                if (a != 0)
                {
                    numerator /= a;
                    denominator /= a;
                }
                Numerator = numerator;
                Denominator = denominator;
            }

            public Rational Add(Rational other)
            {
                return new Rational(
                    checked(Numerator * other.Denominator + other.Numerator * Denominator),
                    checked(Denominator * other.Denominator));
            }
        }

        // Convert the built-in hexagonal setting of an R space group to the
        // primitive rhombohedral basis.  P maps rhombohedral fractional
        // coordinates to hexagonal fractional coordinates; Pinv is exact and
        // integral, so both rotations and translations remain representable.
        public static SymOp[] ToRhombohedralSetting(SymOp[] operations)
        {
            if (operations == null) throw new ArgumentNullException("operations");
            int[] pinv = new int[] { 1, 0, 1, -1, 1, 1, 0, -1, 1 };
            int[] p = new int[] { 2, -1, -1, 1, 1, -2, 1, 1, 1 };
            List<SymOp> result = new List<SymOp>();
            HashSet<string> seen = new HashSet<string>();
            for (int opIndex = 0; opIndex < operations.Length; opIndex++)
            {
                SymOp op = operations[opIndex];
                int[] rotation = new int[9];
                for (int row = 0; row < 3; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        int sum = 0;
                        for (int k = 0; k < 3; k++)
                        {
                            for (int m = 0; m < 3; m++)
                            {
                                sum += pinv[row * 3 + k] * op.Rotation[k * 3 + m] * p[m * 3 + col];
                            }
                        }
                        if (sum % 3 != 0)
                        {
                            throw new InvalidOperationException(L.T("Cannot convert symmetry operations to rhombohedral axes."));
                        }
                        rotation[row * 3 + col] = sum / 3;
                    }
                }
                int[] translation = new int[3];
                for (int row = 0; row < 3; row++)
                {
                    int sum = 0;
                    for (int k = 0; k < 3; k++) sum += pinv[row * 3 + k] * op.Translation[k];
                    translation[row] = SymOp.Wrap(sum);
                }
                SymOp converted = new SymOp(rotation, translation);
                int determinant =
                    rotation[0] * (rotation[4] * rotation[8] - rotation[5] * rotation[7]) -
                    rotation[1] * (rotation[3] * rotation[8] - rotation[5] * rotation[6]) +
                    rotation[2] * (rotation[3] * rotation[7] - rotation[4] * rotation[6]);
                if ((determinant != 1 && determinant != -1) ||
                    !IsCrystallographicRotation(rotation))
                {
                    throw new InvalidOperationException(L.T("Cannot convert symmetry operations to rhombohedral axes."));
                }
                if (seen.Add(converted.Key)) result.Add(converted);
            }
            return result.ToArray();
        }

        private static bool IsCrystallographicRotation(int[] rotation)
        {
            if (rotation == null || rotation.Length != 9) return false;
            for (int i = 0; i < rotation.Length; i++)
            {
                if (rotation[i] < -1 || rotation[i] > 1) return false;
            }

            // Integer unimodular crystallographic rotations in three dimensions
            // have order at most six.  Check R^n = I explicitly so infinite-order
            // shears such as (x+y, y, z) cannot enter symmetry expansion.
            int[] power = new int[]
            {
                1, 0, 0,
                0, 1, 0,
                0, 0, 1
            };
            for (int n = 1; n <= 6; n++)
            {
                power = MultiplyRotation(power, rotation);
                if (power[0] == 1 && power[1] == 0 && power[2] == 0 &&
                    power[3] == 0 && power[4] == 1 && power[5] == 0 &&
                    power[6] == 0 && power[7] == 0 && power[8] == 1)
                {
                    return true;
                }
            }
            return false;
        }

        private static int[] MultiplyRotation(int[] first, int[] second)
        {
            int[] product = new int[9];
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    int sum = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        sum += first[row * 3 + k] * second[k * 3 + col];
                    }
                    product[row * 3 + col] = sum;
                }
            }
            return product;
        }

        public static string NormalizeHm(string hm)
        {
            if (string.IsNullOrEmpty(hm)) return "";
            string text = hm.Trim().Trim('"', '\'').Replace("\u2212", "-").ToLowerInvariant();
            text = System.Text.RegularExpressions.Regex.Replace(text, "\\s+", "");
            return text;
        }

        private static void EnsureHmMaps()
        {
            if (_hmMap == null)
            {
                Dictionary<string, int> map = new Dictionary<string, int>();
                string[] pairs = SpaceGroupData.HmMap.Split(';');
                for (int i = 0; i < pairs.Length; i++)
                {
                    int eq = pairs[i].IndexOf('=');
                    if (eq <= 0) continue;
                    string name = pairs[i].Substring(0, eq);
                    int number;
                    if (!int.TryParse(pairs[i].Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                    {
                        continue;
                    }
                    map[name] = number;
                }
                _hmMap = map;
            }
            if (_standardHmMap == null)
            {
                Dictionary<string, int> standard = new Dictionary<string, int>();
                string[] pairs = SpaceGroupStandardData.Aliases.Split(';');
                for (int i = 0; i < pairs.Length; i++)
                {
                    int eq = pairs[i].IndexOf('=');
                    if (eq <= 0) continue;
                    string name = pairs[i].Substring(0, eq);
                    int number;
                    if (!int.TryParse(pairs[i].Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                    {
                        continue;
                    }
                    standard[name] = number;
                }
                _standardHmMap = standard;
            }
        }

        private static string BaseHmKey(string key)
        {
            int colon = key.IndexOf(':');
            return colon > 0 ? key.Substring(0, colon) : key;
        }

        public static int? FindNumberByHm(string hm)
        {
            string key = NormalizeHm(hm);
            if (key.Length == 0) return null;
            EnsureHmMaps();
            int found;
            if (_hmMap.TryGetValue(key, out found)) return found;
            string baseKey = BaseHmKey(key);
            if (baseKey.Length != key.Length && _hmMap.TryGetValue(baseKey, out found)) return found;
            if (_standardHmMap.TryGetValue(key, out found)) return found;
            if (baseKey.Length != key.Length && _standardHmMap.TryGetValue(baseKey, out found)) return found;
            return null;
        }

        // Returns true when hm is an exact standard-setting symbol for the given
        // number, or when no H-M symbol was supplied at all. Settings suffixes
        // such as ":c", ":1", ":2", ":H" or ":R" must NOT be stripped here: the
        // built-in generators correspond to one specific standard axis/origin
        // setting only, so suffixed symbols need explicit symmetry operations.
        public static bool IsStandardHmSetting(string hm, int number)
        {
            string key = NormalizeHm(hm);
            if (key.Length == 0) return true;
            EnsureHmMaps();
            int found;
            return _standardHmMap.TryGetValue(key, out found) && found == number;
        }

        // R-centred groups may carry an explicit hexagonal (:H) or rhombohedral
        // (:R) setting suffix. Only those two suffixes are accepted, and the
        // caller must additionally verify that the suffix matches the cell.
        public static bool IsStandardRhombohedralHmSuffix(string hm, int number)
        {
            if (number != 146 && number != 148 && number != 155 && number != 160 &&
                number != 161 && number != 166 && number != 167)
            {
                return false;
            }
            string key = NormalizeHm(hm);
            int colon = key.IndexOf(':');
            if (colon <= 0) return false;
            string suffix = key.Substring(colon + 1);
            if (suffix != "h" && suffix != "r") return false;
            EnsureHmMaps();
            int found;
            return _standardHmMap.TryGetValue(key.Substring(0, colon), out found) && found == number;
        }

        // 0 triclinic, 1 monoclinic, 2 orthorhombic, 3 tetragonal, 4 trigonal/hexagonal, 5 cubic
        public static int CrystalSystemFromNumber(int number)
        {
            if (number <= 2) return 0;
            if (number <= 15) return 1;
            if (number <= 74) return 2;
            if (number <= 142) return 3;
            if (number <= 194) return 4;
            return 5;
        }
    }
}
