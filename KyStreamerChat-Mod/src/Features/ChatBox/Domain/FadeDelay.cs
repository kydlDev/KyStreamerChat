// FadeDelay.cs - how long the chat box stays visible after the newest message.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>How long the chat box stays visible after the newest message; the number is the seconds.</summary>
internal enum FadeDelay
{
    AlwaysVisible = 0,
    After15Seconds = 15,
    After30Seconds = 30,
    After45Seconds = 45,
    After60Seconds = 60
}
