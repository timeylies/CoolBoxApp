using AtgDev.Voicemeeter;
using AtgDev.Voicemeeter.Utils;
using CoolBoxApp.Services;
using Microsoft.Extensions.Logging;

namespace CoolBoxApp
{
    public class VoicemeeterHandler : IDisposable
    {
        private RemoteApiWrapper? _vmrApi;
        private bool _initialized;
        private readonly ILogger<VoicemeeterHandler> _logger;
        private readonly IUiLogger? _ui;
        private readonly IActionsStore _store;

        public VoicemeeterHandler(ILogger<VoicemeeterHandler> logger, IUiLogger? uiLogger, IActionsStore store)
        {
            _logger = logger;
            _ui = uiLogger;
            _store = store;
        }
        public async Task InitializeAsync()
        {
            if (_initialized) return;

            try
            {
                var dllPath = PathHelper.GetDllPath();
                _vmrApi = new RemoteApiWrapper(dllPath);

                await Task.Run(() =>
                {
                    _vmrApi!.Login();
                }).ConfigureAwait(false);

                _ui?.Post("Voicemeeter API initialized");
                _logger.LogInformation("Voicemeeter API initialized");

                int vmType = 0;
                int status = await Task.Run(() => _vmrApi!.GetVoicemeeterType(out vmType)).ConfigureAwait(false);
                if (status != 0)
                {
                    _ui?.Post("Voicemeeter isn't running?");
                    _logger.LogInformation("GetVoicemeeterType status not 0: Voicemeeter isn't running?");
                }

                _initialized = true;
            }
            catch (Exception ex)
            {
                _ui?.Post("Voicemeeter init error: " + ex.Message);
                _logger.LogError(ex, "Voicemeeter init error");
                throw;
            }
        }

        public async Task ShutdownAsync()
        {
            if (!_initialized) return;

            try
            {
                if (_vmrApi != null)
                {
                    await Task.Run(() => _vmrApi.Logout()).ConfigureAwait(false);
                    _ui?.Post("Voicemeeter API closed");
                    _logger.LogInformation("Voicemeeter API closed");
                }
            }
            catch (Exception ex)
            {
                _ui?.Post("Voicemeeter shutdown error: " + ex.Message);
                _logger.LogError(ex, "Voicemeeter shutdown error");
            }
            finally
            {
                _initialized = false;
                _vmrApi = null;
            }
        }

        public async Task<int> RunActionAsync(int index)
        {
            if (!_initialized || _vmrApi == null)
            {
                _ui?.Post("RunAction warning: Not Initialized");
                _logger.LogWarning("RunAction warning: Not Initialized");
                return 0;
            }

            var entries = _store.Entries;
            if (index < 0 || index >= entries.Count)
            {
                _ui?.Post("Action doesn't exist");
                _logger.LogInformation("Action doesn't exist: index is bigger than or equal to the number of entries");
                return 0;
            }

            var action = entries[index];
            if (action == null)
            {
                _ui?.Post("Action doesn't exist");
                _logger.LogInformation("Action doesn't exist: the action is null");
                return 0;
            }

            try
            {
                int result = await Task.Run(() => _vmrApi.SetParameters(action.ActionToExecute)).ConfigureAwait(false);

                // Log result via UiLogger
                if (result == 0)
                {
                    _ui?.Post("Sent Action: " + action.Name);
                    _logger.LogInformation("Sent Action: {ActionName}", action.Name);
                }
                else
                {
                    _ui?.Post($"SetParameters returned error: {result}");

                    _logger.LogWarning("RunAction result {Result} for action {ActionName}", result, action.Name);
                    if (result == -2)
                    {
                        _ui?.Post("No server: check if voicemeeter running?");
                        _logger.LogWarning("No server: check if voicemeeter running?");
                    }
                }

                return result == 0 ? 1 : 0;
            }
            catch (Exception ex)
            {
                _ui?.Post("RunAction error: " + ex.Message);
                _logger.LogError(ex, "RunAction error");
                return 0;
            }
        }

        public int runAction(int index)
        {
            return Task.Run(() => RunActionAsync(index)).GetAwaiter().GetResult();
        }

        // post-mute input levels (type 2) for Strip[0]; channel indices are global
        // across all strips, so 0/1 only correspond to Strip[0] L/R if Strip[0] is the
        // first strip and is configured as a stereo (2-channel) input in Voicemeeter.
        // If your mic input is mono, channel 1 will read silence/garbage - adjust if so.
        private const int VuLevelType = 2;
        private const int MicChannelLeft = 0;
        private const int MicChannelRight = 1;

        public bool TryGetMicLevels(out float left, out float right)
        {
            left = 0f;
            right = 0f;
            if (!_initialized || _vmrApi == null) return false;

            try
            {
                int statusL = _vmrApi.GetLevel(VuLevelType, MicChannelLeft, out left);
                int statusR = _vmrApi.GetLevel(VuLevelType, MicChannelRight, out right);
                return statusL == 0 && statusR == 0;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "TryGetMicLevels error");
                return false;
            }
        }

        public void Dispose()
        {
            try
            {
                if (_vmrApi != null)
                {
                    try { _vmrApi.Logout(); } catch { }
                    _vmrApi = null;
                }
            }
            catch { }
            _initialized = false;
        }
    }
}