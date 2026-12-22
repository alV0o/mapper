using walker.Models;
using walker.Repository;
using walker.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

//dependency injection реализация
builder.Services.AddDbContext<PostgresContext>();

builder.Services.AddScoped<CityRepository>();
builder.Services.AddScoped<StreetRepository>();
builder.Services.AddScoped<StreetsSectionRepository>();
builder.Services.AddScoped<WalkedSectionRepository>();

builder.Services.AddScoped<MapService>();
builder.Services.AddScoped<OsmService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Walker API v1");
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
