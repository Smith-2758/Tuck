namespace DesktopOrganizer.Shared.Configuration;

public sealed class ConfigStoreException : Exception
{
    public ConfigStoreException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
