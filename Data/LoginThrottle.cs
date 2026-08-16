namespace minprofil.Data;

using System.Collections.Concurrent;

// Enkelt skydd mot upprepade inloggningsförsök. Räknar misslyckade försök per
// användarnamn och låser kontot en stund när gränsen passeras. Håller allt i
// minnet, i samma stil som SessionStore.
public class LoginThrottle
{
    private const int MaxAttempts = 5;
    private static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(15);

    private sealed class Attempts
    {
        public int Count;
        public DateTimeOffset? LockedUntil;
    }

    private readonly ConcurrentDictionary<string, Attempts> _byUser =
        new(StringComparer.OrdinalIgnoreCase);

    public bool IsLocked(string? username)
    {
        if (string.IsNullOrEmpty(username))
        {
            return false;
        }

        return _byUser.TryGetValue(username, out var attempts)
            && attempts.LockedUntil is { } until
            && until > DateTimeOffset.UtcNow;
    }

    public void RegisterFailure(string? username)
    {
        if (string.IsNullOrEmpty(username))
        {
            return;
        }

        var attempts = _byUser.GetOrAdd(username, _ => new Attempts());
        lock (attempts)
        {
            attempts.Count++;
            if (attempts.Count >= MaxAttempts)
            {
                attempts.LockedUntil = DateTimeOffset.UtcNow.Add(LockoutTime);
            }
        }
    }

    public void RegisterSuccess(string? username)
    {
        if (!string.IsNullOrEmpty(username))
        {
            _byUser.TryRemove(username, out _);
        }
    }
}
