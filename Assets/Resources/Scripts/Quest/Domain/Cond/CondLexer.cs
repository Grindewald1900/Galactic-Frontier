using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain.Cond
{
    public static class CondLexer
    {
        public static List<CondToken> Lex(string source)
        {
            if (source == null) source = "";
            var tokens = new List<CondToken>();
            for (int i = 0; i < source.Length;)
            {
                char c = source[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                int start = i;
                if (char.IsLetter(c) || c == '_')
                {
                    i++;
                    while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_')) i++;
                    tokens.Add(new CondToken(CondTokenKind.Ident, source.Substring(start, i - start), start));
                    continue;
                }
                if (char.IsDigit(c) || (c == '.' && i + 1 < source.Length && char.IsDigit(source[i + 1])))
                {
                    i++;
                    while (i < source.Length && (char.IsDigit(source[i]) || source[i] == '.')) i++;
                    tokens.Add(new CondToken(CondTokenKind.Number, source.Substring(start, i - start), start));
                    continue;
                }
                if (c == '\'')
                {
                    i++;
                    while (i < source.Length && source[i] != '\'') i++;
                    if (i >= source.Length)
                        throw new FormatException("Unterminated string at " + start);
                    tokens.Add(new CondToken(CondTokenKind.String, source.Substring(start + 1, i - start - 1), start));
                    i++;
                    continue;
                }
                if (c == '(') { tokens.Add(new CondToken(CondTokenKind.LParen, "(", start)); i++; continue; }
                if (c == ')') { tokens.Add(new CondToken(CondTokenKind.RParen, ")", start)); i++; continue; }
                if (c == ',') { tokens.Add(new CondToken(CondTokenKind.Comma, ",", start)); i++; continue; }
                string two = i + 1 < source.Length ? source.Substring(i, 2) : "";
                if (two == "&&" || two == "||" || two == ">=" || two == "<=" || two == "==" || two == "!=")
                {
                    tokens.Add(new CondToken(CondTokenKind.Op, two, start));
                    i += 2;
                    continue;
                }
                if (".!+-*/><".IndexOf(c) >= 0)
                {
                    tokens.Add(new CondToken(CondTokenKind.Op, c.ToString(), start));
                    i++;
                    continue;
                }
                throw new FormatException("Unexpected character '" + c + "' at " + start);
            }
            tokens.Add(new CondToken(CondTokenKind.End, "", source.Length));
            return tokens;
        }
    }
}
