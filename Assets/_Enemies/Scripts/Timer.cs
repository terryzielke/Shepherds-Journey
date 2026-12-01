using System;

public class Timer
{
    // Created for the sake of running enemy behaviors more smoothly.

    // Allows you to view the time remaining for an active timer
    // Checks if a given timer is currently running
    public float TimeRemaining { get; private set; }
    public bool IsRunning { get; private set; }

    /// <summary> 
    /// Begins a new timer.
    /// </summary>
    /// <param name="duration"> The duration of the newly created timer.</param>
    public void Start(float duration)
    {
        TimeRemaining = duration;
        IsRunning = true;
    }

    /// <summary> 
    /// Forcefully stops a timer.
    /// </summary>
    public void Stop()
    {
        IsRunning = false;
    }

    /// <summary> 
    /// Begins a new timer.
    /// </summary>
    /// <param name="duration"> The duration of the newly created timer.</param>
    public void Tick(float deltaTime)
    {
        if (!IsRunning) return;

        // Ticks timer down, must run in an Update() function to work
        // (there might be a better way but for now this works)
        TimeRemaining -= deltaTime;

        if (TimeRemaining <= 0f)
        {
            TimeRemaining = 0f;
            IsRunning = false;
        }
    }
}
