namespace CimianStudio.Core.Models.Predicates;

/// <summary>
/// String → <see cref="PredicateBuilder"/> parser. Reads conditions the way the Cimian
/// client's predicate engine does, and accepts only those the builder can write back
/// with the same meaning. For anything else <see cref="TryParse"/> returns false, so the
/// caller can drop the user into the Custom tab with the text untouched.
/// </summary>
public static class PredicateParser
{
    private enum Kind { Word, Quoted, Symbol, Open, Close }

    private readonly record struct Token(Kind Kind, string Text)
    {
        public bool Is(string keyword) =>
            Kind == Kind.Word && string.Equals(Text, keyword, StringComparison.OrdinalIgnoreCase);
    }

    // Every spelling the client reads, mapped to the one the builder writes. IN has no row form.
    private static readonly Dictionary<string, string> Operators = new(StringComparer.OrdinalIgnoreCase)
    {
        ["=="] = "==", ["="] = "==", ["EQUALS"] = "==",
        ["!="] = "!=", ["NOT_EQUALS"] = "!=",
        [">"] = ">", ["GREATER_THAN"] = ">",
        ["<"] = "<", ["LESS_THAN"] = "<",
        [">="] = ">=", ["GREATER_THAN_OR_EQUAL"] = ">=",
        ["<="] = "<=", ["LESS_THAN_OR_EQUAL"] = "<=",
        ["CONTAINS"] = "CONTAINS", ["DOES_NOT_CONTAIN"] = "NOT CONTAINS",
        ["BEGINSWITH"] = "BEGINSWITH", ["ENDSWITH"] = "ENDSWITH", ["LIKE"] = "LIKE",
    };

    public static bool TryParse(string predicate, out PredicateBuilder builder)
    {
        builder = new PredicateBuilder();
        if (string.IsNullOrWhiteSpace(predicate)) return true;

        var tokens = Tokenize(predicate);
        if (tokens is null) return false;

        // An outer NOT(...) is the "None" compound: none of the rows, so NOT (a OR b).
        // A lone negated membership test is a row of its own.
        var start = 0;
        var end = tokens.Count;
        var none = IsOuterNot(tokens) && !(TryReadRow(tokens, ref start, out var lone) && start == end && lone is not null);
        start = none ? 2 : 0;
        end = none ? tokens.Count - 1 : tokens.Count;

        var rows = new List<PredicateRow>();
        string? joiner = null;
        var position = start;
        while (true)
        {
            if (!TryReadRow(tokens, ref position, out var row) || position > end) return false;
            rows.Add(row!);
            if (position == end) break;

            var next = tokens[position++];
            var word = next.Is("AND") ? "AND" : next.Is("OR") ? "OR" : null;
            // Mixed AND/OR does not fit the flat model.
            if (word is null || (joiner is not null && joiner != word)) return false;
            joiner = word;
        }

        // NOT (a AND b) is "not all", which no compound means.
        if (none && joiner == "AND") return false;

        builder.Compound = none ? CompoundType.None
            : joiner == "OR" ? CompoundType.Any
            : CompoundType.All;
        builder.Rows = rows;
        return true;
    }

    private static bool IsOuterNot(List<Token> tokens)
    {
        if (tokens.Count < 3 || !tokens[0].Is("NOT") || tokens[1].Kind != Kind.Open) return false;

        var depth = 0;
        for (var i = 1; i < tokens.Count; i++)
        {
            if (tokens[i].Kind == Kind.Open) depth++;
            else if (tokens[i].Kind == Kind.Close && --depth == 0) return i == tokens.Count - 1;
        }
        return false;
    }

