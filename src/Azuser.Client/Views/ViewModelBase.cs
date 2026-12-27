using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Azuser.Client.Views;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Notify([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        Notify(propertyName);
        return true;
    }
}

public abstract class BusyViewModel : ViewModelBase
{
    public bool IsBusy { get; private set => Set(ref field, value); }
    public string? Error { get; protected set => Set(ref field, value); }

    protected async Task RunAsync(string failureMessage, Func<Task> action)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        Error = null;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Error = $"{failureMessage} {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
