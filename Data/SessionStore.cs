namespace minprofil.Data;

using System.Collections.Concurrent;
using System.Security.Cryptography;

// Håller reda på inloggade sessioner i minnet. En token i användarens cookie
// pekar ut vilken användare sessionen tillhör.
public class SessionStore
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private readonly record struct Session(int UserId, DateTimeOffset ExpiresAt);

    private readonly ConcurrentDictionary<string, Session> _sessions = new();

    public string Create(int userId)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _sessions[token] = new Session(userId, DateTimeOffset.UtcNow.Add(Lifetime));
        return token;
    }

    public int? GetUserId(string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        if (!_sessions.TryGetValue(token, out var session))
        {
            return null;
        }

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(token, out _);
            return null;
        }

        return session.UserId;
    }

    public void Invalidate(string? token)
    {
        if (!string.IsNullOrEmpty(token))
        {
            _sessions.TryRemove(token, out _);
        }
    }
}
