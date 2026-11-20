using System;
using System.Collections.Generic;
using System.Globalization;

namespace Assets.Resources.Scripts.Quest.Domain.Cond
{
    public static class CondParser
    {
        public static CondNode Parse(string source)
        {
            var parser = new Parser(CondLexer.Lex(source ?? ""));
            var node = parser.Expr();
            parser.Expect(CondTokenKind.End);
            return node;
        }

        private sealed class Parser
        {
            private readonly List<CondToken> _tokens;
            private int _index;

            public Parser(List<CondToken> tokens) { _tokens = tokens; }

            private CondToken Cur => _tokens[_index];

            public CondToken Expect(CondTokenKind kind)
            {
                if (Cur.Kind != kind)
                    throw new FormatException("Expected " + kind + " at " + Cur.Position + ", got " + Cur.Kind + " '" + Cur.Text + "'");
                return _tokens[_index++];
            }

            private bool TryOp(string op)
            {
                if (Cur.Kind == CondTokenKind.Op && Cur.Text == op)
                {
                    _index++;
                    return true;
                }
                return false;
            }

            public CondNode Expr() => Or();

            private CondNode Or()
            {
                var node = And();
                while (TryOp("||")) node = Binary("||", node, And());
                return node;
            }

            private CondNode And()
            {
                var node = Not();
                while (TryOp("&&")) node = Binary("&&", node, Not());
                return node;
            }

            private CondNode Not()
            {
                if (TryOp("!"))
                {
                    var node = new CondNode(CondKind.Unary, "!");
                    node.Left = Not();
                    return node;
                }
                return Cmp();
            }

            private CondNode Cmp()
            {
                var node = Sum();
                foreach (var op in new[] { ">=", "<=", ">", "<", "==", "!=" })
                {
                    if (TryOp(op)) return Binary(op, node, Sum());
                }
                return node;
            }

            private CondNode Sum()
            {
                var node = Term();
                while (Cur.Kind == CondTokenKind.Op && (Cur.Text == "+" || Cur.Text == "-"))
                {
                    string op = Cur.Text;
                    _index++;
                    node = Binary(op, node, Term());
                }
                return node;
            }

            private CondNode Term()
            {
                var node = Atom();
                while (Cur.Kind == CondTokenKind.Op && (Cur.Text == "*" || Cur.Text == "/"))
                {
                    string op = Cur.Text;
                    _index++;
                    node = Binary(op, node, Atom());
                }
                return node;
            }

            private CondNode Atom()
            {
                if (TryOp("-"))
                {
                    if (Cur.Kind == CondTokenKind.Number)
                    {
                        var tok = Expect(CondTokenKind.Number);
                        double value = -double.Parse(tok.Text, CultureInfo.InvariantCulture);
                        return new CondNode(CondKind.Literal, "-" + tok.Text) { Type = CondType.Number, Number = value };
                    }
                    var unary = new CondNode(CondKind.Unary, "-");
                    unary.Left = Atom();
                    return unary;
                }
                if (Cur.Kind == CondTokenKind.Number)
                {
                    var tok = Expect(CondTokenKind.Number);
                    return new CondNode(CondKind.Literal, tok.Text)
                    {
                        Type = CondType.Number,
                        Number = double.Parse(tok.Text, CultureInfo.InvariantCulture)
                    };
                }
                if (Cur.Kind == CondTokenKind.LParen)
                {
                    _index++;
                    var inner = Expr();
                    Expect(CondTokenKind.RParen);
                    return inner;
                }
                if (Cur.Kind == CondTokenKind.Ident)
                {
                    string first = Expect(CondTokenKind.Ident).Text;
                    var parts = new List<string> { first };
                    while (Cur.Kind == CondTokenKind.Op && Cur.Text == ".")
                    {
                        _index++;
                        parts.Add(Expect(CondTokenKind.Ident).Text);
                    }
                    string path = string.Join(".", parts);
                    if (Cur.Kind == CondTokenKind.LParen)
                    {
                        _index++;
                        var call = new CondNode(CondKind.Call, path);
                        if (Cur.Kind != CondTokenKind.RParen)
                        {
                            while (true)
                            {
                                if (Cur.Kind == CondTokenKind.String)
                                {
                                    var s = Expect(CondTokenKind.String);
                                    call.Args.Add(new CondNode(CondKind.Literal, s.Text) { Type = CondType.String });
                                }
                                else
                                {
                                    call.Args.Add(Expr());
                                }
                                if (Cur.Kind != CondTokenKind.Comma) break;
                                _index++;
                            }
                        }
                        Expect(CondTokenKind.RParen);
                        return call;
                    }
                    if (path == "true" || path == "false")
                        return new CondNode(CondKind.Literal, path) { Type = CondType.Bool, Bool = path == "true" };
                    if (CondDict.TryGetConst(path, out double constValue))
                        return new CondNode(CondKind.Literal, path) { Type = CondType.Number, Number = constValue };
                    return new CondNode(CondKind.Identifier, path);
                }
                throw new FormatException("Expected atom at " + Cur.Position);
            }

            private static CondNode Binary(string op, CondNode left, CondNode right)
            {
                var node = new CondNode(CondKind.Binary, op);
                node.Left = left;
                node.Right = right;
                return node;
            }
        }
    }
}
