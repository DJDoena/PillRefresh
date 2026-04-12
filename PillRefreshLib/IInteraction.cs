namespace DoenaSoft.PillRefresh;

/// <summary>
/// Defines the interface for user interaction operations.
/// </summary>
public interface IInteraction
{
    /// <summary>
    /// Writes a message to the output.
    /// </summary>
    /// <param name="message">The message to write. Can be null.</param>
    void WriteLine(string message = null);

    /// <summary>
    /// Reads a line of input from the user.
    /// </summary>
    /// <returns>The line of text read from the input.</returns>
    string ReadLine();
}