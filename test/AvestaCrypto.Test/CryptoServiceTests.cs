using AvestaCrypto.Api.Models;
using AvestaCrypto.Api.Services;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text;

namespace AvestaCrypto.Test;
public class CryptoServiceTests
{
    [Fact]
    public async Task GetQuotesAsync_ReturnsConvertedPricesCorrectly()
    {
        var mockCmcJson = """
        {
            "data": {
                "BTC": {
                    "quote": {
                        "USD": {
                            "price": 50000.0
                        }
                    }
                }
            }
        }
        """;

        var mockRatesJson = """
        {
            "rates": {
                "USD": 1.10,
                "BRL": 5.30,
                "GBP": 0.85,
                "AUD": 1.60
            }
        }
        """;

        var cmcHandler = new Mock<HttpMessageHandler>();
        cmcHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(mockCmcJson, Encoding.UTF8, "application/json")
            });

        var exHandler = new Mock<HttpMessageHandler>();
        exHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(mockRatesJson, Encoding.UTF8, "application/json")
            });

        // Mock HttpClientFactory
        var mockFactory = new Mock<IHttpClientFactory>();

        mockFactory
            .Setup(x => x.CreateClient("coinmarketcap"))
            .Returns(new HttpClient(cmcHandler.Object)
            {
                BaseAddress = new Uri("https://mock-cmc/")
            });

        mockFactory
            .Setup(x => x.CreateClient("exchangerates"))
            .Returns(new HttpClient(exHandler.Object)
            {
                BaseAddress = new Uri("https://mock-ex/")
            });

        // options
        var cmcOptions = Options.Create(new CoinMarketCapConfig
        {
            ApiKey = "mock"
        });

        var exOptions = Options.Create(new ExchangeRatesApiConfig
        {
            AccessKey = "mock"
        });

        var service = new CryptoService(mockFactory.Object, cmcOptions, exOptions);

        CryptoQuoteResponse result = await service.GetQuotesAsync("BTC");

        Assert.NotNull(result);
        Assert.Equal("BTC", result.Symbol);

        Assert.Equal(50000m, result.PriceUSD);

        var expectedEur = 50000m / 1.10m;
        Assert.Equal(Math.Round(expectedEur, 8), result.PriceEUR);

        var expectedBrl = expectedEur * 5.30m;
        Assert.Equal(Math.Round(expectedBrl, 8), result.PriceBRL);

        var expectedGbp = expectedEur * 0.85m;
        Assert.Equal(Math.Round(expectedGbp, 8), result.PriceGBP);

        var expectedAud = expectedEur * 1.60m;
        Assert.Equal(Math.Round(expectedAud, 8), result.PriceAUD);
    }
}