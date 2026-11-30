using Application.Customers;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace Domain.UnitTests;

public class CustomerValidatorTests
{
    private readonly CreateCustomerRequestValidator _validator = new();

    [Fact]
    public void Valid_request_passes()
    {
        var result = _validator.TestValidate(new CreateCustomerRequest("Acme Corp", "ops@acme.example", "Acme"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("", "ops@acme.example")]
    [InlineData("A", "ops@acme.example")]
    [InlineData("Acme Corp", "not-an-email")]
    public void Invalid_request_fails(string name, string email)
    {
        var result = _validator.TestValidate(new CreateCustomerRequest(name, email, "Acme"));

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Errors_are_grouped_by_property_for_problem_details()
    {
        var result = _validator.Validate(new CreateCustomerRequest(string.Empty, "invalid", "Acme"));

        var problem = result.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());

        problem.Should().ContainKey("Name");
        problem.Should().ContainKey("Email");
    }
}
