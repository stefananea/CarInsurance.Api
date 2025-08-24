using CarInsurance.Api.Data;
using CarInsurance.Api.Dtos;
using CarInsurance.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarInsurance.Api.Services;

public class CarService(AppDbContext db)
{
    private readonly AppDbContext _db = db;

    public async Task<List<CarDto>> ListCarsAsync()
    {
        return await _db.Cars.Include(c => c.Owner)
            .Select(c => new CarDto(c.Id, c.Vin, c.Make, c.Model, c.YearOfManufacture,
                                    c.OwnerId, c.Owner.Name, c.Owner.Email))
            .ToListAsync();
    }

    public async Task<bool> IsInsuranceValidAsync(long carId, DateOnly date)
    {
        var carExists = await _db.Cars.AnyAsync(c => c.Id == carId);
        if (!carExists) throw new KeyNotFoundException($"Car {carId} not found");

        return await _db.Policies.AnyAsync(p =>
            p.CarId == carId &&
            p.StartDate <= date &&
            p.EndDate >= date       //(p.EndDate == null || DISABLED FOR NOT NULL p.EndDate >= date
        );
    }

    public async Task<ClaimDto> RegisterClaimAsync(long carId, CreateClaimRequest req)  // RETURN ClaimDto
    {
        var car = await _db.Cars.FindAsync(carId);
        if (car == null) throw new KeyNotFoundException($"Car {carId} not found");

        if (!DateOnly.TryParse(req.ClaimDate, out var date))
            throw new ArgumentException("Invalid date format. Use YYYY-MM-DD.");
        if (date < new DateOnly(1900, 1, 1) || date > new DateOnly(2100, 12, 31))
            throw new ArgumentException("Date out of acceptable range (1900–2100).");
        if (string.IsNullOrWhiteSpace(req.Description))
            throw new ArgumentException("Description is required.");
        if (req.Amount < 0)
            throw new ArgumentException("Amount must be >= 0.");

        var claim = new InsuranceClaim { CarId = carId, ClaimDate = date, Description = req.Description.Trim(), Amount = req.Amount };
        _db.Claims.Add(claim);
        await _db.SaveChangesAsync();

        return new ClaimDto(claim.Id, claim.ClaimDate.ToString("yyyy-MM-dd"), claim.Description, claim.Amount);
    }

    public async Task<CarHistoryDto> GetHistoryAsync(long carId)    // RETURN CarHistoryDto
    {
        var exists = await _db.Cars.AnyAsync(c => c.Id == carId);
        if (!exists) throw new KeyNotFoundException($"Car {carId} not found");

        var policies = await _db.Policies
            .Where(p => p.CarId == carId)
            .OrderBy(p => p.StartDate)
            .Select(p => new PolicyPeriodDto(p.Provider ?? "Unknown", p.StartDate.ToString("yyyy-MM-dd"), p.EndDate.ToString("yyyy-MM-dd")))
            .ToListAsync();

        var claims = await _db.Claims
            .Where(c => c.CarId == carId)
            .OrderBy(c => c.ClaimDate)
            .Select(c => new ClaimDto(c.Id, c.ClaimDate.ToString("yyyy-MM-dd"), c.Description, c.Amount))
            .ToListAsync();

        return new CarHistoryDto(carId, policies, claims);
    }
}
