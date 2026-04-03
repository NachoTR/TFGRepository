using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.BackendTests.Integration.API;
using TFG.Infrastructure.Persistence;

public abstract class IntegrationTestBase
{
    protected readonly HttpClient _client;
    protected readonly ApiFactory _factory;
    private IServiceScope _scope;
    private bool _disposed = false;

    protected IntegrationTestBase(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    protected AppDbContext GetDbContext()
    {
        _scope = _factory.Services.CreateScope();
        return _scope.ServiceProvider.GetRequiredService<AppDbContext>();
    }

    protected async Task CleanupDatabase()
    {
        if (_scope != null)
        {
            var db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();

          
            db.UserSurveys.RemoveRange(db.UserSurveys);
            db.MusicalGenres.RemoveRange(db.MusicalGenres);
            db.Users.RemoveRange(db.Users);
            db.Audios.RemoveRange(db.Audios);
            db.Surveys.RemoveRange(db.Surveys);

            await db.SaveChangesAsync();
            
        }
    }


}