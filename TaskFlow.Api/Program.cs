using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Middlewares;
using TaskFlow.BLL.Services;
using TaskFlow.BLL.Validators;
using TaskFlow.DAL.Data;
using TaskFlow.DAL.Interfaces;
using TaskFlow.DAL.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

//sql server
builder.Services.AddDbContext<TaskFlowDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

//repos
builder.Services.AddScoped<ITaskItemRepository, TaskItemRepository>();

//services
builder.Services.AddScoped<ITaskItemService, TaskItemService>();

//validator
builder.Services.AddValidatorsFromAssemblyContaining<CreateTaskItemRequestValidator>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}


app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
