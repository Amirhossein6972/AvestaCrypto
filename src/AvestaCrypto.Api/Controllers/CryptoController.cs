using AvestaCrypto.Api.Models;
using AvestaCrypto.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AvestaCrypto.Api.Controllers;

[Route("api/Crypto")]
[ApiController]
public class CryptoController(ICryptoService cryptoService, ILogger<CryptoController> logger) : ControllerBase
{
    [HttpGet("{symbol}")]
    [ProducesResponseType(typeof(CryptoQuoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get(string symbol, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(symbol)) return BadRequest("symbol is required");

        try
        {
            var quotes = await cryptoService.GetQuotesAsync(symbol, ct);

            return Ok(quotes);
        }
        catch (Exception ex)
        {
            logger.LogError("Error in get symbol {@symbol}, message: {@massage}", symbol, ex.Message);
            return NotFound(new { message = $"Could not find data for symbol '{symbol}'. {ex.Message}" });
        }
    }
}