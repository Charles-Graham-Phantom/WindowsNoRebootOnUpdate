using System;
using System.Windows.Input;

namespace WindowsNoRebootOnUpdate.Commands;

public partial class RelayCommand(Action execute, Func<bool>? canExecute = null) : ICommand
{
    private readonly Action _Execute = execute ?? throw new ArgumentNullException(nameof(execute));

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;

    public void Execute(object? parameter) => _Execute();

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}