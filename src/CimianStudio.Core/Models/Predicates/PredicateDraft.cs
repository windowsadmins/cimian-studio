namespace CimianStudio.Core.Models.Predicates;

/// <summary>
/// The state behind the predicate editor: the rows, the Custom text and which of the two
/// is being edited. Lives here, apart from the dialog, so it can be tested.
/// </summary>
public sealed class PredicateDraft
{
    // What the rows last wrote when they and the text agreed; null until they have.
    private string? _syncedRows;

    public PredicateDraft(string? initial)
    {
        if (!string.IsNullOrWhiteSpace(initial) && PredicateParser.TryParse(initial, out var parsed))
        {
            Builder = parsed;
        }
        else
        {
            Text = initial ?? string.Empty;
            EditingText = !string.IsNullOrWhiteSpace(initial);
        }
        EnsureRow();
    }

    public PredicateBuilder Builder { get; private set; } = new();

    /// <summary>The content of the Custom tab.</summary>
    public string Text { get; private set; } = string.Empty;

    public bool EditingText { get; private set; }

    /// <summary>Why the rows cannot be written for the client, or null when they can.</summary>
    public string? Problem => EditingText ? null : PredicateSerializer.FindProblem(Builder);

    public void TypeText(string text) => Text = text;

    public void ShowRows()
    {
        // Already there: reading the text again would drop the row edits.
        if (!EditingText) return;
        EditingText = false;
        if (PredicateParser.TryParse(Text, out var parsed))
        {
            Builder = parsed;
            EnsureRow();
            _syncedRows = PredicateSerializer.ToPredicateString(Builder);
        }
    }

    /// <summary>Moves to the text. False, staying on the rows, when they cannot be written.</summary>
    public bool ShowText()
    {
        if (EditingText) return true;
        if (Problem is not null) return false;

        // Changed rows replace the text; unchanged ones leave it as it was typed.
        var rows = PredicateSerializer.ToPredicateString(Builder);
        if (rows != _syncedRows) Text = _syncedRows = rows;
        EditingText = true;
        return true;
    }

    /// <summary>The predicate to save. Throws when <see cref="Problem"/> is set.</summary>
    public string Result() =>
        EditingText ? Text.Trim() : PredicateSerializer.ToPredicateString(Builder);

    private void EnsureRow()
    {
        if (Builder.Rows.Count > 0) return;
        Builder.Rows.Add(new PredicateRow
        {
            Keypath = PredicateKeypaths.All[0].Key,
            OperatorToken = "==",
            Value = string.Empty,
        });
    }
}
