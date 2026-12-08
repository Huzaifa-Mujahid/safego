namespace SafeGo.Api.Services;

/// <summary>
/// Thrown when a journey id does not exist. Program.cs turns it into a 404.
/// </summary>
public class JourneyNotFoundException : Exception
{
    public JourneyNotFoundException(string journeyId)
        : base($"Journey '{journeyId}' not found.")
    {
    }
}
