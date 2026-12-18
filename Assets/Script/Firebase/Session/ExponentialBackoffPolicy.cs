using System;

public sealed class ExponentialBackoffPolicy
{
    private readonly double _initialSeconds;
    private readonly double _maxSeconds;
    private double _nextSeconds;

    public ExponentialBackoffPolicy(double initialSeconds = 2.0, double maxSeconds = 30.0)
    {
        _initialSeconds = initialSeconds > 0 ? initialSeconds : 2.0;
        _maxSeconds = maxSeconds >= _initialSeconds ? maxSeconds : _initialSeconds;
        _nextSeconds = _initialSeconds;
    }

    public TimeSpan NextDelay()
    {
        var delay = TimeSpan.FromSeconds(_nextSeconds);
        _nextSeconds = Math.Min(_maxSeconds, _nextSeconds * 2.0);
        return delay;
    }

    public void Reset()
    {
        _nextSeconds = _initialSeconds;
    }
}
