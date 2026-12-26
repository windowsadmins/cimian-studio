using CimianStudio.Core.Models.Predicates;
using FluentAssertions;

namespace CimianStudio.Core.Tests.Models;

/// <summary>
/// Conditions the Cimian client accepts, each with what the builder writes back for it.
/// A null means the builder cannot hold it and it must stay in the Custom tab. Every
/// written form means to the client what the original did.
/// </summary>
public class PredicateRoundTripTests
{
    [Theory]
    // Comparison operators, symbol and word spellings
    [InlineData("hostname == 'LAB-01'", "hostname == 'LAB-01'")]
    [InlineData("hostname = 'LAB-01'", "hostname == 'LAB-01'")]
    [InlineData("hostname EQUALS 'LAB-01'", "hostname == 'LAB-01'")]
    [InlineData("hostname != 'LAB-01'", "hostname != 'LAB-01'")]
    [InlineData("hostname NOT_EQUALS 'LAB-01'", "hostname != 'LAB-01'")]
    [InlineData("hostname CONTAINS 'LAB'", "hostname CONTAINS 'LAB'")]
    [InlineData("hostname contains LAB-01", "hostname CONTAINS 'LAB-01'")]
    [InlineData("hostname DOES_NOT_CONTAIN 'LAB'", null)]
    [InlineData("hostname BEGINSWITH 'LAB'", "hostname BEGINSWITH 'LAB'")]
    [InlineData("hostname ENDSWITH '01'", "hostname ENDSWITH '01'")]
    [InlineData("hostname LIKE 'LAB*'", "hostname LIKE 'LAB*'")]
    [InlineData("hostname IN ['A', 'B']", null)]
    [InlineData("hostname IN {'A', 'B'}", null)]
    [InlineData("hostname IN 'A,B'", null)]
    [InlineData("os_build_number > 22000", "os_build_number > 22000")]
    [InlineData("os_build_number < 22000", "os_build_number < 22000")]
    [InlineData("os_build_number >= 22000", "os_build_number >= 22000")]
    [InlineData("os_build_number <= '22000'", "os_build_number <= 22000")]
    [InlineData("os_build_number GREATER_THAN 22000", "os_build_number > 22000")]
    [InlineData("os_build_number LESS_THAN 22000", "os_build_number < 22000")]
    [InlineData("os_build_number GREATER_THAN_OR_EQUAL 22000", "os_build_number >= 22000")]
    [InlineData("os_build_number LESS_THAN_OR_EQUAL 22000", "os_build_number <= 22000")]
    [InlineData("os_build_number CONTAINS '22'", null)]
    [InlineData("os_build_number == ''", null)]
    [InlineData("os_build_number == 'twenty two'", "os_build_number == 'twenty two'")]
    [InlineData("os_version > '10.0'", null)]
    [InlineData("os_version == 10.0.19041", "os_version == '10.0.19041'")]
    [InlineData("date > '2026-01-01'", "date > '2026-01-01'")]
    [InlineData("date >= '2026-01-01'", null)]
    [InlineData("npu_available == TRUE", "npu_available == TRUE")]
    // Values
    [InlineData("username == \"O'Brien\"", "username == \"O'Brien\"")]
    [InlineData("username == 'say \"hi\"'", "username == 'say \"hi\"'")]
    [InlineData("username == 'CORP\\'", "username == 'CORP\\'")]
    [InlineData("machine_model == 'Pro AND Max'", "machine_model == 'Pro AND Max'")]
    [InlineData("machine_model == 'A OR B' AND arch == 'x64'", "machine_model == 'A OR B' AND arch == 'x64'")]
    // Facts the builder does not list
    [InlineData("gpu_vendors CONTAINS 'NVIDIA'", null)]
    [InlineData("enrolled_usage == 'Shared'", null)]
    // List facts
    [InlineData("ANY catalogs == 'Testing'", "ANY catalogs == 'Testing'")]
    [InlineData("ANY catalogs != 'Testing'", null)]
    [InlineData("ANY catalogs CONTAINS 'Test'", null)]
    [InlineData("ANY catalogs BEGINSWITH 'Test'", null)]
    [InlineData("ANY gpu_names CONTAINS 'RTX'", null)]
    [InlineData("catalogs == 'Testing'", "ANY catalogs == 'Testing'")]
    [InlineData("catalogs != 'Testing'", "NOT (ANY catalogs == 'Testing')")]
    [InlineData("catalogs CONTAINS 'Test'", null)]
    [InlineData("catalogs DOES_NOT_CONTAIN 'Test'", null)]
    [InlineData("catalogs LIKE 'Test*'", null)]
    [InlineData("ANY hostname == 'LAB'", null)]
    [InlineData("NOT (ANY catalogs == 'Testing')", "NOT (ANY catalogs == 'Testing')")]
    [InlineData("NOT ANY catalogs == 'Testing'", null)]
    // Connectives
    [InlineData("arch == 'x64' AND hostname == 'A'", "arch == 'x64' AND hostname == 'A'")]
    [InlineData("arch == 'x64' and hostname == 'A' and domain == 'B'", "arch == 'x64' AND hostname == 'A' AND domain == 'B'")]
    [InlineData("arch == 'x64' OR hostname == 'A'", "arch == 'x64' OR hostname == 'A'")]
    [InlineData("arch == 'x64' AND hostname == 'A' OR domain == 'B'", null)]
    [InlineData("(arch == 'x64' OR hostname == 'A') AND domain == 'B'", null)]
    [InlineData("(arch == 'x64')", null)]
    [InlineData("NOT arch == 'x64'", null)]
    [InlineData("NOT (arch == 'x64')", "NOT (arch == 'x64')")]
    [InlineData("not(arch == 'x64')", "NOT (arch == 'x64')")]
    [InlineData("NOT (arch == 'x64' OR hostname == 'A')", "NOT (arch == 'x64' OR hostname == 'A')")]
    [InlineData("NOT (arch == 'x64' AND hostname == 'A')", null)]
    [InlineData("NOT (arch == 'x64') AND hostname == 'A'", null)]
    [InlineData("NOT (arch == 'x64') AND NOT (hostname == 'A')", null)]
    [InlineData("NOT (NOT (arch == 'x64'))", null)]
    [InlineData("NOT (ANY catalogs == 'A') OR NOT (ANY catalogs == 'B')", "NOT (ANY catalogs == 'A') OR NOT (ANY catalogs == 'B')")]
    [InlineData("NOT (NOT (ANY catalogs == 'A') OR arch == 'x64')", "NOT (NOT (ANY catalogs == 'A') OR arch == 'x64')")]
    public void Condition_KeepsItsMeaningOrStaysInCustom(string condition, string? expected)
    {
        var parsed = PredicateParser.TryParse(condition, out var builder);

        if (expected is null)
        {
            parsed.Should().BeFalse();
            return;
        }

        parsed.Should().BeTrue();
        PredicateSerializer.ToPredicateString(builder).Should().Be(expected);

        // The dialog swaps an operator its list does not offer for the first one.
        foreach (var row in builder.Rows)
        {
            var keypath = PredicateKeypaths.Find(row.Keypath);
            keypath.Should().NotBeNull();
            PredicateOperators.For(keypath!.ValueType).Select(o => o.Token).Should().Contain(row.OperatorToken);
        }
    }

