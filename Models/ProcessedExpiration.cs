namespace CarInsurance.Api.Models;

public class ProcessedExpiration
{
    public long Id { get; set; }                // EXPIRATION RECORD ID
    public long PolicyId { get; set; }          // UNIQUE POLICY ID
    public DateTime LoggedAtUtc { get; set; }   // WHEN THE EXPIRATION WAS LOGGED
}
