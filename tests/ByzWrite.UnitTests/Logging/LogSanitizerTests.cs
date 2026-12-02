using ByzWrite.Application.Logging;
using Xunit;

namespace ByzWrite.UnitTests.Logging;

public sealed class LogSanitizerTests
{
    [Theory]
    [InlineData("OpenAI key sk-1234567890abcdef failed", "sk-1234567890abcdef")]
    [InlineData("Gemini key AIzaSyDummyKeyValue12345 rejected", "AIzaSyDummyKeyValue12345")]
    [InlineData("Authorization: Bearer super-secret-jwt-token", "super-secret-jwt-token")]
    [InlineData("api_key=my-secret-value-999", "my-secret-value-999")]
    [InlineData("token: abcdef123456", "abcdef123456")]
    public void Sanitize_redacts_api_keys_and_tokens(string raw, string secret)
    {
        var sanitized = LogSanitizer.Sanitize(raw);

        Assert.DoesNotContain(secret, sanitized, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", sanitized, StringComparison.Ordinal);
    }
}
