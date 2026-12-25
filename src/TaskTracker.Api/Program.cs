using TaskTracker.Infrastructure;
using System.Text.Json.Serialization;
using TaskTracker.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddInfrastructure(builder.Configuration);

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<UserSeeder>();
    var seedUsers = app.Configuration.GetSection("SeedUsers").Get<List<SeedUser>>() ?? [];
    await seeder.SeedAsync(seedUsers);

}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
