// ChatView.cs - which chats the box shows in the Tabs layout.

namespace KyStreamerChat.Features.ChatBox.Domain;

/// <summary>Which chats the box shows in the Tabs layout (chosen in the F6 menu only).</summary>
internal enum ChatView
{
    AllChats,
    GameChatOnly,
    StreamerChatOnly
}
