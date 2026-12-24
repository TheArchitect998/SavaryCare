using Savary.Health;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDatabaseHealth();
var app = builder.Build();
app.Services.GetRequiredService<NpgsqlDataSource>();
app.MapHealthEndpoints();
app.Run();

public partial class Program;
