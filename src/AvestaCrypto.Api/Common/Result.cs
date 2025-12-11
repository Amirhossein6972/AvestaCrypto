namespace AvestaCrypto.Api.Common;
public class Result<T>
{
    public T Data { get; set; }
    public string? ErrorMessage { get; set; }
    public bool Success { get; set; } = false;
}
