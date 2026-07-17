using inventoryweb.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.HttpOverrides;
using MySqlConnector;
using inventoryweb.Services;

var builder = WebApplication.CreateBuilder(args);

// Runtime authentication settings are kept outside the container image so
// administrator password resets survive deploys and rollbacks.
var runtimeConfigDir = builder.Configuration["RUNTIME_CONFIG_DIR"];
if (string.IsNullOrWhiteSpace(runtimeConfigDir))
    runtimeConfigDir = Path.Combine(builder.Environment.ContentRootPath, "runtime");
Directory.CreateDirectory(runtimeConfigDir);
builder.Configuration.AddJsonFile(
    Path.Combine(runtimeConfigDir, "authsettings.json"),
    optional: true,
    reloadOnChange: true);

// Match the flat environment-variable contract used by the Docker deployment,
// while retaining appsettings.json as a local-development fallback.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var dbHost = builder.Configuration["DB_HOST"];
if (!string.IsNullOrWhiteSpace(dbHost))
{
    var dbPort = builder.Configuration["DB_PORT"] ?? "3306";
    var dbName = builder.Configuration["DB_NAME"] ?? "inventorywebdb";
    var dbUser = builder.Configuration["DB_USER"] ?? "root";
    var dbPassword = builder.Configuration["DB_PASSWORD"] ?? "";
    connectionString = $"Server={dbHost};Port={dbPort};Database={dbName};User={dbUser};Password={dbPassword};SslMode=None;";
}

if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Database connection is not configured.");

var connectionStringBuilder = new MySqlConnectionStringBuilder(connectionString)
{
    AllowPublicKeyRetrieval = true
};
connectionString = connectionStringBuilder.ConnectionString;

builder.Configuration["ConnectionStrings:DefaultConnection"] = connectionString;

static void MapEnvironmentSetting(IConfiguration configuration, string environmentKey, string configurationKey)
{
    var value = configuration[environmentKey];
    if (value is not null)
        configuration[configurationKey] = value;
}

MapEnvironmentSetting(builder.Configuration, "SMTP_HOST", "Smtp:Host");
MapEnvironmentSetting(builder.Configuration, "SMTP_PORT", "Smtp:Port");
MapEnvironmentSetting(builder.Configuration, "SMTP_SSL", "Smtp:EnableSsl");
MapEnvironmentSetting(builder.Configuration, "SMTP_USERNAME", "Smtp:Username");
MapEnvironmentSetting(builder.Configuration, "SMTP_PASSWORD", "Smtp:Password");
MapEnvironmentSetting(builder.Configuration, "SMTP_USERNAME", "Email:From");
MapEnvironmentSetting(builder.Configuration, "SMTP_PASSWORD", "Email:Password");

builder.Services.AddControllersWithViews().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(new Version(8, 4, 0))
    ));

builder.Services.AddControllers();

// CORS: AllowAnyOrigin is incompatible with cookies.
// Use AllowCredentials + specific origins for cookie-based auth.
builder.Services.AddCors(options => {
    options.AddPolicy("AllowAll", policy =>
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials());
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// --- AUTH ---
builder.Services.AddScoped<EmailService>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.None;
    options.Cookie.Name = ".Smart.Session";
});
// ------------

var app = builder.Build();

_ = ReservationChecker.Start(connectionString);

app.UseForwardedHeaders();
app.UseCors("AllowAll");

if (app.Environment.IsDevelopment())
    app.UseDeveloperExceptionPage();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.ContentType = "application/json";
        var ex = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        await context.Response.WriteAsync(
            System.Text.Json.JsonSerializer.Serialize(new { error = ex?.Error.Message })
        );
    });
});

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}");

app.MapControllers();

app.Run();
