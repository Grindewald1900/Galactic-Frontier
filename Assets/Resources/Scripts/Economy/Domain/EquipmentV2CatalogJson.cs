using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Loads EquipmentV2Catalog.json (Resources/Data/Equipment) without engine references.
    /// Runtime callers pass TextAsset.text; tests read the file directly.
    /// </summary>
    public static class EquipmentV2CatalogJson
    {
        public const string ResourcePath = "Data/Equipment/EquipmentV2Catalog";
        public const string ProjectRelativePath = "Assets/Resources/Data/Equipment/EquipmentV2Catalog.json";

        public sealed class Result
        {
            public readonly List<EquipDefV2> items = new List<EquipDefV2>();
            public readonly List<AscensionTable> tables = new List<AscensionTable>();
        }

        public static Result Parse(string text)
        {
            var root = MiniJson.Parse(text) as Dictionary<string, object>;
            var r = new Result();
            if (root == null) return r;
            foreach (var o in Arr(root, "items"))
            {
                var d = (Dictionary<string, object>)o;
                var def = new EquipDefV2
                {
                    itemDefId = Str(d, "itemDefId"),
                    equipSlot = Enum.TryParse(Str(d, "equipSlot"), out EquipSlot s) ? s : EquipSlot.None,
                    weaponClass = Str(d, "weaponClass"),
                    blueprintId = Str(d, "blueprintId"),
                    ascensionTableId = Str(d, "ascensionTableId"),
                    baseMaxDurability = (int)Num(d, "baseMaxDurability", 100),
                     icon = Str(d, "icon"),
                };
                var aff = new List<string>();
                foreach (var a in Arr(d, "archetypeAffinity")) aff.Add(a as string);
                def.archetypeAffinity = aff.ToArray();
                var range = Arr(d, "rarityRange");
                if (range.Count == 2)
                {
                    Enum.TryParse(range[0] as string, out def.rarityMin);
                    Enum.TryParse(range[1] as string, out def.rarityMax);
                }
                if (d.TryGetValue("baseStats", out var bs) && bs is Dictionary<string, object> st)
                {
                    var b = def.baseStats;
                    b.attack = (float)Num(st, "attack"); b.defense = (float)Num(st, "defense"); b.hp = (float)Num(st, "hp");
                    b.accuracy = (float)Num(st, "accuracy"); b.dodge = (float)Num(st, "dodge"); b.critical = (float)Num(st, "critical");
                    b.criticalDamage = (float)Num(st, "criticalDamage"); b.speed = (float)Num(st, "speed");
                    b.energyRate = (float)Num(st, "energyRate"); b.damageReduction = (float)Num(st, "damageReduction");
                    b.gatherCycleCut = (float)Num(st, "gatherCycleCut");
                }
                r.items.Add(def);
            }
            foreach (var o in Arr(root, "ascensionTables"))
            {
                var t = (Dictionary<string, object>)o;
                var table = new AscensionTable { ascensionTableId = Str(t, "ascensionTableId") };
                foreach (var so in Arr(t, "steps"))
                {
                    var sd = (Dictionary<string, object>)so;
                    var step = new AscensionStep
                    {
                        to = (int)Num(sd, "to"), levelCap = (int)Num(sd, "levelCap"),
                        credits = (long)Num(sd, "credits"), unlockNpcId = Str(sd, "unlockNpcId")
                    };
                    foreach (var io in Arr(sd, "items"))
                        if (io is List<object> pair && pair.Count == 2)
                            step.items.Add(new ItemCost(pair[0] as string, Convert.ToInt32(pair[1], CultureInfo.InvariantCulture)));
                    table.steps.Add(step);
                }
                r.tables.Add(table);
            }
            return r;
        }

        private static List<object> Arr(Dictionary<string, object> d, string k) =>
            d.TryGetValue(k, out var v) && v is List<object> l ? l : new List<object>();
        private static string Str(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var v) && v is string s ? s : "";
        private static double Num(Dictionary<string, object> d, string k, double def = 0) =>
            d.TryGetValue(k, out var v) && v is double x ? x : def;
    }

    /// <summary>Tiny JSON reader: objects → Dictionary, arrays → List, numbers → double.</summary>
    public static class MiniJson
    {
        public static object Parse(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            int i = 0;
            var v = Value(s, ref i);
            return v;
        }

        private static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        private static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) throw new FormatException("unexpected end");
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); var k = Str(s, ref i); Ws(s, ref i);
                    if (s[i] != ':') throw new FormatException("expected : at " + i); i++;
                    d[k] = Value(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new FormatException("expected , or } at " + i);
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new FormatException("expected , or ] at " + i);
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (st == i) throw new FormatException("bad token at " + i);
            return double.Parse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private static string Str(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("expected string at " + i);
            i++; var sb = new StringBuilder();
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++;
                    switch (s[i])
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; break;
                        default: sb.Append(s[i]); break;
                    }
                    i++;
                }
                else sb.Append(s[i++]);
            }
            i++;
            return sb.ToString();
        }
    }
}