    private static bool TryReadRow(List<Token> tokens, ref int position, out PredicateRow? row)
    {
        row = null;

        // `NOT (ANY catalogs == 'X')`, the form written for "does not contain".
        if (position + 2 < tokens.Count && tokens[position].Is("NOT") &&
            tokens[position + 1].Kind == Kind.Open && tokens[position + 2].Is("ANY"))
        {
            position += 2;
            if (!TryReadRow(tokens, ref position, out var inner) || inner!.OperatorToken != "CONTAINS" ||
                position >= tokens.Count || tokens[position].Kind != Kind.Close)
            {
                return false;
            }
            position++;
            inner.OperatorToken = "NOT CONTAINS";
            row = inner;
            return true;
        }

        var isAny = position < tokens.Count && tokens[position].Is("ANY");
        if (isAny) position++;
        if (position + 3 > tokens.Count) return false;

        var key = tokens[position];
        var op = tokens[position + 1];
        var value = tokens[position + 2];
        position += 3;

        if (key.Kind != Kind.Word || PredicateKeypaths.Find(key.Text) is not { } keypath) return false;
        if (op.Kind is not (Kind.Word or Kind.Symbol) || !Operators.TryGetValue(op.Text, out var token)) return false;
        if (value.Kind is not (Kind.Word or Kind.Quoted)) return false;
        if (value.Kind == Kind.Word && IsReserved(value.Text)) return false;

        if (keypath.ValueType == PredicateValueType.StringList)
        {
            // The client matches part of an item for CONTAINS, a whole item for ==.
            // The builder only writes whole-item tests.
            if (isAny ? token != "==" : token is not ("==" or "!=")) return false;
            if (isAny) token = "CONTAINS";
        }
        else
        {
            // ANY over a single value is never true in the client. An operator the row
            // does not offer would be replaced by the dialog.
            if (isAny || !PredicateOperators.For(keypath.ValueType).Any(o => o.Token == token)) return false;
        }

        // Numbers and booleans are written trimmed, with 0 standing in for nothing.
        if (keypath.ValueType is PredicateValueType.Integer or PredicateValueType.Boolean &&
            (value.Text.Length == 0 || value.Text != value.Text.Trim()))
        {
            return false;
        }

        row = new PredicateRow { Keypath = key.Text, OperatorToken = token, Value = value.Text };
        return true;
    }

    /// <summary>Whether the client reads this bare word as something other than a value.</summary>
    private static bool IsReserved(string word) =>
        word.ToUpperInvariant() is "AND" or "OR" or "NOT" or "ANY" or "IN" || Operators.ContainsKey(word);

    /// <summary>Whether the text can stand as a value without quotes.</summary>
    internal static bool IsBareValue(string text) =>
        text.Length > 0 && IsWordStart(text[0]) && text.All(IsWordPart) && !IsReserved(text);

    private static bool IsWordStart(char c) => char.IsLetterOrDigit(c) || c == '_';

    private static bool IsWordPart(char c) => IsWordStart(c) || c is '-' or '.';

    /// <summary>The client's tokens, or null for text the builder cannot hold.</summary>
    private static List<Token>? Tokenize(string text)
    {
        var tokens = new List<Token>();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
            }
            else if (c is '(' or ')')
            {
                tokens.Add(new Token(c == '(' ? Kind.Open : Kind.Close, c.ToString()));
                i++;
            }
            else if (c is '\'' or '"')
            {
                // The client has no escapes: the next matching quote ends the value.
                var close = text.IndexOf(c, i + 1);
                if (close < 0) return null;
                var value = text[(i + 1)..close];
                // The row's value box is a single line.
                if (value.AsSpan().IndexOfAny('\r', '\n') >= 0) return null;
                tokens.Add(new Token(Kind.Quoted, value));
                i = close + 1;
            }
            else if (IsWordStart(c))
            {
                var start = i;
                while (i < text.Length && IsWordPart(text[i])) i++;
                tokens.Add(new Token(Kind.Word, text[start..i]));
            }
            else if (i + 1 < text.Length && text.Substring(i, 2) is "==" or "!=" or ">=" or "<=")
            {
                tokens.Add(new Token(Kind.Symbol, text.Substring(i, 2)));
                i += 2;
            }
            else if (c is '>' or '<' or '=')
            {
                tokens.Add(new Token(Kind.Symbol, c.ToString()));
                i++;
            }
            else
            {
                return null;
            }
        }
        return tokens;
    }
}
