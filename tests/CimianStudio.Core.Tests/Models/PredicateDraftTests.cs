namespace CimianStudio.Core.Tests.Models;

using CimianStudio.Core.Models.Predicates;
using FluentAssertions;

public class PredicateDraftTests
{
    [Fact]
    public void RowEdit_AfterTypedText_RefreshesTheText()
    {
        var draft = new PredicateDraft("hostname == 'A'");
        draft.ShowText();
        draft.TypeText("hostname == 'B'");
        draft.ShowRows();
        draft.Builder.Rows[0].Value = "C";
        draft.ShowText();

        draft.Text.Should().Be("hostname == 'C'");
        draft.Result().Should().Be("hostname == 'C'");
    }

    [Fact]
    public void TypedText_IsKeptWhenTheRowsAreNotChanged()
    {
        var draft = new PredicateDraft("hostname == 'A'");
        draft.ShowText();
        draft.TypeText("hostname=='B'");
        draft.ShowRows();
        draft.ShowText();

        draft.Text.Should().Be("hostname=='B'");
    }

    [Fact]
    public void ChoosingTheRowsAgain_KeepsRowEdits()
    {
        var draft = new PredicateDraft("hostname == 'A'");
        draft.Builder.Rows[0].Value = "C";
        draft.ShowRows();

        draft.Result().Should().Be("hostname == 'C'");
    }

    [Fact]
    public void UnreadableText_IsShownAndSavedAsItIs()
    {
        var draft = new PredicateDraft("hostname == 'A' AND (arch == 'x64' OR arch == 'arm64')");

        draft.EditingText.Should().BeTrue();
        draft.Result().Should().Be("hostname == 'A' AND (arch == 'x64' OR arch == 'arm64')");
    }

    [Fact]
    public void ValueWithBothQuotes_KeepsTheRowsAndSaysWhy()
    {
        var draft = new PredicateDraft("username == 'A'");
        draft.Builder.Rows[0].Value = "O'Brien \"Bo\"";

        draft.ShowText().Should().BeFalse();
        draft.EditingText.Should().BeFalse();
        draft.Problem.Should().Contain("both quote characters");
    }
}
