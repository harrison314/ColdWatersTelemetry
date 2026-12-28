namespace ColdWatersModWebApp.Services;

internal static class KeyExceutor
{
    public static async Task Exceute(string[] commands, ILogger? logger)
    {
        try
        {
            foreach (string cmd in commands)
            {
                await DecodeCommand(cmd).Invoke();
            }
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Exception during executing {Codes}", string.Join("; ", commands));
        }
    }

    private static Func<ValueTask> DecodeCommand(string command)
    {
        string[] chunks = command.Split(':');
        return chunks[0] switch
        {
            "up" => KeyOperation(chunks[1], true),
            "down" => KeyOperation(chunks[1], false),
            "downup" => KeyUpDownOperation(chunks[1]),
            "delay" => DelayOperation(chunks[1]),
            _ => throw new ArgumentException($"Invalid command: '{command}'")
        };
    }

    private static Func<ValueTask> KeyOperation(string code, bool up)
    {
        NativeKeyCode keyCode = Enum.Parse<NativeKeyCode>(code);
        return () =>
        {
            NativeMethods.SendKey(keyCode, up);
            return ValueTask.CompletedTask;
        };
    }

    private static Func<ValueTask> KeyUpDownOperation(string code)
    {
        NativeKeyCode keyCode = Enum.Parse<NativeKeyCode>(code);
        return async () =>
        {
            NativeMethods.SendKey(keyCode, false);
            await Task.Delay(200);
            NativeMethods.SendKey(keyCode, true);
        };
    }

    private static Func<ValueTask> DelayOperation(string ms)
    {
        int delay = int.Parse(ms);
        return async () =>
        {
            await Task.Delay(delay);
        };
    }
}
