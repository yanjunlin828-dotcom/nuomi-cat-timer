namespace Nuomi;

internal enum Phase { Focus, Arrive, Ask, Rest, Linger, Leave, Disabled, Paused, Quiet, Asleep }

internal sealed class BreakClock
{
    const int Arrival = 1900, Exit = 600, IdleLimit = 15000;
    long due, snoozeUntil, restContactUntil;
    int minutes, seconds;
    bool asleep;

    public Phase State { get; private set; }
    public long Since { get; private set; }
    public bool RemindersOff { get; private set; }
    // Store the actual interval as well as the remaining time. A snooze or
    // full-screen grace period can be much shorter than the configured interval.
    public long PausedRemainingMs { get; private set; }
    public long PausedDurationMs { get; private set; }
    public bool TimerPaused => PausedRemainingMs > 0;
    public bool CanSnooze => State == Phase.Ask && !RemindersOff && !TimerPaused;

    public BreakClock(long now, int minutes, int seconds, bool remindersOff = false,
        long pausedRemainingMs = 0, long pausedDurationMs = 0)
    {
        this.minutes = minutes;
        this.seconds = seconds;
        RemindersOff = remindersOff;
        if (!remindersOff && pausedRemainingMs > 0 && pausedRemainingMs <= pausedDurationMs
            && (pausedDurationMs == minutes * 60000L || pausedDurationMs <= 300000))
        {
            PausedRemainingMs = pausedRemainingMs;
            PausedDurationMs = pausedDurationMs;
        }
        Reset(now);
    }

    void Go(Phase state, long now, long length)
    {
        State = state;
        Since = now;
        due = now + length;
    }

    void Reset(long now)
    {
        snoozeUntil = 0;
        Go(asleep ? Phase.Asleep : RemindersOff ? Phase.Disabled : TimerPaused ? Phase.Paused : Phase.Focus,
            now, minutes * 60000L);
    }

    // Turning reminders off discards the current interval, including any pause.
    public void SetRemindersOff(long now, bool value)
    {
        RemindersOff = value;
        PausedRemainingMs = PausedDurationMs = 0;
        Reset(now);
    }

    public bool ToggleTimer(long now)
    {
        switch (State)
        {
            case Phase.Focus when now < due:
                PausedRemainingMs = due - now;
                PausedDurationMs = due - Since;
                Reset(now);
                break;
            case Phase.Paused:
                Go(Phase.Focus, now - (PausedDurationMs - PausedRemainingMs), PausedDurationMs);
                PausedRemainingMs = PausedDurationMs = 0;
                break;
            case Phase.Disabled:
                SetRemindersOff(now, false);
                break;
            default:
                return false;
        }
        return true;
    }

    public void Sleep(long now, bool value)
    {
        asleep = value;
        Reset(now);
    }

    public void Configure(long now, int interval, int length)
    {
        seconds = length;
        if (minutes == interval)
            return;
        minutes = interval;
        if (TimerPaused)
            PausedRemainingMs = PausedDurationMs = minutes * 60000L;
        if (State is Phase.Focus or Phase.Quiet)
            Reset(now);
    }

    public void Now(long now)
    {
        if (State is Phase.Focus or Phase.Disabled or Phase.Paused or Phase.Quiet)
            Go(Phase.Arrive, now, Arrival);
    }

    public void Later(long now)
    {
        if (!CanSnooze)
            return;
        snoozeUntil = now + 300000;
        Go(Phase.Leave, now, Exit);
    }

    public void Begin(long now)
    {
        if (State != Phase.Ask)
            return;
        restContactUntil = 0;
        Go(Phase.Rest, now, seconds * 1000L);
    }

    public void Finish(long now)
    {
        if (State is Phase.Ask or Phase.Rest or Phase.Linger)
            Go(Phase.Leave, now, Exit);
    }

    // A touch renews the idle timeout without restarting the animation or rest timer.
    public void Interact(long now)
    {
        if (State is Phase.Ask or Phase.Linger)
            due = now + IdleLimit;
        else if (State == Phase.Rest)
            restContactUntil = now + IdleLimit;
    }

    public double Progress(long now) => State == Phase.Paused
        ? (double)(PausedDurationMs - PausedRemainingMs) / PausedDurationMs
        : due <= Since ? 0 : System.Math.Clamp((double)(now - Since) / (due - Since), 0, 1);

    public int SecondsLeft(long now)
    {
        long remaining = State == Phase.Paused ? PausedRemainingMs : System.Math.Max(0, due - now);
        return (int)((remaining + 999) / 1000);
    }

    public void Tick(long now, bool busy, bool touching = false)
    {
        if (touching)
            Interact(now);
        if (now < due)
            return;
        switch (State)
        {
            case Phase.Focus:
                if (busy) Go(Phase.Quiet, now, 0);
                else Now(now);
                break;
            case Phase.Quiet:
                if (!busy) Go(Phase.Focus, now, 60000);
                break;
            case Phase.Arrive:
                Go(Phase.Ask, now, IdleLimit);
                break;
            case Phase.Ask:
            case Phase.Linger:
                Finish(now);
                break;
            case Phase.Rest:
                if (restContactUntil > now) Go(Phase.Linger, now, restContactUntil - now);
                else Finish(now);
                break;
            case Phase.Leave:
                if (snoozeUntil == 0)
                    Reset(now);
                else
                {
                    Go(Phase.Focus, now, System.Math.Max(0, snoozeUntil - now));
                    snoozeUntil = 0;
                }
                break;
        }
    }
}
