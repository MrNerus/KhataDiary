using Dapper;
using KhataDiary.Applications.Auth;
using KhataDiary.Applications.ChartOfAccounts;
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
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IChartOfAccountRepository, ChartOfAccountRepository>();
builder.Services.AddScoped<IChartOfAccountService, ChartOfAccountService>();

SqlMapper.AddTypeHandler(
    new AccountCodeModeHandler());
SqlMapper.AddTypeHandler(
    new AccountLevelTypeHandler());
SqlMapper.AddTypeHandler(
    new DefaultOpeningOnHandler());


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
