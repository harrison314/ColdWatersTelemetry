using ColdWatersModWebApp.Worker;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.IO.Ports;
using System.Text;

namespace ColdWatersModWebApp.Services;

public sealed class ControlPanelHub : IDisposable, IEventConsumer
{
    private SerialPort? serialPort;
    private readonly IOptions<ControlPanelSettings> controlPanelSettings;
    private readonly ILogger<UpdateWorker> logger;
    private StringBuilder inputBuffer;

    public Action<int, bool>? OnBtnChange
    {
        get;
        set;
    }

    public ControlPanelHub(IOptions<ControlPanelSettings> controlPanelSettings,
        ILogger<UpdateWorker> logger)
    {
        this.controlPanelSettings = controlPanelSettings;
        this.logger = logger;
        this.inputBuffer = new StringBuilder();
    }

    public void Start()
    {
        this.serialPort = new SerialPort(this.controlPanelSettings.Value.SerialPort, 19200, Parity.None, 8, StopBits.One);
        this.serialPort.Handshake = Handshake.None;
        this.serialPort.Open();

        this.serialPort.DataReceived += this.SerialPort_DataReceived;
    }
    public ValueTask Process(ColdWatersTelemetryMessage message, CancellationToken cancellationToken)
    {
        return message switch
        {
            SpeedChangedMessage speed => this.SetDisplayValue(0, speed.Value),
            DepthChangedMessage depth => this.SetDisplayValue(1, depth.Value),
            IceWarnedMessage ice => this.SetLedState(0, ice.Value),
            MineWarnedMessage mine => this.SetLedState(1, mine.Value),
            DepthUnderKeelWarnedMessage depthWarn => this.SetLedState(2, depthWarn.Value),
            SonarPingMessage ping => this.LedBlick(3),
            _ => ValueTask.CompletedTask
        };
    }

    public void Dispose()
    {
        SerialPort? lsp = this.serialPort;
        this.serialPort = null;
        if (lsp != null)
        {
            lsp.Dispose();
        }
    }

    public ValueTask ClearState()
    {
        this.SendCommand("CLS");
        return ValueTask.CompletedTask;
    }

