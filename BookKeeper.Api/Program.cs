using BookKeeper.Core;
using BookKeeper.Core.Repository;
using Scalar.AspNetCore;
using Microsoft.EntityFrameworkCore;
using BookKeeper.Infrastructure;
using BookKeeper.Api.Auth;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

// The API stores the books in PostgreSQL through EF Core. The connection string comes from Docker Compose
// (ConnectionStrings__DefaultConnection) or from user-secrets when the API runs with dotnet run.
// Scoped: one DbContext per request, so the repository and the service are scoped too.
builder.Services.AddDbContext<BookKeeperDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IBookRepository, EfBookRepository>();
builder.Services.AddScoped<BookService>();
builder.Services.AddScoped<IUserRepository, EfUserRepository>();
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddScoped<AuthService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) => 
{
    bearer.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Value.Issuer,
        ValidateAudience = true,
        ValidAudience = jwt.Value.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Value.Key)),
        ValidateLifetime = true
    };
});

builder.Services.AddAuthorization();

// The frontend runs in the browser (Blazor WebAssembly), on another address than the API, so the browser asks
// the API first if the frontend may call it (CORS). Cors:Origins in appsettings.json lists the frontend's addresses.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
        .AllowAnyHeader()
        .AllowAnyMethod()));

// GET /health is Healthy only when the API can reach the database.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<BookKeeperDbContext>();

// Stops the API at startup when the setting is missing or invalid, instead of failing at the first request.
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection("Jwt"))
    .Validate(options => options.Key.Length >= 32, "Jwt:Key is missing or shorter than 32 characters")
    .ValidateOnStart();

var app = builder.Build();

// Creates or updates the tables when the API starts. Only Docker Compose turns this on (Database__MigrateOnStartup),
// so the tests and dotnet run never touch the database schema.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<BookKeeperDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.AddPreferredSecuritySchemes("Bearer"));
}

app.UseHttpsRedirection();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
