using LogisticsHub.Api.Bootstrap;
using LogisticsHub.Api.Endpoints;
using LogisticsHub.Application.Bootstrap;
using LogisticsHub.Infrastructure.Bootstrap;
using LogisticsHub.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Cada capa registra lo suyo desde su propia carpeta Bootstrap.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices();

var app = builder.Build();

// Aplica las migraciones al arrancar: el archivo SQLite se crea solo en la primera ejecución.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<LogisticsDbContext>().Database.Migrate();
}

app.UseApiPipeline();
app.MapShipmentEndpoints();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).ExcludeFromDescription();

app.Run();
