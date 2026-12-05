using System.Data;
using Dapper;
using Scalar.AspNetCore;
using WarrantHedge.Api.Data;
using WarrantHedge.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Dapper：C# 的 string 參數一律以 VARCHAR 送出，跟資料庫欄位型別一致，避免隱含轉換
SqlMapper.AddTypeMap(typeof(string), DbType.AnsiString);

// =====Add services to the container. =====
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<HedgeCalculator>();
builder.Services.AddScoped<WarrantDb>();

// CORS
const string FrontendCors = "Frontend";
builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCors, policy =>
        policy.WithOrigins("http://localhost:5173")
                    .WithHeaders("Content-Type", "Idempotency-Key")
                    .WithMethods("GET", "POST"));
});

// 統一錯誤格式
builder.Services.AddProblemDetails();

var app = builder.Build();

// ===== Configure the HTTP request pipeline. =====
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseCors(FrontendCors);
app.MapControllers();

app.Run();
