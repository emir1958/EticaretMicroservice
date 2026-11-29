using System.Globalization;
using System.Text;
using EticaretMicroservice.Catalog.Api.Models;

namespace EticaretMicroservice.Catalog.Api.Services;

public static class ProductSearchFields
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // "isik" yazan "Işık"ı, "canta" yazan "Çanta"yı bulsun diye hem kayıt hem sorgu aynı biçime indirgenir
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var builder = new StringBuilder(text.Length);
        foreach (var c in text.ToLower(Turkish))
        {
            builder.Append(c switch
            {
                'ı' => 'i',
                'ğ' => 'g',
                'ü' => 'u',
                'ş' => 's',
                'ö' => 'o',
                'ç' => 'c',
                _ => c
            });
        }
        return builder.ToString();
    }

    public static void Apply(Product product)
    {
        product.SearchText = Normalize($"{product.Name} {product.Category} {product.Description}");
        product.DiscountPercent = product.CompareAtPrice > product.Price
            ? (int)Math.Round((1 - product.Price / product.CompareAtPrice.Value) * 100, MidpointRounding.AwayFromZero)
            : 0;
    }
}
