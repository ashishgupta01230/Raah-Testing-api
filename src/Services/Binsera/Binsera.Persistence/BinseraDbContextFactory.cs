using Binsera.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Binsera.Persistence
{
    public class BinseraDbContextFactory : IDesignTimeDbContextFactory<BinseraDbContext>
    {
        public BinseraDbContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<BinseraDbContext>()
                .UseSqlServer("Server=.;Database=RaahDesignTime;Trusted_Connection=True;TrustServerCertificate=True")
                .Options;

            return new BinseraDbContext(options, new DesignTimeCurrentUserService());
        }

        private sealed class DesignTimeCurrentUserService : ICurrentUserService
        {
            public long UserId => 1;
        }
    }
}
