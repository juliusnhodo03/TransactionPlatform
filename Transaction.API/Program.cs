using Microsoft.EntityFrameworkCore;
using Transaction.API.Middleware;
using Transaction.Application.Interfaces;
using Transaction.Application.Services;
using Transaction.Infrastructure.Persistence;
using Transaction.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<
    ITransactionService,
    TransactionService>();

builder.Services.AddScoped<ITransactionRepository, EfTransactionRepository>();

builder.Services.AddControllers();

builder.Services.AddProblemDetails();

builder.Services.AddExceptionHandler<
    ExceptionHandlingMiddleware>();

builder.Services.AddDbContext<TransactionDbContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();

public partial class Program;