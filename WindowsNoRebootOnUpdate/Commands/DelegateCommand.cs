using System;
using System.Windows.Input;

namespace WindowsNoRebootOnUpdate.Services;

// Simple ICommand implementation
internal partial class DelegateCommand(Action execute) : ICommand
{
    private readonly Action _Execute = execute ?? throw new ArgumentNullException(nameof(execute));

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => _Execute();
}