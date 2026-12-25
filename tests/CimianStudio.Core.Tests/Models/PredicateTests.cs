using CimianStudio.Core.Models.Predicates;
using FluentAssertions;

namespace CimianStudio.Core.Tests.Models;

public class PredicateTests
{
    [Theory]
    [InlineData(PredicateValueType.String)]
    [InlineData(PredicateValueType.Integer)]
    [InlineData(PredicateValueType.Date)]
    [InlineData(PredicateValueType.Boolean)]
    [InlineData(PredicateValueType.StringList)]
    public void Builder_DoesNotOfferMatches(PredicateValueType type)
    {
        PredicateOperators.For(type).Select(o => o.Token).Should().NotContain("MATCHES");
        PredicateOperators.All.Select(o => o.Token).Should().NotContain("MATCHES");
    }

    [Theory]
    [InlineData("hostname MATCHES \"LAB.*\"")]
    [InlineData("hostname matches \"LAB.*\"")]
    [InlineData("ANY catalogs MATCHES \"Test.*\"")]
    public void Parser_LeavesMatchesConditionsToTheCustomTab(string condition)
    {
        PredicateParser.TryParse(condition, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("NOT CONTAINS")]
    [InlineData("!=")]
    public void Serializer_WritesAListExclusionAsNegatedMembership(string op)
    {
        var builder = new PredicateBuilder();
        builder.Rows.Add(new PredicateRow { Keypath = "catalogs", OperatorToken = op, Value = "Testing" });

        PredicateSerializer.ToPredicateString(builder).Should().Be("NOT (ANY catalogs == 'Testing')");
    }

    [Theory]
    [InlineData(CompoundType.All)]
    [InlineData(CompoundType.Any)]
    [InlineData(CompoundType.None)]
    public void Parser_ReadsBackListExclusionRows(CompoundType compound)
    {
        var builder = new PredicateBuilder { Compound = compound };
        builder.Rows.Add(new PredicateRow { Keypath = "catalogs", OperatorToken = "NOT CONTAINS", Value = "Testing" });
        builder.Rows.Add(new PredicateRow { Keypath = "gpu_names", OperatorToken = "NOT CONTAINS", Value = "RTX (A4000)" });
        var written = PredicateSerializer.ToPredicateString(builder);

        PredicateParser.TryParse(written, out var parsed).Should().BeTrue();

        parsed.Compound.Should().Be(compound);
        parsed.Rows.Should().BeEquivalentTo(builder.Rows);
        PredicateSerializer.ToPredicateString(parsed).Should().Be(written);
    }

    [Fact]
    public void Parser_ReadsASingleListExclusionAsOneRow()
    {
        PredicateParser.TryParse("NOT (ANY catalogs == 'Testing')", out var parsed).Should().BeTrue();

        parsed.Compound.Should().Be(CompoundType.All);
        parsed.Rows.Should().ContainSingle().Which.OperatorToken.Should().Be("NOT CONTAINS");
    }

    [Fact]
    public void Parser_LeavesAnyNotEqualToTheCustomTab()
    {
        // True when any other value is present, which no builder row means.
        PredicateParser.TryParse("ANY catalogs != 'Testing'", out _).Should().BeFalse();
    }
}
