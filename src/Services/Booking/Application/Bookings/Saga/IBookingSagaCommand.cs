namespace EventBooking.Booking.Application.Bookings.Saga;

/// <summary>
/// Command pattern (17-design-patterns.md #9): each saga step is Execute/Undo. Undo is itself
/// idempotent — calling it twice, or calling it when Execute never ran, must be safe.
/// </summary>
public interface IBookingSagaCommand
{
    Task ExecuteAsync(CancellationToken cancellationToken);

    Task UndoAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Invoker: runs commands in order, keeping an auditable history of what actually executed. If a step
/// throws, every already-executed command is undone in reverse order before the exception propagates —
/// genuine compensation for an unexpected failure, not the normal success/failure branching of the saga
/// (which the Facade decides explicitly from each step's result).
/// </summary>
public sealed class BookingCommandInvoker
{
    private readonly List<IBookingSagaCommand> _history = [];

    public async Task RunAsync(IBookingSagaCommand command, CancellationToken cancellationToken)
    {
        try
        {
            await command.ExecuteAsync(cancellationToken);
            _history.Add(command);
        }
        catch
        {
            await CompensateAsync(cancellationToken);
            throw;
        }
    }

    private async Task CompensateAsync(CancellationToken cancellationToken)
    {
        for (var i = _history.Count - 1; i >= 0; i--)
        {
            await _history[i].UndoAsync(cancellationToken);
        }

        _history.Clear();
    }
}
