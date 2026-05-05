//Bc.Ing.Ján Belák BA(Hons) © 2026
namespace RESTChat.Models;

public sealed class RestChatMessage
{
    public string User { get; set; } = "";
    public string Text { get; set; } = "";
    public string Channel { get; set; } = "";
    public string Kind { get; set; } = "CHAT";
    public long TimestampSent { get; set; }
    public long TimestampReceived { get; set; }
}