namespace CimianStudio.Core.Models.Predicates;

using System.Globalization;
using System.Text;

/// <summary>
/// Renders a <see cref="PredicateBuilder"/> back to an NSPredicate-flavoured string,
/// matching the syntax Cimian's <c>pkg/predicates</c> evaluator accepts.
/// </summary>
public static class PredicateSerializer
{
    public static string ToPredicateString(PredicateBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (FindProblem(builder) is { } problem) throw new InvalidOperationException(problem);
        if (builder.Rows.Count == 0) return string.Empty;

        var parts = new List<string>();
        foreach (var row in builder.Rows)
        {
            var rendered = RenderRow(row);
            if (!string.IsNullOrEmpty(rendered)) parts.Add(rendered);
        }
        if (parts.Count == 0) return string.Empty;

        return builder.Compound switch
        {
            CompoundType.Any => string.Join(" OR ", parts),
            CompoundType.None => "NOT (" + string.Join(" OR ", parts) + ")",
            _ => string.Join(" AND ", parts),
        };
    }

    /// <summary>Why the client could not read what these rows say, or null when it can.</summary>
    public static string? FindProblem(PredicateBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        foreach (var row in builder.Rows)
        {
            if (row.Value is { } value && value.Contains('\'', StringComparison.Ordinal) && value.Contains('"', StringComparison.Ordinal))
            {
                return $"The value {value} contains both quote characters (' and \"). The Cimian client cannot read such a value; remove one kind of quote.";
            }
        }
        return null;
    }

    private static string RenderRow(PredicateRow row)
    {
        if (string.IsNullOrWhiteSpace(row.Keypath)) return string.Empty;

        var keypath = PredicateKeypaths.Find(row.Keypath);
        var value = RenderValue(row.Value, keypath?.ValueType ?? PredicateValueType.String);

        // Collection facts compare against a single membership value via ANY. Excluding a
        // value negates the whole membership test: ANY ... != is true whenever any other
        // value is present.
        if (keypath?.ValueType == PredicateValueType.StringList)
        {
            var negated = row.OperatorToken is "NOT CONTAINS" or "!=";
            var op = negated || row.OperatorToken == "CONTAINS" ? "==" : row.OperatorToken;
            var any = new StringBuilder()
                .Append("ANY ").Append(row.Keypath).Append(' ').Append(op).Append(' ').Append(value)
                .ToString();
            return negated ? $"NOT ({any})" : any;
        }

        return new StringBuilder()
            .Append(row.Keypath).Append(' ').Append(row.OperatorToken).Append(' ').Append(value)
            .ToString();
    }

    private static string RenderValue(string raw, PredicateValueType type)
    {
        raw ??= string.Empty;
        return type switch
        {
            PredicateValueType.Integer or PredicateValueType.Boolean =>
                raw.Length == 0 ? "0"
                : PredicateParser.IsBareValue(raw.Trim()) ? raw.Trim()
                : Quote(raw),
            _ => Quote(raw),
        };
    }

    // The client has no escape inside a quoted value, so pick the quote the value lacks.
    private static string Quote(string s) => s.Contains('\'', StringComparison.Ordinal) ? $"\"{s}\"" : $"'{s}'";

    public static string ToFriendlyString(PredicateBuilder builder)
    {
        // Used as the display label for the conditional summary. Same shape as the
        // canonical form for now — keeping a separate seam in case we want a more
        // human description later.
        return ToPredicateString(builder);
    }

    public static string FormatNumber(double n) =>
        n.ToString(CultureInfo.InvariantCulture);
}