    public ValueTask SetLedState(int ledNumber, bool state)
    {
        if (ledNumber < 0 || ledNumber > 7) throw new ArgumentOutOfRangeException(nameof(ledNumber));

        if (state)
        {
            this.SendCommand($"SLS,{ledNumber},1");
        }
        else
        {
            this.SendCommand($"SLS,{ledNumber},0");
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask SetDisplayBrightness(int value)
    {
        if (value < 1 || value > 9) throw new ArgumentOutOfRangeException(nameof(value));

        this.SendCommand($"SDB,{value}");
        return ValueTask.CompletedTask;
    }

    public ValueTask SetDisplayValue(int displayNumber, int value)
    {
        if (displayNumber < 0 || displayNumber > 1) throw new ArgumentOutOfRangeException(nameof(displayNumber));

        int sign = value < 0 ? 1 : 0;
        value = Math.Abs(value);

        this.SendCommand($"SDV,{displayNumber},{sign},{value}");
        return ValueTask.CompletedTask;
    }

    public ValueTask SetDisplayValue(int displayNumber, int value, int mandesa)
    {
        if (displayNumber < 0 || displayNumber > 1) throw new ArgumentOutOfRangeException(nameof(displayNumber));
        if (mandesa < 0 || mandesa > 9) throw new ArgumentOutOfRangeException(nameof(mandesa));

        int sign = value < 0 ? 1 : 0;
        value = Math.Abs(value);

        this.SendCommand($"SDV,{displayNumber},{sign},{value},{mandesa}");

        return ValueTask.CompletedTask;
    }

    public ValueTask SetDisplayValue(int displayNumber, double valueF)
    {
        if (displayNumber < 0 || displayNumber > 1) throw new ArgumentOutOfRangeException(nameof(displayNumber));

        int sign = valueF < 0.0f ? 1 : 0;
        valueF = Math.Abs(valueF);
        int iValue = (int)valueF;
        int mandesa = (int)((valueF - iValue) * 10.0f);

        this.SendCommand($"SDV,{displayNumber},{sign},{iValue},{mandesa}");

        return ValueTask.CompletedTask;
    }

    private void SendCommand(string cmd)
    {
        System.Diagnostics.Debug.Assert(this.serialPort != null);

        byte[] cmdBytes = Encoding.ASCII.GetBytes(cmd); //TODO: optimalize
        int acc = 0;
        for (int i = 0; i < cmdBytes.Length; i++)
        {
            acc = acc ^ cmdBytes[i];
        }

        this.serialPort.Write($"{cmd}*{acc:X2}\n");
    }

    private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        SerialPort sp = (SerialPort)sender;
        string data = sp.ReadExisting();
        foreach (char c in data)
        {
            if (c == '\n')
            {
                this.ProcessCommand(this.inputBuffer.ToString().Trim());
                this.inputBuffer.Clear();
            }
            else
            {
                this.inputBuffer.Append(c);
            }
        }
    }

    private void ProcessCommand(string command)
    {
        this.logger.LogDebug("Incoming CMD: {Command}", command); //TODO:

        ReadOnlySpan<char> cmd = this.VerifyCommand(command);
        if (cmd.IsEmpty)
        {
            return;
        }

        if (cmd[..3].SequenceEqual("BCE"))
        {
            Span<Range> parameters = stackalloc Range[3];
            cmd.Split(parameters, ',');

            if (!int.TryParse(cmd[parameters[1]], null, out int buttonNumber))
            {
                this.logger.LogDebug("Can not read parameter in BCE command.");
                return;
            }

            if (!int.TryParse(cmd[parameters[2]], null, out int state))
            {
                this.logger.LogDebug("Can not read parameter in BCE command.");
                return;
            }

            this.OnBtnChange?.Invoke(buttonNumber, state == 1);
        }
        else if (cmd[..3].SequenceEqual("SER"))
        {
            Span<Range> parameters = stackalloc Range[2];
            cmd.Split(parameters, ',');

            if (!int.TryParse(cmd[parameters[1]], null, out int errorCode))
            {
                this.logger.LogDebug("Can not read parameter in SER command.");
                return;
            }

            this.logger.LogError("Control send error code {ErrorCode}", (ControlErrorCode)errorCode);
        }
        else
        {

        }
    }

    private ReadOnlySpan<char> VerifyCommand(ReadOnlySpan<char> cmd)
    {
        if (!cmd.Contains('*'))
        {

            this.logger.LogDebug("Missing *");
            return ReadOnlySpan<char>.Empty;
        }

        Span<Range> chunks = stackalloc Range[2];
        cmd.Split(chunks, '*');

        byte[] cmdBytes = Encoding.ASCII.GetBytes(cmd[chunks[0]].ToString()); //TODO: optimalize
        int acc = 0;
        for (int i = 0; i < cmdBytes.Length; i++)
        {
            acc = acc ^ cmdBytes[i];
        }

        if (!int.TryParse(cmd[chunks[1]], System.Globalization.NumberStyles.HexNumber, null, out int checksum))
        {
            this.logger.LogDebug("Invalid checksum format.");
            return ReadOnlySpan<char>.Empty;
        }

        if (acc != checksum)
        {
            this.logger.LogDebug("Invalid checksum.");
            return ReadOnlySpan<char>.Empty;
        }

        return cmd[chunks[0]];
    }

    private ValueTask LedBlick(int ledNumber)
    {
        _ = this.LedBlickAsync(ledNumber);
        return ValueTask.CompletedTask;
    }

    private async ValueTask LedBlickAsync(int ledNumber)
    {
        await Task.Yield();
        await this.SetLedState(ledNumber, true);
        await Task.Delay(750);
        await this.SetLedState(ledNumber, false);
    }
}
