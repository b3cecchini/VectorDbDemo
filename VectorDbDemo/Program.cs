using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using VectorDbDemo.Data;
using VectorDbDemo.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<VectorDbContext>(opt =>
    opt.UseNpgsql(
        builder.Configuration.GetConnectionString("Postgres"),
        o => o.UseVector()   // enables pgvector support on the EF side
    )
);

builder.Services.AddHttpClient<IEmbeddingService, EmbeddingService>(client =>
{
    var baseUrl = builder.Configuration["Embedding:BaseUrl"] ?? "http://localhost:11434/";
    client.BaseAddress = new Uri(baseUrl);
});


builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

// Init or migrate database
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VectorDbContext>();
    await db.Database.MigrateAsync();
}

// Adding OpenAPI and Scalar for local testing
app.MapOpenApi();
app.MapScalarApiReference();

app.UseHttpsRedirection();
app.MapControllers();

app.Run();


