using ProbabilityCalculator.Core.Validation;

namespace ProbabilityCalculator.Tests.Core;

public class ProbabilityValidatorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(0.5)]
    public void Accepts_values_in_range_inclusive(decimal value)
    {
        var result = ProbabilityValidator.Validate(value, "A");

        Assert.True(result.IsValid);
        Assert.Equal(value, result.Value);
        Assert.Null(result.ErrorMessage);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    [InlineData(-1)]
    [InlineData(2)]
    public void Rejects_values_out_of_range(decimal value)
    {
        var result = ProbabilityValidator.Validate(value, "A");

        Assert.False(result.IsValid);
        Assert.Equal("A", result.FieldName);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Rejects_missing_value_with_field_name()
    {
        var result = ProbabilityValidator.Validate(null, "B");

        Assert.False(result.IsValid);
        Assert.Equal("B", result.FieldName);
        Assert.Contains("required", result.ErrorMessage!, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(0.0000000001)]
    [InlineData(0.9999999999)]
    public void Accepts_values_just_inside_the_boundaries(decimal value)
    {
        Assert.True(ProbabilityValidator.Validate(value, "A").IsValid);
    }

    [Theory]
    [InlineData(-0.0000000001)]
    [InlineData(1.0000000001)]
    public void Rejects_values_just_outside_the_boundaries(decimal value)
    {
        Assert.False(ProbabilityValidator.Validate(value, "A").IsValid);
    }

    [Fact]
    public void Out_of_range_message_names_the_field_and_the_valid_range()
    {
        var result = ProbabilityValidator.Validate(1.5m, "A");

        Assert.Contains("A", result.ErrorMessage!);
        Assert.Contains("between 0 and 1", result.ErrorMessage!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Valid_result_has_no_field_name_or_error()
    {
        var result = ProbabilityValidator.Validate(0.5m, "A");

        Assert.Null(result.FieldName);
        Assert.Null(result.ErrorMessage);
    }
}
