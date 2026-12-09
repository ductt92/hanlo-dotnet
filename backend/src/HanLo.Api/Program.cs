using System.Text;
using System.Text.Json.Serialization;
using HanLo.Api.Auth;
using HanLo.Api.Controllers;
using HanLo.Api.Data;
using HanLo.Api.Infrastructure;
using HanLo.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// ---- Database: SQLite (mặc định, chạy ngay không cần cài gì), SQL Server (docker-compose) hoặc PostgreSQL (Render)
var provider = cfg["Database:Provider"] ?? "Sqlite";
builder.Services.AddDbContext<HanLoDbContext>(o =>
{
    if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
        o.UseSqlServer(cfg.GetConnectionString("SqlServer"), s => s.EnableRetryOnFailure());
    else if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
        o.UseNpgsql(PostgresUrl.ToConnectionString(cfg.GetConnectionString("Postgres")!), s => s.EnableRetryOnFailure());
    else
        o.UseSqlite(cfg.GetConnectionString("Sqlite") ?? "Data Source=hanlo.db");
});

builder.Services.AddSingleton(new ContentPaths(DataDirectory.Resolve(cfg["Content:DataDir"], builder.Environment.ContentRootPath)));
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<ActivityService>();
builder.Services.AddScoped<ContentImporter>();
builder.Services.AddHttpClient();

// ---- JWT
builder.Services.Configure<JwtOptions>(cfg.GetSection("Jwt"));
builder.Services.AddSingleton<TokenService>();
var jwt = cfg.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (jwt.Key.Length < 32) throw new InvalidOperationException("Jwt:Key phải dài ít nhất 32 ký tự.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
        NameClaimType = "name",
    };
});
builder.Services.AddAuthorization();

builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddResponseCaching();
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
builder.Services.AddHealthChecks().AddDbContextCheck<HanLoDbContext>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(cfg.GetSection("Cors:Origins").Get<string[]>() ?? []).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ---- Tạo DB và nạp 340 bài ở lần chạy đầu
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HanLoDbContext>();
    // Migration viết cho SQL Server; SQLite tạo bảng thẳng từ model; PostgreSQL có thể là DB dùng chung với bản Node/Go
    if (db.Database.IsSqlServer()) await db.Database.MigrateAsync();
    else if (db.Database.IsNpgsql()) await PostgresSetup.EnsureCreatedAsync(db);
    else await db.Database.EnsureCreatedAsync();
    await scope.ServiceProvider.GetRequiredService<ContentImporter>()
        .ImportIfEmptyAsync(app.Services.GetRequiredService<ContentPaths>().DataDir);
}

app.UseExceptionHandler();
app.UseResponseCompression();
if (cfg.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors();
app.UseResponseCaching();
app.UseDefaultFiles();
app.UseStaticFiles();   // bản build React (wwwroot/hoc-tieng-trung) khi chạy trong Docker
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");
// App React build với base /hoc-tieng-trung/ và dùng HashRouter, nên chỉ cần chuyển trang gốc sang đó
app.MapGet("/", () => Results.Redirect("/hoc-tieng-trung/")).ExcludeFromDescription();

app.Run();

public partial class Program;
