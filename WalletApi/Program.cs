using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using WalletApi.Data;
using WalletApi.Middleware;
using WalletApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Wallet API",
        Version = "v1",
        Description = "Backend Wallet API supporting accounts, deposits, atomic transfers in integer paise, and idempotency."
    });
});

var connectionString = builder.Configuration.GetConnectionString("WalletDatabase")
    ?? "Data Source=wallet.db";

builder.Services.AddDbContext<WalletDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddSingleton<WalletWriteLock>();
builder.Services.AddScoped<IWalletService, WalletService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<WalletDbContext>();
    dbContext.Database.EnsureCreated();
    dbContext.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000;");
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Wallet API v1");
});

app.MapControllers();

app.Run();

public partial class Program { }
