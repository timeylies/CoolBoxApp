using CoolBoxApp.Services;
using Microsoft.Extensions.Logging;
using System.IO;
using System.IO.Ports;
using System.Management;
using System.Text;
using System.Threading.Channels;
using System.Windows.Media.Media3D;

namespace CoolBoxApp
{
    public class Commands
    {
        public enum Cmds
        {
            discovery = 0x00,
            disconnect = 0x01,
            acknowledge = 0x02,
            actionUpdate = 0x03,
            vuUpdate = 0x04,
        };

        public byte header = 0xCB;
        public byte endMarker = 0x0A;

        byte[] CRC_8_TABLE =
        {
              0, 94,188,226, 97, 63,221,131,194,156,126, 32,163,253, 31, 65,
            157,195, 33,127,252,162, 64, 30, 95,  1,227,189, 62, 96,130,220,
             35,125,159,193, 66, 28,254,160,225,191, 93,  3,128,222, 60, 98,
            190,224,  2, 92,223,129, 99, 61,124, 34,192,158, 29, 67,161,255,
             70, 24,250,164, 39,121,155,197,132,218, 56,102,229,187, 89,  7,
            219,133,103, 57,186,228,  6, 88, 25, 71,165,251,120, 38,196,154,
            101, 59,217,135,  4, 90,184,230,167,249, 27, 69,198,152,122, 36,
            248,166, 68, 26,153,199, 37,123, 58,100,134,216, 91,  5,231,185,
            140,210, 48,110,237,179, 81, 15, 78, 16,242,172, 47,113,147,205,
             17, 79,173,243,112, 46,204,146,211,141,111, 49,178,236, 14, 80,
            175,241, 19, 77,206,144,114, 44,109, 51,209,143, 12, 82,176,238,
             50,108,142,208, 83, 13,239,177,240,174, 76, 18,145,207, 45,115,
            202,148,118, 40,171,245, 23, 73,  8, 86,180,234,105, 55,213,139,
             87,  9,235,181, 54,104,138,212,149,203, 41,119,244,170, 72, 22,
            233,183, 85, 11,136,214, 52,106, 43,117,151,201, 74, 20,246,168,
            116, 42,200,150, 21, 75,169,247,182,232, 10, 84,215,137,107, 53
        };

        public byte[] DiscoveryCommand()
        {
            byte[] packet = new byte[] { header, (byte)Cmds.discovery, 0x01 };
            byte crc = Calc_CRC_8(packet);
            return new byte[] { header, (byte)Cmds.discovery, 0x01, crc, endMarker };
        }
        public byte[] DisconnectCommand()
        {
            byte[] packet = new byte[] { header, (byte)Cmds.disconnect, 0x01 };
            byte crc = Calc_CRC_8(packet);
            return new byte[] { header, (byte)Cmds.disconnect, 0x01, crc, endMarker };
        }
        public byte[] AcknowledgeCommand(int result)
        {
            byte[] packet = new byte[] { header, (byte)Cmds.acknowledge, (byte)result };
            byte crc = Calc_CRC_8(packet);
            return new byte[] { header, (byte)Cmds.acknowledge, (byte)result, crc, endMarker };
        }

        public byte[] ActionUpdateCommand(string names)
        {
            var start = new byte[] { header, (byte)Cmds.actionUpdate };
            var packet = start.Concat(Encoding.UTF8.GetBytes(names)).ToArray();
            byte crc = Calc_CRC_8(packet);
            return packet.Concat(new byte[] { crc, endMarker }).ToArray();
        }

        public byte[] VuUpdateCommand(byte left, byte right)
        {
            byte[] packet = new byte[] { header, (byte)Cmds.vuUpdate, left, right };
            byte crc = Calc_CRC_8(packet);
            return new byte[] { header, (byte)Cmds.vuUpdate, left, right, crc, endMarker };
        }

        public byte Calc_CRC_8(byte[] DataArray)
        {
            int i;
            byte CRC;

            CRC = 0;

            for (i = 0; i < DataArray.Length; i++)
                CRC = CRC_8_TABLE[CRC ^ DataArray[i]];

            return CRC;
        }
    }

