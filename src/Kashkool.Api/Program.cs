using System.Text;
using Kashkool.Api.Infrastructure;
using Kashkool.Application;
using Kashkool.Application.Abstractions;
using Kashkool.Infrastructure;
using Kashkool.Infrastructure.Persistence;
using Kashkool.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Render (and any container host) injects PORT; bind to it explicitly.
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddSingleton<Kashkool.Api.Reports.PdfReportService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Kashkool API",
        Version = "v1",
        Description = "كشكول — إدارة حصص الدروس: الحضور ومصاريف الشهر."
    });

    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "حط الـ access token هنا.",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    options.AddSecurityDefinition("Bearer", scheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });
});

var jwt = JwtOptions.FromConfiguration(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = jwt.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();

// Create the schema on first boot. Postgres may still be starting, so retry briefly.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var connectionString = db.Database.GetConnectionString() ?? string.Empty;

    app.Logger.LogInformation("Database provider in use: {Provider}", DatabaseConnection.IsPostgres(connectionString) ? "PostgreSQL" : "SQLite");

    if (!DatabaseConnection.IsPostgres(connectionString))
    {
        var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;
        var directory = Path.GetDirectoryName(Path.GetFullPath(dataSource));
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
    }

    for (var attempt = 1; ; attempt++)
    {
        try
        {
            Kashkool.Infrastructure.Persistence.DatabaseBootstrap.EnsureDatabaseExists(connectionString);

            // Postgres is migrated (migrations are generated for it); SQLite is a local
            // developer convenience and simply gets the current model.
            if (Kashkool.Infrastructure.Persistence.DatabaseConnection.IsPostgres(connectionString))
                db.Database.Migrate();
            else
                db.Database.EnsureCreated();
            break;
        }
        catch (Exception ex) when (attempt < 6)
        {
            app.Logger.LogWarning(ex, "Database not ready (attempt {Attempt}); retrying in 3s", attempt);
            Thread.Sleep(TimeSpan.FromSeconds(3));
        }
    }
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Kashkool API v1");
    options.RoutePrefix = "swagger";
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapFallbackToFile("index.html");

app.Run();
