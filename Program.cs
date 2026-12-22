using TaskApi.Business;
using TaskApi.DataAccess;
using TaskApi.Presentation;

namespace TaskApi
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services
                .AddDataAccess(builder.Configuration)
                .AddBusiness()
                .AddPresentation(builder.Configuration, builder.Environment);

            var app = builder.Build();

            await DbInitializer.InitializeAsync(app.Services);
            app.UsePresentation();

            await app.RunAsync();
        }
    }
}
