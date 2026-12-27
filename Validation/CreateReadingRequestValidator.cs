using System;
using System.Linq;
using FluentValidation;
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Settings;
using Microsoft.Extensions.Options;

namespace IoTTelemetryLab.Validation;

public class CreateReadingRequestValidator : AbstractValidator<CreateReadingRequest>
{
    private static readonly string[] AllowedCircuits =
    {
        "C1",
        "C2",
        "C3"
    };

    public CreateReadingRequestValidator(IOptions<TelemetrySettings> options)
    {
        var limits = options.Value;

        RuleFor(x => x.Value)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("Значення показу обов'язкове.")
            .InclusiveBetween(limits.MinValue, limits.MaxValue)
            .WithMessage("Значення показу має бути від {From} до {To}.");

        RuleFor(x => x.Timestamp)
            .Must(ts => ts <= DateTime.UtcNow.AddMinutes(1))
            .When(x => x.Timestamp.HasValue)
            .WithMessage("Час показу не може бути в майбутньому.");

        RuleFor(x => x.Circuit)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Коло обов'язкове.")
            .Must(circuit =>
                circuit != null && AllowedCircuits.Contains(circuit))
            .WithMessage("Коло має бути одним із значень: C1, C2, C3.");
    }
}