    public class ArduinoHandler : IDisposable
    {
        private readonly SerialPort _serialPort;
        private readonly Commands _commands;
        private readonly VoicemeeterHandler _voicemeeterHandler;
        private readonly IActionsStore _store;
        private readonly Services.ISettingsService _settingsService;
        private readonly object _writeLock = new object();

        private readonly ILogger<ArduinoHandler> _logger;
        private readonly IUiLogger? _ui;

        private volatile bool _isReady = false;
        private volatile bool _isAcknowledged = false;

        private CancellationTokenSource? _cts;
        private volatile bool _disposed;

        public ArduinoHandler(VoicemeeterHandler handler, ILogger<ArduinoHandler> logger, IUiLogger? uiLogger, IActionsStore store, Services.ISettingsService settingsService)
        {
            _commands = new Commands();
            _serialPort = new SerialPort
            {
                BaudRate = 115200
            };
            _voicemeeterHandler = handler;
            _settingsService = settingsService;
            _serialPort.DataReceived += DataReceivedHandler;
            _serialPort.ErrorReceived += SerialPort_ErrorReceived;
            _logger = logger;
            _ui = uiLogger;
            _store = store;
        }

        private void SerialPort_ErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            _ui?.Post("Serial error: " + e.EventType);
            _logger.LogError("Serial error: {EventType}", e.EventType);
        }

        private void Log(string message)
        {
            try { _ui?.Post(message); } catch { }
            _logger.LogInformation("{Message}", message);
        }
        