    [Fact]
    public void NoneOfSeveralRows_IsWrittenAsNotAny()
    {
        var builder = new PredicateBuilder { Compound = CompoundType.None };
        builder.Rows.Add(new PredicateRow { Keypath = "arch", OperatorToken = "==", Value = "x64" });
        builder.Rows.Add(new PredicateRow { Keypath = "hostname", OperatorToken = "==", Value = "A" });

        PredicateSerializer.ToPredicateString(builder).Should().Be("NOT (arch == 'x64' OR hostname == 'A')");
    }

    [Fact]
    public void TypedApostrophe_IsWrittenInDoubleQuotes()
    {
        // The client has no escape inside a quoted value.
        var builder = new PredicateBuilder();
        builder.Rows.Add(new PredicateRow { Keypath = "username", OperatorToken = "==", Value = "O'Brien" });

        PredicateSerializer.ToPredicateString(builder).Should().Be("username == \"O'Brien\"");
    }

    [Fact]
    public void ValueWithBothQuotes_IsNotWritten()
    {
        // The client ends a value at the next matching quote and has no escape.
        var builder = new PredicateBuilder();
        builder.Rows.Add(new PredicateRow { Keypath = "username", OperatorToken = "==", Value = "O'Brien \"Bo\"" });

        var write = () => PredicateSerializer.ToPredicateString(builder);

        write.Should().Throw<InvalidOperationException>().WithMessage("*both quote characters*");
    }
}
