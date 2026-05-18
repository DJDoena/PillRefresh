using DoenaSoft.AbstractionLayer.UI.Contracts;

namespace PillRefreshWpf.Services;

/// <summary>
/// WPF implementation of IInteraction that stores messages and inputs for the ViewModel.
/// </summary>
public class WpfInteraction : IInteraction
{
    private readonly Queue<string> _inputs = new();
    public List<string> Messages { get; } = new();
    public string? LastMessage { get; private set; }

    public void WriteLine(string? message = null)
    {
        if (!string.IsNullOrEmpty(message))
        {
            Messages.Add(message);
            LastMessage = message;
        }
    }

    public string ReadLine()
    {
        if (_inputs.Count > 0)
        {
            return _inputs.Dequeue();
        }
        return string.Empty;
    }

    public void Write(string message)
    {
        // For WPF, we'll just add to messages like WriteLine
        if (!string.IsNullOrEmpty(message))
        {
            Messages.Add(message);
            LastMessage = message;
        }
    }

    public (char key, KeyModifiers modifiers) ReadKey(bool intercept)
    {
        // Not applicable for WPF - return default
        return ('\0', KeyModifiers.None);
    }

    public void QueueInput(string input)
    {
        _inputs.Enqueue(input);
    }

    public void ClearMessages()
    {
        Messages.Clear();
        LastMessage = null;
    }
}