        void DataReceivedHandler(object sender, SerialDataReceivedEventArgs e)
        {
            if (_disposed) return;

            if (sender is not SerialPort sp) return;

            try
            {
                int toRead = 0;
                try
                {
                    toRead = sp.BytesToRead; //not very good but ok
                }
                catch (ObjectDisposedException) { return; }
                catch (InvalidOperationException) { return; }

                if (toRead <= 0) return;

                var buffer = new byte[toRead];
                int read = 0;
                try
                {
                    read = sp.Read(buffer, 0, buffer.Length);
                }
                catch (TimeoutException) { return; }
                catch (ObjectDisposedException) { return; }
                catch (InvalidOperationException) { return; }
                catch (IOException) { return; }

                if (read <= 0) return;

                _logger.LogDebug("Received: {Bytes}", BitConverter.ToString(buffer));
                if (buffer.Length > 1)
                {
                    processPacket(buffer);
                }
            }
            catch (Exception ex)
            {
                Log("DataReceivedHandler error: " + ex.Message);
                _logger.LogError(ex, "DataReceivedHandler error");
            }
        }
        
       
        private void processPacket(byte[] data)
        {
            try
            {
                if (data == null || data.Length < 4)
                    return;

                if (data[0] == _commands.header && data[data.Length - 1] == _commands.endMarker)
                {
                    byte[] packet = data.Take(data.Length - 2).ToArray();
                    byte crc = _commands.Calc_CRC_8(packet);

                    if (data[data.Length - 2] == crc)
                    {
                        switch (data[1])
                        {
                            case (byte)Commands.Cmds.discovery:
                                if (data.Length >= 3 && data[2] == 0x01)
                                {
                                    _ui?.Post("Arduino Found, sending data...");
                                    _logger.LogInformation("Arduino Responded to discovery");
                                    _isReady = true;
                                    update();
                                    vuPollTask();
                                }
                                break;

                            case (byte)Commands.Cmds.acknowledge:
                                _isAcknowledged = true;
                                break;

                            case (byte)Commands.Cmds.actionUpdate:
                                int btnIndex = data.Length > 2 ? data[2] : -1;
                                _ = HandleActionAsync(btnIndex);
                                break;
                            case (byte)Commands.Cmds.disconnect:
                                _ui?.Post("Arduino Requested Disconnect");
                                _logger.LogInformation("Arduino Requested Disconnected");
                                disconnect();
                                break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                try { _ui?.Post("Serial Parsing Error: " + e.Message); } catch { }
                _logger.LogError(e, "Serial parsing error");
            }
        }

        private async Task HandleActionAsync(int index)
        {
            if (_disposed) return;

            int result = 0;
            try
            {
                result = await _voicemeeterHandler.RunActionAsync(index).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                try { _ui?.Post("RunAction error: " + ex.Message); } catch { }
                _logger.LogError(ex, "RunAction error");
                result = 0;
            }

            try
            {
                var ackPacket = _commands.AcknowledgeCommand(result);
                lock (_writeLock)
                {
                    if (!_disposed && _serialPort.IsOpen)
                        _serialPort.Write(ackPacket, 0, ackPacket.Length);
                }
                _logger.LogDebug("Sent Ack: {Ack}", BitConverter.ToString(ackPacket));
            }
            catch (Exception ex)
            {
                try { _ui?.Post("Failed sending ACK: " + ex.Message); } catch { }
                _logger.LogError(ex, "Failed sending ACK");
            }
        }

        private async void discoveryTask()
        {
            var ct = _cts?.Token ?? CancellationToken.None;

            await Task.Run(async () =>
            {
                while (!_isReady && !_disposed && _serialPort.IsOpen && !ct.IsCancellationRequested)
                {
                    try
                    {
                        var cmd = _commands.DiscoveryCommand();
                        lock (_writeLock)
                        {
                            if (!_disposed && _serialPort.IsOpen)
                                _serialPort.Write(cmd, 0, cmd.Length);
                        }
                        _logger.LogDebug("Sent Discovery: {Cmd}", BitConverter.ToString(cmd));
                        try { _ui?.Post("Sent Discovery..."); } catch { }
                    }
                    catch { }

                    try { await Task.Delay(500, ct); } catch (TaskCanceledException) { break; }
                }
            });
        }

        private async void sendUpdate(string Names)
        {
            _isAcknowledged = false;
            var ct = _cts?.Token ?? CancellationToken.None;

            await Task.Run(async () =>
            {
                while (!_isAcknowledged && !_disposed && _serialPort.IsOpen && !ct.IsCancellationRequested)
                {
                    try
                    {
                        var payload = _commands.ActionUpdateCommand(Names);
                        lock (_writeLock)
                        {
                            if (!_disposed && _serialPort.IsOpen)
                                _serialPort.Write(payload, 0, payload.Length);
                        }
                        _logger.LogDebug("Sent Update: {Payload}", BitConverter.ToString(payload));
                        try { _ui?.Post("Sent Update..."); } catch { }
                    }
                    catch { }

                    try { await Task.Delay(500, ct); } catch (TaskCanceledException) { break; }
                }
            });
        }

        // VU meter ballistics: jump up instantly (attack), fall smoothly over
        // time (release), like a real VU meter, instead of snapping to 0 the
        // instant the raw level does. Tune DecayPerSecond to taste - higher
        // means it falls faster.
        private const float DecayPerSecond = 1.5f;
        private float _decayedMicLeft;
        private float _decayedMicRight;

        // fire-and-forget: no ack, no retry. If a frame is lost, the next one
        // (100ms later) supersedes it, so reliability machinery isn't needed here.
        private async void vuPollTask()
        {
            // checked once per connection rather than on every poll tick; toggling
            // the setting takes effect on the next connect, not mid-session
            var settings = await _settingsService.LoadAsync().ConfigureAwait(false);
            if (!settings.VuMeterEnabled)
            {
                return;
            }

            var ct = _cts?.Token ?? CancellationToken.None;
            _decayedMicLeft = 0f;
            _decayedMicRight = 0f;
            const int pollIntervalMs = 100;

            await Task.Run(async () =>
            {
                while (_isReady && !_disposed && _serialPort.IsOpen && !ct.IsCancellationRequested)
                {
                    try
                    {
                        if (_voicemeeterHandler.TryGetMicLevels(out float left, out float right))
                        {
                            float decayStep = DecayPerSecond * (pollIntervalMs / 1000f);
                            _decayedMicLeft = Math.Max(left, _decayedMicLeft - decayStep);
                            _decayedMicRight = Math.Max(right, _decayedMicRight - decayStep);

                            var payload = _commands.VuUpdateCommand(LevelToByte(_decayedMicLeft), LevelToByte(_decayedMicRight));
                            lock (_writeLock)
                            {
                                if (!_disposed && _serialPort.IsOpen)
                                    _serialPort.Write(payload, 0, payload.Length);
                            }
                        }
                    }
                    catch { }

                    try { await Task.Delay(pollIntervalMs, ct); } catch (TaskCanceledException) { break; }
                }
            });
        }

        private static byte LevelToByte(float linearLevel)
        {
            // GetLevel returns a linear gain where ~1.0 is roughly 0dBFS; clamp and scale to 0-255
            float clamped = Math.Clamp(linearLevel, 0f, 1f);
            return (byte)Math.Round(clamped * 255f);
        }

        public bool toggleConnection()
        {
            if (_serialPort.IsOpen)
            {
                disconnect();
                return false;
            }
            else
            {
                if (!connect())
                {
                    return false;
                }
                return true;
            }
        }

        public bool checkConnection()
        {
            if (_serialPort.IsOpen)
            {
                return false;
            }
            else
            {
                return true;
            }
        }

        public bool connect()
        {
            string? comPort = autodetectArduinoPort();
            if (comPort != null)
            {
                try { _ui?.Post("Connecting..."); _logger.LogInformation("Connecting to {ComPort}...", comPort); } catch { }

                _serialPort.PortName = comPort;
                try
                {
                    _serialPort.DtrEnable = false;
                    _serialPort.Open();
                }
                catch (Exception ex)
                {
                    Log("Failed to open port: " + ex.Message);
                    _logger.LogError(ex, "Failed to open port");
                    return false;
                }

                _cts?.Cancel();
                _cts = new CancellationTokenSource();

                try { _ui?.Post("Connected, starting discovery..."); _logger.LogInformation("Connected, starting discovery..."); } catch { }

                discoveryTask();
                return true;
            }
            else
            {
                return false;
            }
        }

        public bool disconnect()
        {
            try
            {
                lock (_writeLock)
                {
                    if (_serialPort.IsOpen)
                    {
                        try { _serialPort.Write(_commands.DisconnectCommand(), 0, _commands.DisconnectCommand().Length); } catch { }
                        try { _serialPort.Close(); } catch { }
                    }
                }

                try { _ui?.Post("Disconnected"); _logger.LogInformation("Disconnected from Arduino"); } catch { }
                _cts?.Cancel();
                _isReady = false;
                return true;
            }
            catch (Exception ex)
            {
                Log("disconnect error: " + ex.Message);
                _logger.LogError(ex, "disconnect error");
                return false;
            }
        }

        public void update()
        {
            if (!_isReady || _disposed)
                return;

            try
            {
                var shortNames = _store.Entries.Select(a => a.ShortName).ToList();

                var namesStr = string.Join(";", shortNames);
                if (namesStr.Length > 0)
                    namesStr += ";";
                else
                    namesStr = ";";

                _logger.LogDebug("Sent Names: {Names}", namesStr);
                sendUpdate(namesStr);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "update error");
            }
        }

        public string? autodetectArduinoPort()
        {
            ManagementScope connectionScope = new ManagementScope();
            SelectQuery serialQuery = new SelectQuery("SELECT * FROM Win32_SerialPort");
            ManagementObjectSearcher searcher = new ManagementObjectSearcher(connectionScope, serialQuery);

            try
            {
                foreach (ManagementObject item in searcher.Get())
                {
                    if (item["Description"] != null)
                    {
                        string? desc = item["Description"].ToString();

                        if (desc != null && desc.Contains("Arduino"))
                        {
                            try { _ui?.Post("Found Arduino at: " + item["DeviceID"].ToString()); } catch { }
                            return item["DeviceID"].ToString();
                        }
                    }
                }
            }
            catch (ManagementException e)
            {
                _logger.LogError(e, "autodetectArduinoPort error");
            }
            return null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            try
            {
                try { _cts?.Cancel(); } catch { }

                try { _serialPort.DataReceived -= DataReceivedHandler; } catch { }
                try { _serialPort.ErrorReceived -= SerialPort_ErrorReceived; } catch { }

                lock (_writeLock)
                {
                    try
                    {
                        if (_serialPort.IsOpen)
                        {
                            try
                            {
                                var disc = _commands.DisconnectCommand();
                                _serialPort.Write(disc, 0, disc.Length);
                            }
                            catch { }
                            try { _serialPort.Close(); } catch { }
                        }
                    }
                    catch { }

                    try { _serialPort.Dispose(); } catch { }
                }
            }
            catch (Exception ex)
            {
                try { Log("Dispose error: " + ex.Message); } catch { }
                _logger.LogError(ex, "Dispose error");
            }
        }
    }
}