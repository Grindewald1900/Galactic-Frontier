using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain.Cond
{
    public enum CondType
    {
        Bool,
        Number,
        String,
        Unknown
    }

    public enum CondKind
    {
        Literal,
        Identifier,
        Call,
        Unary,
        Binary
    }

    public enum CondTokenKind
    {
        End,
        Ident,
        Number,
        String,
        Op,
        LParen,
        RParen,
        Comma
    }

    public struct CondToken
    {
        public CondTokenKind Kind;
        public string Text;
        public int Position;

        public CondToken(CondTokenKind kind, string text, int position)
        {
            Kind = kind;
            Text = text ?? "";
            Position = position;
        }
    }

    public sealed class CondNode
    {
        public CondKind Kind;
        public CondType Type;
        public string Text;
        public double Number;
        public bool Bool;
        public List<CondNode> Args = new List<CondNode>();
        public CondNode Left;
        public CondNode Right;

        public CondNode(CondKind kind, string text = "")
        {
            Kind = kind;
            Text = text ?? "";
        }

        public override string ToString() => Text ?? "";
    }
}
