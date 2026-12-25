namespace CimianStudio.Core.Models.Predicates;

using System.Text.RegularExpressions;

/// <summary>
/// Best-effort string → <see cref="PredicateBuilder"/> parser. Handles the subset of
/// NSPredicate syntax that the UI emits (and common hand-written variants); anything
/// fancier (parentheses, mixed AND/OR, nested NOTs) falls back to <see cref="TryParse"/>
/// returning false so the caller can drop the user into the Custom tab.
/// </summary>
public static class PredicateParser
{
    private static readonly Regex AnyRow = new(
        @"^\s*ANY\s+(?<key>\w+)\s+(?<op>==|!=|<=|>=|<|>|CONTAINS|BEGINSWITH|ENDSWITH|LIKE)\s+(?<val>.+?)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // `NOT (ANY catalogs == 'X')`, the form written for "does not contain". The value is
    // matched strictly so the pattern never runs on into a following row.
    private static readonly Regex NotAnyRow = new(
        @"^\s*NOT\s*\(\s*ANY\s+(?<key>\w+)\s*==\s*(?<val>'(?:\\'|[^'])*'|""[^""]*""|[^\s()'""]+)\s*\)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex SimpleRow = new(
        @"^\s*(?<key>\w+)\s+(?<op>==|!=|<=|>=|<|>|CONTAINS|BEGINSWITH|ENDSWITH|LIKE)\s+(?<val>.+?)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool TryParse(string predicate, out PredicateBuilder builder)
    {
        builder = new PredicateBuilder();
        if (string.IsNullOrWhiteSpace(predicate)) return true;

        var text = predicate.Trim();
        var compound = CompoundType.All;
        var separator = " AND ";

        // Detect outer NOT(...) wrapper for the "None" compound. A lone negated membership
        // test is a row of its own, and `NOT (a) AND NOT (b)` has no outer wrapper.
        if (text.StartsWith("NOT", StringComparison.OrdinalIgnoreCase) && !NotAnyRow.IsMatch(text))
        {
            var inner = text[3..].TrimStart();
            if (IsSingleGroup(inner))
            {
                compound = CompoundType.None;
                text = inner[1..^1].Trim();
            }
        }

        // Detect compound joiner. If both AND and OR appear, we can't represent that
        // in the simple flat model — bail to Custom.
        var hasAnd = ContainsKeyword(text, "AND");
        var hasOr = ContainsKeyword(text, "OR");
        if (hasAnd && hasOr) return false;
        if (hasOr)
        {
            compound = CompoundType.Any;
            separator = " OR ";
        }
        else if (hasAnd)
        {
            separator = " AND ";
        }

        builder.Compound = compound;
        var rawRows = SplitByKeyword(text, separator.Trim());

        foreach (var raw in rawRows)
        {
            var row = ParseRow(raw);
            if (row is null) return false;
            builder.Rows.Add(row);
        }

        return true;
    }

    private static PredicateRow? ParseRow(string raw)
    {
        var negated = NotAnyRow.Match(raw);
        if (negated.Success)
        {
            return new PredicateRow
            {
                Keypath = negated.Groups["key"].Value,
                OperatorToken = "NOT CONTAINS",
                Value = UnquoteValue(negated.Groups["val"].Value),
            };
        }

        var match = AnyRow.Match(raw);
        var isAny = match.Success;
        if (!isAny) match = SimpleRow.Match(raw);
        if (!match.Success) return null;

        var key = match.Groups["key"].Value;
        var op = match.Groups["op"].Value.ToUpperInvariant();
        var val = UnquoteValue(match.Groups["val"].Value);

        // Translate `ANY catalogs == 'X'` back into the friendly Contains for the UI.
        // `ANY ... !=` has no row form and stays as typed.
        if (isAny)
        {
            if (op == "!=") return null;
            if (op == "==") op = "CONTAINS";
        }

        return new PredicateRow
        {
            Keypath = key,
            OperatorToken = op,
            Value = val,
        };
    }

    /// <summary>Whether the text's first parenthesis closes at its last character.</summary>
    private static bool IsSingleGroup(string text)
    {
        if (text.Length < 2 || text[0] != '(' || text[^1] != ')') return false;

        var depth = 0;
        var quote = '\0';
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quote != '\0')
            {
                if (c == quote && text[i - 1] != '\\') quote = '\0';
            }
            else if (c is '\'' or '"')
            {
                quote = c;
            }
            else if (c == '(')
            {
                depth++;
            }
            else if (c == ')' && --depth == 0)
            {
                return i == text.Length - 1;
            }
        }
        return false;
    }

    private static string UnquoteValue(string raw)
    {
        var v = raw.Trim();
        if (v.Length >= 2 && (v[0] == '\'' || v[0] == '"') && v[^1] == v[0])
        {
            v = v[1..^1].Replace("\\'", "'", StringComparison.Ordinal);
        }
        return v;
    }

    private static bool ContainsKeyword(string text, string keyword)
    {
        return Regex.IsMatch(text, $@"\b{keyword}\b", RegexOptions.IgnoreCase);
    }

    private static List<string> SplitByKeyword(string text, string keyword)
    {
        var parts = Regex.Split(text, $@"\s+{keyword}\s+", RegexOptions.IgnoreCase);
        var trimmed = new List<string>(parts.Length);
        foreach (var p in parts)
        {
            var t = p.Trim();
            if (t.Length > 0) trimmed.Add(t);
        }
        return trimmed;
    }
}
