using EticaretMicroservice.Catalog.Api.Models;
using EticaretMicroservice.Catalog.Api.Services;
using FluentAssertions;

namespace EticaretMicroservice.UnitTests.Catalog;

public class ProductSearchFieldsTests
{
    [Theory]
    [InlineData("Işık", "isik")]
    [InlineData("ÇANTA", "canta")]
    [InlineData("İğne Üstü Şövalye", "igne ustu sovalye")]
    [InlineData("  ", "")]
    [InlineData(null, "")]
    public void Normalize_FoldsTurkishCharactersToAscii(string? input, string expected)
    {
        ProductSearchFields.Normalize(input).Should().Be(expected);
    }

    [Fact]
    public void Apply_BuildsSearchTextFromNameCategoryAndDescription()
    {
        var product = new Product { Name = "Deri Sırt Çantası", Category = "Çanta", Description = "El yapımı" };

        ProductSearchFields.Apply(product);

        product.SearchText.Should().Be("deri sirt cantasi canta el yapimi");
    }

    [Theory]
    [InlineData(750, 1000, 25)]
    [InlineData(3499, 3999, 13)]
    [InlineData(1000, null, 0)]
    [InlineData(1000, 900, 0)]
    public void Apply_ComputesDiscountPercentOnlyWhenListPriceIsHigher(int price, int? compareAtPrice, int expected)
    {
        var product = new Product { Name = "x", Description = "x", Price = price, CompareAtPrice = compareAtPrice };

        ProductSearchFields.Apply(product);

        product.DiscountPercent.Should().Be(expected);
    }
}
