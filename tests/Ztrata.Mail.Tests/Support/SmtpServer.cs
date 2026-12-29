using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Ztrata.Mail.Tests;

/// <summary>A mail server on this machine that keeps what it is sent.</summary>
internal sealed class SmtpServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _running;

    public SmtpServer()
    {
        _listener.Start();
        _running = RunAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    /// <summary>Accepts connections but never says anything.</summary>
    public bool IsSilent { get; init; }

    /// <summary>What to respond to a command that starts with the key, instead of accepting it. Null closes the connection.</summary>
    public Dictionary<string, string?> Responses { get; init; } = [];

    /// <summary>Everything that clients sent, apart from the emails themselves.</summary>
    public ConcurrentQueue<string> Commands { get; } = [];

    public ConcurrentQueue<string> Emails { get; } = [];

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        await _running;
        _stop.Dispose();
    }

    private async Task RunAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                using var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                await ServeAsync(client.GetStream());
            }
            catch (IOException)
            {
                // The client hung up.
            }
            catch (Exception exception) when (exception is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }
        }
    }

    private async Task ServeAsync(NetworkStream stream)
    {
        // Latin1 keeps every byte, such as those of a TLS handshake.
        using var reader = new StreamReader(stream, Encoding.Latin1);
        await using var writer = new StreamWriter(stream, Encoding.Latin1) { NewLine = "\r\n", AutoFlush = true };
        if (!IsSilent)
        {
            await writer.WriteLineAsync("220 test");
        }

        while (await reader.ReadLineAsync(_stop.Token) is { } command)
        {
            Commands.Enqueue(command);
            var custom = Responses.Keys.FirstOrDefault(key => command.StartsWith(key, StringComparison.OrdinalIgnoreCase));
            if (custom is not null)
            {
                if (Responses[custom] is not { } response)
                {
                    return;
                }

                await writer.WriteLineAsync(response);
                continue;
            }

            switch (command.Split(' ')[0].ToUpperInvariant())
            {
                case "EHLO":
                    await writer.WriteAsync("250-test\r\n250 AUTH PLAIN\r\n");
                    break;
                case "AUTH":
                    await writer.WriteLineAsync("235 OK");
                    break;
                case "DATA":
                    await writer.WriteLineAsync("354 Go on");
                    var email = new StringBuilder();
                    while (await reader.ReadLineAsync(_stop.Token) is { } line && line != ".")
                    {
                        email.Append(line).Append('\n');
                    }

                    Emails.Enqueue(email.ToString());
                    await writer.WriteLineAsync("250 OK");
                    break;
                case "QUIT":
                    await writer.WriteLineAsync("221 Bye");
                    return;
                default:
                    await writer.WriteLineAsync("250 OK");
                    break;
            }
        }
    }
}
