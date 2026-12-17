using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace BorrowedLight.Logic
{
    /// <summary>
    /// A parsed Randomizer logic expression: terms joined by '+' (and) and '|' (or),
    /// with parentheses. '+' binds tighter than '|'.
    /// Mirrors parse() and ev() in tools/chainfind.py.
    /// </summary>
    public abstract class LogicExpr
    {
        public abstract bool Eval(EvalContext ctx, int depth);

        /// <summary>Every term name in the expression, for finding which waypoints a room depends on.</summary>
        public abstract void CollectTerms(ICollection<string> into);

        private static readonly Regex Token = new Regex(@"\s*([|+()]|[^\s|+()]+)", RegexOptions.Compiled);

        public static LogicExpr Parse(string logic)
        {
            var tokens = new List<string>();
            foreach (Match m in Token.Matches(logic))
            {
                string t = m.Groups[1].Value.Trim();
                if (t.Length > 0) tokens.Add(t);
            }
            int pos = 0;
            LogicExpr result = ParseOr(tokens, ref pos);
            return result;
        }

        private static LogicExpr ParseOr(List<string> tokens, ref int pos)
        {
            var parts = new List<LogicExpr> { ParseAnd(tokens, ref pos) };
            while (pos < tokens.Count && tokens[pos] == "|")
            {
                pos++;
                parts.Add(ParseAnd(tokens, ref pos));
            }
            return parts.Count == 1 ? parts[0] : new OrExpr(parts);
        }

        private static LogicExpr ParseAnd(List<string> tokens, ref int pos)
        {
            var parts = new List<LogicExpr> { ParseAtom(tokens, ref pos) };
            while (pos < tokens.Count && tokens[pos] == "+")
            {
                pos++;
                parts.Add(ParseAtom(tokens, ref pos));
            }
            return parts.Count == 1 ? parts[0] : new AndExpr(parts);
        }

        private static LogicExpr ParseAtom(List<string> tokens, ref int pos)
        {
            if (pos >= tokens.Count) return new TermExpr("FALSE");
            string tok = tokens[pos++];
            if (tok == "(")
            {
                LogicExpr inner = ParseOr(tokens, ref pos);
                if (pos < tokens.Count && tokens[pos] == ")") pos++;
                return inner;
            }
            return new TermExpr(tok);
        }
    }

    internal sealed class OrExpr : LogicExpr
    {
        private readonly List<LogicExpr> parts;
        public OrExpr(List<LogicExpr> parts) { this.parts = parts; }

        public override bool Eval(EvalContext ctx, int depth)
        {
            foreach (LogicExpr p in parts) if (p.Eval(ctx, depth)) return true;
            return false;
        }

        public override void CollectTerms(ICollection<string> into)
        {
            foreach (LogicExpr p in parts) p.CollectTerms(into);
        }
    }

    internal sealed class AndExpr : LogicExpr
    {
        private readonly List<LogicExpr> parts;
        public AndExpr(List<LogicExpr> parts) { this.parts = parts; }

        public override bool Eval(EvalContext ctx, int depth)
        {
            foreach (LogicExpr p in parts) if (!p.Eval(ctx, depth)) return false;
            return true;
        }

        public override void CollectTerms(ICollection<string> into)
        {
            foreach (LogicExpr p in parts) p.CollectTerms(into);
        }
    }

    internal sealed class TermExpr : LogicExpr
    {
        private readonly string name;
        public TermExpr(string name) { this.name = name; }

        public override void CollectTerms(ICollection<string> into) => into.Add(name);

        public override bool Eval(EvalContext ctx, int depth)
        {
            if (ctx.True.Contains(name)) return true;

            switch (name)
            {
                case "ANY":
                case "TRUE":
                    return true;
                case "FALSE":
                case "NONE":
                    return false;
            }

            // Casting a spell: the logic's soul bookkeeping asks whether there's soul for it, and the
            // Knight can always fill up on nearby enemies first (0.9.16). Without this, every quake
            // floor needed something the mod never granted, and Desolate Dive opened nothing.
            if (name.StartsWith("$CASTSPELL")) return ctx.Count("SPELLS") > 0;

            // Other state checks ($...), location references (*...) and bench-warp terms (.../):
            // be conservative and treat them as unavailable.
            if (name[0] == '$' || name[0] == '*' || name[name.Length - 1] == '/') return false;

            // The player fights; how hard a fight is is the mod's call, not the logic's.
            if (name.StartsWith("COMBAT[")) return true;

            // Comparisons on ability counts, e.g. LEFTDASH>1 (shade cloak), SPELLS>1.
            int op = name.IndexOfAny(new[] { '>', '<', '=' });
            if (op > 0)
            {
                string term = name.Substring(0, op);
                if (!int.TryParse(name.Substring(op + 1), out int n)) return false;
                int have = ctx.Count(term);
                switch (name[op])
                {
                    case '>': return have > n;
                    case '<': return have < n;
                    default: return have == n;
                }
            }

            if (ctx.Count(name) > 0) return true;

            if (depth < 30 && ctx.Data.TryGetMacro(name, out LogicExpr macro))
                return macro.Eval(ctx, depth + 1);

            return false;
        }
    }

    /// <summary>What's true while evaluating one room: gates and waypoints reached, and abilities owned.</summary>
    public sealed class EvalContext
    {
        public readonly LogicData Data;
        public readonly HashSet<string> True = new HashSet<string>();
        private readonly IReadOnlyDictionary<string, int> items;

        public EvalContext(LogicData data, IReadOnlyDictionary<string, int> items)
        {
            Data = data;
            this.items = items;
        }

        public int Count(string term) => items.TryGetValue(term, out int v) ? v : 0;
    }
}
