using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace LearnLuxembourgish.Shared.Services;

public sealed class ReferenceAudioCacheService : IReferenceAudioCacheService
{
    private readonly ConcurrentDictionary<string, byte[]> _cache = new();

    public ValueTask<string> GetCacheKeyAsync(
        string promptIdentifier,
        string referenceText,
        string selectedVoice,
        string audioFormatVersion,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var payload = string.Join(
            "|",
            Normalize(promptIdentifier),
            Normalize(referenceText),
            Normalize(selectedVoice),
            Normalize(audioFormatVersion));
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        var key = Convert.ToHexString(hash);

        return ValueTask.FromResult(key);
    }

    private static string Normalize(string value) => value.Trim();

    public Task<byte[]?> GetAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_cache.TryGetValue(cacheKey, out var audioData) ? audioData.ToArray() : null);
    }

    public Task<bool> TryGetAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_cache.ContainsKey(cacheKey));
    }

    public Task SaveAsync(string cacheKey, byte[] audioData, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _cache[cacheKey] = audioData.ToArray();
        return Task.CompletedTask;
    }
}
