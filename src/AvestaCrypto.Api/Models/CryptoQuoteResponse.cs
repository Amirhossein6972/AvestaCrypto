namespace AvestaCrypto.Api.Models;
public class CryptoQuoteResponse
{
    public string Symbol { get; set; } = default!;
    public decimal PriceUSD { get; set; }
    public decimal PriceEUR { get; set; }
    public decimal PriceBRL { get; set; }
    public decimal PriceGBP { get; set; }
    public decimal PriceAUD { get; set; }
    public DateTime RetrievedAtUtc { get; set; }
}
