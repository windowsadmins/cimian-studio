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
}
