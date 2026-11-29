using EticaretMicroservice.Services.Order.Application.Commands;
using EticaretMicroservice.Services.Order.Domain.Enums;
using FluentValidation;

namespace EticaretMicroservice.Services.Order.Application.Validators;

public class AdvanceFulfillmentCommandValidator : AbstractValidator<AdvanceFulfillmentCommand>
{
    // Ada göre karşılaştırılır: Enum.TryParse "3" gibi sayısal değerleri de kabul ederdi
    private static readonly string[] Targets =
    {
        nameof(FulfillmentStatus.Hazirlaniyor),
        nameof(FulfillmentStatus.Kargoda),
        nameof(FulfillmentStatus.TeslimEdildi)
    };

    public AdvanceFulfillmentCommandValidator()
    {
        RuleFor(x => x.TargetStatus)
            .Must(status => Targets.Contains(status))
            .WithMessage("Geçersiz teslimat durumu.");
    }
}
