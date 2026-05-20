using FinCore.Services.Data;
using FinCore.Services.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();

// Register Entity Framework Core DbContext
var connectionString = "Server=(localdb)\\mssqllocaldb;Database=FinCoreDB;Trusted_Connection=true;";
builder.Services.AddDbContext<BankingContext>(options =>
    options.UseSqlServer(connectionString));

// Register business services
builder.Services.AddScoped<TransferService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
