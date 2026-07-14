using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MoveIt.Services;
using MoveIt.Database;


var builder = WebApplication.CreateBuilder(args);

// Add Database Connection Factory
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();

// Add Real Production SQL Data Services
builder.Services.AddScoped<IAuthService, SqlAuthService>();
builder.Services.AddScoped<ITicketService, SqlTicketService>();
builder.Services.AddScoped<IAttachmentService, SqlAttachmentService>();
builder.Services.AddScoped<IEarningsService, SqlEarningsService>();
builder.Services.AddScoped<IBookingService, SqlBookingService>();
builder.Services.AddScoped<IInventoryService, SqlInventoryService>();
builder.Services.AddScoped<IPaymentService, SqlPaymentService>();

// Add Standard Web API Configurations
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure CORS if your React Native app runs into local network issues
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder =>
        {
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();