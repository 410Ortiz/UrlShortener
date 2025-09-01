using Microsoft.EntityFrameworkCore;
using UrlShortenet.Data;
using UrlShortenet.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase("UrlShortenerDb"));
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder => builder.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});
// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");

app.MapPost("/shorten", async (UrlShortenRequest request, AppDbContext dbContext, HttpContext httpContext) =>
{
    if (!Uri.TryCreate(request.Url, UriKind.Absolute, out _))
    {
        return Results.BadRequest("Url inválida");
    }
    var shortCode = Guid.NewGuid().ToString("N")[..6];
    var urlMapping = new UrlMapping
    {
        LongUrl = request.Url,
        ShortCode = shortCode
    };

    await dbContext.UrlMappings.AddAsync(urlMapping);
    await dbContext.SaveChangesAsync();

    var resultUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/{shortCode}";
    return Results.Ok(new {ShortUrl = resultUrl});
});

app.MapGet("/{shortCode}", async (string shortCode, AppDbContext dbContext) =>
{
    var urlMapping = await dbContext.UrlMappings.FirstOrDefaultAsync(u => u.ShortCode == shortCode);

    if (urlMapping == null)
        return Results.NotFound();

    return Results.Redirect(urlMapping.LongUrl);
});

app.Run();

public record UrlShortenRequest(string Url);