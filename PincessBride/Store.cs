using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PincessBride
{
    // One saved pin, in whole metres.
    internal struct Saved
    {
        public Kind Kind;
        public int Sub;        // which dungeon, boss or boat name
        public int X, Y, Z;
        public int Visit;      // in-game day of your last visit, -1 for none
        public bool Dismissed; // you deleted the pin
    }

    // The compact text kept in your character save, one world per entry:
    // records split by ';', each a letter for the kind (and a digit for the
    // dungeon, boss or boat name), then x,y,z, then @day if visited and ! if deleted.
    // A troll cave visited on day 12 reads "D1-248,31,-431@12".
    // Pure C#, so it can be tested outside the game.
    internal static class Store
    {
        private const string Letters = "DPCcsfhtlgrvb";

        private static bool HasSub(Kind kind)
        {
            return kind == Kind.Dungeon || kind == Kind.Vegvisir || kind == Kind.Boat;
        }

        internal static string Encode(IEnumerable<Saved> pins)
        {
            StringBuilder sb = new StringBuilder();
            foreach (Saved p in pins)
            {
                if (sb.Length > 0)
                {
                    sb.Append(';');
                }
                sb.Append(Letters[(int)p.Kind]);
                if (HasSub(p.Kind))
                {
                    sb.Append((char)('0' + Math.Max(0, Math.Min(9, p.Sub))));
                }
                sb.Append(p.X.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(p.Y.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(p.Z.ToString(CultureInfo.InvariantCulture));
                if (p.Visit >= 0)
                {
                    sb.Append('@').Append(p.Visit.ToString(CultureInfo.InvariantCulture));
                }
                if (p.Dismissed)
                {
                    sb.Append('!');
                }
            }
            return sb.ToString();
        }

        internal static List<Saved> Decode(string text)
        {
            List<Saved> pins = new List<Saved>();
            if (string.IsNullOrEmpty(text))
            {
                return pins;
            }
            foreach (string raw in text.Split(';'))
            {
                string t = raw.Trim();
                if (t.Length < 6)
                {
                    continue;
                }
                int kind = Letters.IndexOf(t[0]);
                if (kind < 0)
                {
                    continue;
                }
                Saved p = new Saved { Kind = (Kind)kind, Visit = -1 };
                int at = 1;
                if (HasSub(p.Kind) && char.IsDigit(t[1]))
                {
                    p.Sub = t[1] - '0';
                    at = 2;
                }
                string rest = t.Substring(at);
                if (rest.EndsWith("!"))
                {
                    p.Dismissed = true;
                    rest = rest.Substring(0, rest.Length - 1);
                }
                int visitAt = rest.IndexOf('@');
                if (visitAt >= 0)
                {
                    int visit;
                    if (int.TryParse(rest.Substring(visitAt + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out visit))
                    {
                        p.Visit = visit;
                    }
                    rest = rest.Substring(0, visitAt);
                }
                string[] xyz = rest.Split(',');
                if (xyz.Length != 3 ||
                    !int.TryParse(xyz[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out p.X) ||
                    !int.TryParse(xyz[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out p.Y) ||
                    !int.TryParse(xyz[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out p.Z))
                {
                    continue;
                }
                pins.Add(p);
            }
            return pins;
        }
    }
}
