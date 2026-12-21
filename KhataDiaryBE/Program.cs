using Dapper;
using KhataDiary.Applications.Company;
using KhataDiary.Factories;
using KhataDiary.Infrastructure.Persistence.Repositories;
using KhataDiary.Middlewares;
using KhataDiary.Services;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<SqliteInitializer>();
//builder.Services.AddSingleton(
//    NpgsqlDataSource.Create(
//        builder.Configuration.GetConnectionString(
//            "DefaultConnection")!
//    )
//);

builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
builder.Services.AddScoped<SessionService>();
    
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<ICompanyService, CompanyService>();

SqlMapper.AddTypeHandler(
    new AccountCodeModeHandler());


builder.Services.AddCors(options =>
{
    options.AddPolicy("Angular", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

await app.Services
    .GetRequiredService<SqliteInitializer>()
    .InitializeAsync();


app.UseAuthorization();
app.UseCors("Angular");
app.UseMiddleware<SessionMiddleware>(); 
app.UseMiddleware<ExceptionMiddleware>();


app.MapControllers();


app.Run();
