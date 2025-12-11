using AvestaCrypto.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<CoinMarketCapConfig>(builder.Configuration.GetSection("CoinMarketCap"));
builder.Services.Configure<ExchangeRatesApiConfig>(builder.Configuration.GetSection("ExchangeRatesApi"));

builder.Services.AddHttpClient("coinmarketcap", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["CoinMarketCap:BaseUrl"]);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    // API key will be added in service header (or could be added here)
});

builder.Services.AddHttpClient("exchangerates", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ExchangeRatesApi:BaseUrl"]);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});


builder.Services.AddScoped<ICryptoService, CryptoService>();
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

app.UseAuthorization();

app.MapControllers();

app.Run();
