using GoRekapp;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

DependencyInjectionExtensions.AddTablesConfiguration(builder.Services, builder.Configuration);
DependencyInjectionExtensions.AddStravaConfiguration(builder.Services, builder.Configuration);
DependencyInjectionExtensions.AddOpenMeteoConfiguration(builder.Services, builder.Configuration);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

app.Run();
