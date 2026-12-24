using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Demo.ServiceBooking.Persistence;

public sealed class ServiceBookingDbContextFactory : IDesignTimeDbContextFactory<ServiceBookingDbContext>
{
    public ServiceBookingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("APPFORGE_EF_CONNECTION_STRING")
            ?? "Host=localhost;Port=5432;Database=service_booking;Username=appforge";
        var options = new DbContextOptionsBuilder<ServiceBookingDbContext>();
        options.UseNpgsql(connectionString);

        return new ServiceBookingDbContext(options.Options);
    }
}
