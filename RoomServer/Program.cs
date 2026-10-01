using RoomServer;

if (!TryParse(args, out RoomServerOptions options))
{
    Console.Error.WriteLine("usage: RoomServer [--port N] [--rooms N] [--punch N]");
    return 2;
}

using var server = new RoomServerHost(options);

if (!server.Start(options.Port))
{
    Console.Error.WriteLine($"could not bind udp port {options.Port}");
    return 1;
}

Console.WriteLine($"room server listening on udp {server.Port}");
Console.WriteLine($"  directory: up to {options.RoomCapacity} rooms, {options.RoomTtl.TotalSeconds:0}s lease");
Console.WriteLine($"  punch:     up to {options.PunchCapacity} tokens, {options.PunchTtl.TotalMinutes:0}min lease");
Console.WriteLine("press ctrl+c to stop");

using var stopping = new CancellationTokenSource();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    stopping.Cancel();
};

while (!stopping.IsCancellationRequested)
{
    server.Poll();
    Thread.Sleep(5);
}

Console.WriteLine("stopped");
return 0;

static bool TryParse(string[] args, out RoomServerOptions options)
{
    options = new RoomServerOptions();

    for (int i = 0; i < args.Length; i += 2)
    {
        if (i + 1 >= args.Length) return false;
        if (!int.TryParse(args[i + 1], out int value) || value < 0) return false;

        switch (args[i])
        {
            case "--port":
                options = options with { Port = value };
                break;

            // 0 is a valid port (bind an ephemeral one) but not a valid table size.
            case "--rooms" when value >= 1:
                options = options with { RoomCapacity = value };
                break;

            case "--punch" when value >= 1:
                options = options with { PunchCapacity = value };
                break;

            default:
                return false;
        }
    }

    return true;
}
