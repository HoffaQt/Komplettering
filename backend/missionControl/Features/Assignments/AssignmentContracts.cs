using System.ComponentModel.DataAnnotations;

namespace MissionControl.Features.Assignments;

public sealed class AssignmentInput
{
    [Required, StringLength(150)]
    public string Name { get; init; } = "";

    [Required, StringLength(150)]
    public string Customer { get; init; } = "";

    [Required, ContractDecimal("0.01", "99999999.99")]
    public decimal? SoldHours { get; init; }

    [Required, ContractDecimal("0", "9999999999.99")]
    public decimal? ContractAmountSek { get; init; }
}

public sealed class BookingInput
{
    [Required, StringLength(150)]
    public string ConsultantName { get; init; } = "";

    [Required, ContractDecimal("0.01", "99999999.99")]
    public decimal? OrderedHours { get; init; }
}

internal sealed class ContractDecimalAttribute : RangeAttribute
{
    public ContractDecimalAttribute(string min, string max) : base(typeof(decimal), min, max)
    {
        ParseLimitsInInvariantCulture = true;
        ErrorMessage = "{0} måste ligga mellan {1} och {2} och ha högst två decimaler.";
    }

    public override bool IsValid(object? value) =>
        base.IsValid(value) && (value is not decimal number || number == decimal.Round(number, 2));
}

public sealed record BookingView(Guid Id, string ConsultantName, decimal OrderedHours);

public sealed record AssignmentView(Guid Id, string Name, string Customer, decimal SoldHours, decimal ContractAmountSek, IReadOnlyList<BookingView> Bookings)
{
    public decimal OrderedHours => Bookings.Sum(booking => booking.OrderedHours);
    public decimal ExceededHours => Math.Max(0, OrderedHours - SoldHours);
    public bool IsOverbooked => ExceededHours > 0;
}
