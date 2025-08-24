namespace CarInsurance.Api.Models;

public class InsuranceClaim
{
    public long Id { get; set; }

    public long CarId { get; set; }
    public Car Car { get; set; } = default!;

    public DateOnly ClaimDate { get; set; }             // ACTUAL DATE OF THE CLAIM
    public string Description { get; set; } = default!; // DESCRIPTION OF THE CLAIM
    public decimal Amount { get; set; }                 // AMOUNT CLAIMED
}
