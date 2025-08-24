using CarInsurance.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarInsurance.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Owner> Owners => Set<Owner>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<InsurancePolicy> Policies => Set<InsurancePolicy>();
    public DbSet<InsuranceClaim> Claims => Set<InsuranceClaim>();   // ADDED FOR INSURANCE CLAIMS
    public DbSet<ProcessedExpiration> ProcessedExpirations => Set<ProcessedExpiration>();   // ADDED FOR PROCESSED EXPIRATIONS


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Car>()  
            .HasIndex(c => c.Vin)
            .IsUnique(false); // TODO: set true and handle conflicts

        modelBuilder.Entity<InsurancePolicy>()
            .Property(p => p.StartDate)
            .IsRequired();

        modelBuilder.Entity<InsurancePolicy>()  // ADDED TO ENFORCE NOT NULL
            .Property(p => p.EndDate)
            .IsRequired();

        modelBuilder.Entity<InsuranceClaim>()   // CONFIGURATIONS FOR INSURANCE CLAIMS
            .Property(c => c.Description)
            .IsRequired();

        modelBuilder.Entity<InsuranceClaim>()   // CONFIGURATIONS FOR INSURANCE CLAIMS
            .Property(c => c.Amount)
            .HasPrecision(18, 2);               // TO HANDLE MONEY VALUES

        modelBuilder.Entity<InsuranceClaim>()   // UNIQUE INDEX TO PREVENT DUPLICATE CLAIMS FOR THE SAME CAR ON THE SAME DATE
            .HasIndex(c => new { c.CarId, c.ClaimDate })
            .IsUnique(false); // SET TO FALSE TO AVOID ISSUES, CAN BE TRUE IF NEEDED

        modelBuilder.Entity<ProcessedExpiration>()
            .HasIndex(p => p.PolicyId)  // UNIQUE INDEX TO ENSURE A POLICY IS PROCESSED ONLY ONCE
            .IsUnique(true); // MUST BE TRUE TO ENFORCE UNIQUENESS
    }
}

public static class SeedData
{
    public static void EnsureSeeded(AppDbContext db)
    {
        if (db.Owners.Any()) return;

        var ana = new Owner { Name = "Ana Pop", Email = "ana.pop@example.com" };
        var bogdan = new Owner { Name = "Bogdan Ionescu", Email = "bogdan.ionescu@example.com" };
        db.Owners.AddRange(ana, bogdan);
        db.SaveChanges();

        var car1 = new Car { Vin = "VIN12345", Make = "Dacia", Model = "Logan", YearOfManufacture = 2018, OwnerId = ana.Id };
        var car2 = new Car { Vin = "VIN67890", Make = "VW", Model = "Golf", YearOfManufacture = 2021, OwnerId = bogdan.Id };
        db.Cars.AddRange(car1, car2);
        db.SaveChanges();

        db.Policies.AddRange(
            new InsurancePolicy { CarId = car1.Id, Provider = "Allianz", StartDate = new DateOnly(2024,1,1), EndDate = new DateOnly(2024,12,31) },
            new InsurancePolicy { CarId = car1.Id, Provider = "Groupama", StartDate = new DateOnly(2025,1,1), EndDate = new DateOnly(2025, 12, 31) }, // open-ended on purpose
                                                                                                                                                      // GIVEN THE NEW CONSTRAINT, I SET AN END DATE
            new InsurancePolicy { CarId = car2.Id, Provider = "Allianz", StartDate = new DateOnly(2025,3,1), EndDate = new DateOnly(2025,9,30) }
        );

        db.Claims.AddRange(     // ADDED INSURANCE CLAIMS PRE-SWAGGER WITH TO POSIBILITY TO ADD MORE POST-SWAGGER
            new InsuranceClaim
            {
                CarId = car1.Id,
                ClaimDate = new DateOnly(2024, 6, 10),
                Description = "Broken windshield",
                Amount = 900.50m
            },
            new InsuranceClaim
            {
                CarId = car2.Id,
                ClaimDate = new DateOnly(2025, 4, 5),
                Description = "Minor back accident",
                Amount = 1500.00m
            }
        );

        db.SaveChanges();
    }
}
