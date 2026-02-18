namespace NoRebootWorker.Services;

public interface IEventLogger
{
    void LogInformation(string message);

    void LogWarning(string message);

    void LogError(string message);
}