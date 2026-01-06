namespace CoolBoxApp.Services
{
    public interface IUiLogger
    {
        /// <summary>
        /// Post a short text message to the UI status area. This method is thread-safe.
        /// </summary>
        void Post(string message);
    }
}