using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Infrastructure.Persistence;

namespace TFG.BackendTests.Integration
{
    public class IntegrationFactory : WebApplicationFactory<Program>
    {
        private IServiceScope _scope;
        private AppDbContext _db;
        private readonly string _dbName = Guid.NewGuid().ToString();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));

                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseInMemoryDatabase(_dbName);
                });
            });
        }

        public async Task InitializeAsync()
        {
            _scope = Services.CreateScope();
            _db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await _db.Database.EnsureCreatedAsync();


            if (!await _db.MusicalGenres.AnyAsync())
            {
                await _db.MusicalGenres.AddRangeAsync(
                    new MusicalGenre(0, "Rock", "Rock", "Rock"),
                    new MusicalGenre(0, "Pop", "Pop", "Pop"),
                    new MusicalGenre(0, "Jazz", "Jazz", "Jazz"),
                    new MusicalGenre(0, "Classical", "Classical", "Classical"),
                    new MusicalGenre(0, "Electronic", "Electronic", "Electronic")
                );
                await _db.SaveChangesAsync();
            }
        }

        public async Task DisposeAsync()
        {
            if (_db != null)
            {
                await _db.Database.EnsureDeletedAsync();
                await _db.DisposeAsync();
            }
            _scope?.Dispose();
        }


        public AppDbContext CreateDbContext()
        {
            var scope = Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<AppDbContext>();
        }
    }
}
