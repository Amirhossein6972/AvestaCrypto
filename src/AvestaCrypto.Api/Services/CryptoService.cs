using AvestaCrypto.Api.Common;
using AvestaCrypto.Api.Models;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace AvestaCrypto.Api.Services;

public class CryptoService : ICryptoService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly CoinMarketCapConfig _cmcConfig;
    private readonly ExchangeRatesApiConfig _exConfig;

    public CryptoService(IHttpClientFactory httpClientFactory, IOptions<CoinMarketCapConfig> cmcOptions, IOptions<ExchangeRatesApiConfig> exOptions)
    {
        _httpClientFactory = httpClientFactory;
        _cmcConfig = cmcOptions.Value;
        _exConfig = exOptions.Value;
    }

    public async Task<CryptoQuoteResponse> GetQuotesAsync(string symbol, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            throw new ArgumentException("symbol is required", nameof(symbol));

        symbol = symbol.Trim().ToUpperInvariant();

        var cryptoCurrencyResponse = await GetCryptoCurrency(symbol, ct);
        if (!cryptoCurrencyResponse.Success)
        {
            throw new Exception(cryptoCurrencyResponse.ErrorMessage);
        }

        var exchangeRatesResponse = await GetExchangeRates(symbol, cryptoCurrencyResponse.Data, ct);
        if (!exchangeRatesResponse.Success)
        {
            throw new Exception(exchangeRatesResponse.ErrorMessage);
        }

        return exchangeRatesResponse.Data;
    }

    private async Task<Result<CryptoQuoteResponse>> GetExchangeRates(string symbol, decimal priceUsd, CancellationToken ct)
    {
        var result = new Result<CryptoQuoteResponse>();
        result.Data = new();
        result.Data.Symbol = symbol;
        result.Data.PriceUSD = priceUsd;

        var exClient = _httpClientFactory.CreateClient("exchangerates");

        // FREE plan allows ONLY: base = EUR
        var exUrl = $"/latest?access_key={_exConfig.AccessKey}";

        var exResp = await exClient.GetAsync(exUrl, ct);
        if (!exResp.IsSuccessStatusCode)
        {
            result.ErrorMessage = await exResp.Content.ReadAsStringAsync(ct);
            return result;
        }

        using var exStream = await exResp.Content.ReadAsStreamAsync(ct);
        using var exDoc = await JsonDocument.ParseAsync(exStream, cancellationToken: ct);

        var rates = exDoc.RootElement.GetProperty("rates");

        // Read EUR→others (default base = EUR)
        decimal eurToUsd = GetRate(rates, "USD");
        decimal eurToBrl = GetRate(rates, "BRL");
        decimal eurToGbp = GetRate(rates, "GBP");
        decimal eurToAud = GetRate(rates, "AUD");

        var priceEur = priceUsd / eurToUsd;

        result.Data.PriceEUR = Math.Round(priceEur, 8);
        result.Data.PriceBRL = Math.Round(priceEur * eurToBrl, 8);
        result.Data.PriceGBP = Math.Round(priceEur * eurToGbp, 8);
        result.Data.PriceAUD = Math.Round(priceEur * eurToAud, 8);
        result.Data.RetrievedAtUtc = DateTime.UtcNow;
        result.Success = true;
        return result;
    }

    private async Task<Result<decimal>> GetCryptoCurrency(string symbol, CancellationToken ct = default)
    {
        var result = new Result<decimal>();
        var cmcClient = _httpClientFactory.CreateClient("coinmarketcap");
        if (!string.IsNullOrEmpty(_cmcConfig.ApiKey))
        {
            if (cmcClient.DefaultRequestHeaders.Contains("X-CMC_PRO_API_KEY") == false)
                cmcClient.DefaultRequestHeaders.Add("X-CMC_PRO_API_KEY", _cmcConfig.ApiKey);
        }

        var cmcResp = await cmcClient.GetAsync($"/v1/cryptocurrency/quotes/latest?symbol={symbol}", ct);
        if (!cmcResp.IsSuccessStatusCode)
        {
            result.ErrorMessage = await cmcResp.Content.ReadAsStringAsync(ct);
            return result;
        }

        using var cmcStream = await cmcResp.Content.ReadAsStreamAsync(ct);
        using var cmcDoc = await JsonDocument.ParseAsync(cmcStream, cancellationToken: ct);

        if (!cmcDoc.RootElement.TryGetProperty("data", out var dataElem) ||
            !dataElem.TryGetProperty(symbol, out var symbolElem))
        {
            result.ErrorMessage = $"Could not find data for symbol '{symbol}'";
            return result;
        }

        result.Data = 0m;

        if (symbolElem.TryGetProperty("quote", out var quoteElem))
            if (quoteElem.TryGetProperty("USD", out var usdObj))
                if (usdObj.TryGetProperty("price", out var priceObj))
                {
                    if (priceObj.ValueKind == JsonValueKind.Null)
                        result.Data = 0;
                    else if (priceObj.TryGetDecimal(out var decValue))
                        result.Data = decValue;
                    else if (priceObj.TryGetDouble(out var dblValue))
                        result.Data = Convert.ToDecimal(dblValue);
                }

        if (result.Data == 0)
        {
            result.ErrorMessage = $"Could not find price for symbol '{symbol}'";
            return result;
        }

        result.Success = true;
        return result;
    }

    private static decimal GetRate(JsonElement ratesElem, string currency)
    {
        if (ratesElem.TryGetProperty(currency, out var cElem))
        {
            if (cElem.TryGetDecimal(out var d)) return d;
            if (cElem.TryGetDouble(out var dd)) return Convert.ToDecimal(dd);
        }
        return 0m;
    }
}
