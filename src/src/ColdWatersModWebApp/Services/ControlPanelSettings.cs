namespace ColdWatersModWebApp.Services;

public class ControlPanelSettings
{
    public bool Enabled
    {
        get;
        set;
    }

    public string SerialPort
    {
        get;
        set;
    }

    public Dictionary<string, string[]> Bindings
    {
        get;
        set;
    }

    public ControlPanelSettings()
    {
        this.SerialPort = string.Empty;
        this.Bindings = new Dictionary<string, string[]>();
    }
}