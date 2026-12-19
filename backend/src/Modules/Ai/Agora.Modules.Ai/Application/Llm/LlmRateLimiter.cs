namespace Agora.Modules.Ai.Application.Llm;

public sealed class LlmRateLimiter(TimeProvider timeProvider)
{
    private readonly object _sync = new();
    private DateTimeOffset _windowStart = DateTimeOffset.MinValue;
    private int _requestsInWindow;

    public bool TryAcquire(int maxRequestsPerMinute, out TimeSpan retryAfter)
    {
        if (maxRequestsPerMinute <= 0)
        {
            retryAfter = TimeSpan.Zero;
            return true;
        }

        lock (_sync)
        {
            var now = timeProvider.GetUtcNow();
            if (_windowStart == DateTimeOffset.MinValue || now - _windowStart >= TimeSpan.FromMinutes(1))
            {
                _windowStart = now;
                _requestsInWindow = 0;
            }

            if (_requestsInWindow >= maxRequestsPerMinute)
            {
                retryAfter = TimeSpan.FromMinutes(1) - (now - _windowStart);
                if (retryAfter < TimeSpan.Zero)
                {
                    retryAfter = TimeSpan.Zero;
                }

                return false;
            }

            _requestsInWindow++;
            retryAfter = TimeSpan.Zero;
            return true;
        }
    }
}
