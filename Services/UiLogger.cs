using Microsoft.Extensions.Logging;

namespace CoolBoxApp.Services
{
    public class UiLogger : IUiLogger
    {
        private readonly ILogger<UiLogger> _logger;
        private readonly IActionsStore _store;

        public UiLogger(ILogger<UiLogger> logger, IActionsStore store)
        {
            _logger = logger;
            _store = store;
        }

        public void Post(string message)
        {

            try
            {
                _store.AppendStatus(message);
            }
            catch
            {
                // Best-effort, don't throw from logger
            }
        }
    }
}