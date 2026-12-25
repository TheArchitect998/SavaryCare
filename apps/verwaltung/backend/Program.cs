using Savary.Health;
using Savary.Verwaltung.Authentication;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDatabaseHealth();
builder.Services.AddVerwaltungAuthentication(builder.Configuration, builder.Environment);
var app = builder.Build();
app.Services.GetRequiredService<NpgsqlDataSource>();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthEndpoints();
app.MapVerwaltungAuthenticationEndpoints();
app.Run();

public partial class Program;
