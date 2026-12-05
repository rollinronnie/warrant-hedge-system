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

var app = builder.Build();

// ===== Configure the HTTP request pipeline. =====
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapControllers();

app.Run();
