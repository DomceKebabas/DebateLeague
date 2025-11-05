using DebateLeague.Application.Data;
using DebateLeague.Application.Interfaces;
using DebateLeague.Application.Services;
using DebateLeague.Application.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database
builder.Services.AddDbContext<DebateDbContext>(opt =>
    opt.UseSqlite("Data Source=debate.db"));

// Application services
builder.Services.AddScoped<IDebateService, DebateService>();
builder.Services.AddScoped<IGroupService, GroupService>();

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();