using CarInsurance.Api.Dtos;
using CarInsurance.Api.Services;
using Microsoft.AspNetCore.Mvc;
using System.Globalization; // NEEDED FOR DateOnly PARSING

namespace CarInsurance.Api.Controllers;

[ApiController]
[Route("api")]
public class CarsController(CarService service) : ControllerBase
{
    private readonly CarService _service = service;

    [HttpGet("cars")]
    public async Task<ActionResult<List<CarDto>>> GetCars()
        => Ok(await _service.ListCarsAsync());

    [HttpGet("cars/{carId:long}/insurance-valid")]
    public async Task<ActionResult<InsuranceValidityResponse>> IsInsuranceValid(long carId, [FromQuery] string date)
    {
        // ONLY YYYY-MM-DD FORMAT IS ACCEPTED
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return BadRequest("Invalid date format. Use YYYY-MM-DD.");

        // REJECT DATES OUTSIDE 1900-2100 RANGE
        if (parsed < new DateOnly(1900, 1, 1) || parsed > new DateOnly(2100, 12, 31))
            return BadRequest("Date out of acceptable range (1900–2100).");

        // CHECK INSURANCE VALIDITY
        try
        {
            var valid = await _service.IsInsuranceValidAsync(carId, parsed);
            return Ok(new InsuranceValidityResponse(carId, parsed.ToString("yyyy-MM-dd"), valid));
        }
        catch (KeyNotFoundException)    // CAR NOT FOUND
        {
            return NotFound();  // RETURN 404
        }
    }

    [HttpPost("cars/{carId:long}/claims")]
    public async Task<ActionResult<ClaimDto>> RegisterClaim(long carId, [FromBody] CreateClaimRequest request)  // FUNCTIONALITY FOR REGISTER CLAIM
    {
        // VALIDATE REQUEST
        if (!DateOnly.TryParse(request.ClaimDate, out var parsed)) return BadRequest("Invalid date format. Use YYYY-MM-DD.");

        // REJECT DATES OUTSIDE 1900-2100 RANGE
        if (parsed < new DateOnly(1900, 1, 1) || parsed > new DateOnly(2100, 12, 31))
            return BadRequest("Date out of acceptable range (1900–2100).");

        // VALIDATE DESCRIPTION
        if (string.IsNullOrWhiteSpace(request.Description)) return BadRequest("Description is required.");

        // VALIDATE AMOUNT
        if (request.Amount < 0) return BadRequest("Amount must be >= 0.");

        // TRY TO REGISTER THE CLAIM
        try
        {
            var created = await _service.RegisterClaimAsync(carId, request);       
            return CreatedAtAction(nameof(GetHistory), new { carId }, created); // RETURN THE CREATED CLAIM
        }
        catch (KeyNotFoundException) { return NotFound(); } // CAR NOT FOUND
        catch (ArgumentException ex) { return BadRequest(ex.Message); } // INVALID ARGUMENTS
    }

    [HttpGet("cars/{carId:long}/history")]
    public async Task<ActionResult<CarHistoryDto>> GetHistory(long carId)   // FUNCTIOALITY FOR GET HISTORY
    {
        try { return Ok(await _service.GetHistoryAsync(carId)); }   // RETURN THE CAR HISTORY
        catch (KeyNotFoundException) { return NotFound(); } // CAR NOT FOUND
    }

}
