using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TutorialBoard.Api.Data;
using TutorialBoard.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Database Connection (Oracle 21c XE with EF Core 10)
var connectionString = builder.Configuration.GetConnectionString("OracleConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:OracleConnection 이 설정되지 않았습니다. dotnet user-secrets 또는 환경변수(ConnectionStrings__OracleConnection)로 설정하세요.");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseOracle(connectionString);
});

// 2. Custom Services
builder.Services.AddScoped<IJwtService, JwtService>();

// 3. JWT Authentication Configuration
var jwtSection = builder.Configuration.GetSection("Jwt");
var keyString = jwtSection["Key"];
if (string.IsNullOrWhiteSpace(keyString) || Encoding.UTF8.GetByteCount(keyString) < 32)
    throw new InvalidOperationException("Jwt:Key 가 설정되지 않았거나 32바이트 미만입니다. dotnet user-secrets 또는 환경변수(Jwt__Key)로 설정하세요.");
var key = Encoding.UTF8.GetBytes(keyString);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtSection["Issuer"] ?? "TutorialBoardApi",
        ValidateAudience = true,
        ValidAudience = jwtSection["Audience"] ?? "TutorialBoardClient",
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// 4. Controllers & JSON Serialization (한글 깨짐 방지 UTF-8 인코딩)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

// 5. CORS Configuration (WinForms 및 웹 클라이언트 접속 허용)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// 6. Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Tutorial Board API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// 루트 경로 접속 시 Swagger로 리다이렉트
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();
