using AvestaCrypto.Api.Models;

namespace AvestaCrypto.Api.Services;
public interface ICryptoService
{
    Task<CryptoQuoteResponse> GetQuotesAsync(string symbol, CancellationToken ct = default);
}
