using LibraryManagement.Api.DTOs.Categories;
using LibraryManagement.Api.Validators.Categories;

namespace LibraryManagement.UnitTest.Validators.Categories;

[TestFixture]
public class UpdateCategoryDtoValidatorTests
{
    private readonly UpdateCategoryDtoValidator _validator = new();

    [Test]
    public async Task ShouldReturnFalse_IfNameIsEmpty()
    {
        var dto = new UpdateCategoryDto { Name = "" };
        var result = await _validator.ValidateAsync(dto);
        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public async Task ShouldReturnFalse_IfNameIsTooLong()
    {
        var dto = new UpdateCategoryDto { Name = "VERYLongNameThatExceedsTheMaximumAllowedLengthForCategoryNamesInTheSystem_________________________________________________________________________________" };
        var result = await _validator.ValidateAsync(dto);
        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public async Task ShouldReturnTrue_IfNameIsValid()
    {
        var dto = new UpdateCategoryDto { Name = "Fiction" };
        var result = await _validator.ValidateAsync(dto);
        Assert.That(result.IsValid, Is.True);
    }
}
