// ConnectionState.cs - how far a chat connection is.

namespace KyStreamerChat.Features.Twitch.Infrastructure;

/// <summary>How far a chat connection is.</summary>
internal enum ConnectionState
{
    Closed,
    Opening,
    Open,
    Failed
}
