//Bc.Ing.Ján Belák BA(Hons) © 2026
using System.Net.Http.Json;
using RESTChat.Models;

namespace RESTChat.Services;

public sealed class RestChatClientService : IAsyncDisposable
{
    private readonly HttpClient _http;

    public event Action<RestChatMessage>? OnMessage;

    private long _lastTimestampReceived = 0;

    private CancellationTokenSource? _cts;
    private Task? _pollTask;

    public RestChatClientService(HttpClient http)
    {
        _http = http;
    }

    public Task ConnectAsync(string user)
    {
        // Prevent multiple polling loops
        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        _pollTask = Task.Run(() => PollLoopAsync(_cts.Token), _cts.Token);
        return Task.CompletedTask;
    }

    private async Task PollLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var msgs = await _http.GetFromJsonAsync<List<RestChatMessage>>(
                    $"api/chat/history?since={_lastTimestampReceived}", ct) ?? new();

                foreach (var m in msgs)
                {
                    // ✅ advance cursor using TimestampReceived (matches server)
                    _lastTimestampReceived = Math.Max(_lastTimestampReceived, m.TimestampReceived);
                    OnMessage?.Invoke(m);
                }
            }
            catch (OperationCanceledException)
            {
                // normal when reconnecting / disposing
            }
            catch
            {
                // optional: add logging
            }

            try { await Task.Delay(500, ct); }
            catch (OperationCanceledException) { }
        }
    }

    public async Task SendAsync(string user, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        var msg = new RestChatMessage
        {
            User = user,
            Text = text,
            TimestampSent = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Kind = "CHAT"
        };

        var resp = await _http.PostAsJsonAsync("api/chat/send", msg);
        resp.EnsureSuccessStatusCode();
    }

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        if (_pollTask != null)
        {
            try { await _pollTask; } catch { /* ignore */ }
        }
        _cts?.Dispose();
    }
}
