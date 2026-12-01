using System.Windows.Input;

namespace Pulsar_Pack_Creator;

public sealed class RelayCommand : ICommand
{
    private readonly Action execute;
    private readonly Func<bool> canExecute;

    public RelayCommand(Action execute, Func<bool> canExecute = null)
    {
        this.execute = execute;
        this.canExecute = canExecute;
    }

    public bool CanExecute(object parameter) => canExecute?.Invoke() ?? true;
    public void Execute(object parameter) => execute();
    public event EventHandler CanExecuteChanged;
}

public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> execute;
    private bool running;

    public AsyncRelayCommand(Func<Task> execute) => this.execute = execute;

    public bool CanExecute(object parameter) => !running;

    public async void Execute(object parameter)
    {
        if (running) return;
        running = true;
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        try { await execute(); }
        finally
        {
            running = false;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler CanExecuteChanged;
}