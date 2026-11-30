using AngularWithASP.Server.Domain;

namespace AngularWithASP.Server.Infrastructure
{
  public class MasterResetState
  {
    private readonly object _lock = new();
    private readonly IServiceScopeFactory _scopeFactory;

    public string Status { get; private set; } = "Idle"; // Idle, Running, Completed, Failed
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public MasterResetState(IServiceScopeFactory scopeFactory)
    {
      _scopeFactory = scopeFactory;
    }

    public bool StartReset()
    {
      lock (_lock)
      {
        if (Status == "Running") return false; // Reset already in progress

        Status = "Running";
        ErrorMessage = null;
        StartedAt = DateTimeOffset.UtcNow;
        CompletedAt = null;
      }

      _ = Task.Run(async () =>
      {
        try
        {
          using var scope = _scopeFactory.CreateScope();
          var context = scope.ServiceProvider.GetRequiredService<StoreContext>();
          var migrator = scope.ServiceProvider.GetRequiredService<CustomMigrator>();
          var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();

          await context.Database.EnsureDeletedAsync();
          await migrator.Execute();
          await seeder.Execute();

          lock (_lock)
          {
            Status = "Completed";
            CompletedAt = DateTimeOffset.UtcNow;
          }
        }
        catch (Exception ex)
        {
          lock (_lock)
          {
            Status = "Failed";
            ErrorMessage = ex.Message;
            CompletedAt = DateTimeOffset.UtcNow;
          }
        }
      });

      return true;
    }

    public object GetStatus()
    {
      lock (_lock)
      {
        return new
        {
          status = Status,
          startedAt = StartedAt,
          completedAt = CompletedAt,
          error = ErrorMessage
        };
      }
    }
  }
}
