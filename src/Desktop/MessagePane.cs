using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;

namespace Atelier;

/// <summary>Opt-in local hint. No retained UIA elements, conversation identities or message text.</summary>
internal static class MessagePane
{
    // Exact role tokens only. A conversation list, search result or history view
    // can have a similar name. Ambiguous layouts deliberately produce Unknown.
    private static readonly HashSet<string> Panes = new(StringComparer.OrdinalIgnoreCase)
    {
        "mmui::ChatMessageListView", "mmui::ChatBubbleListView", "ChatMessageList",
        "ChatMessageListView", "chat_message_list", "chat-message-list", "chat_msg_list",
        "message-list", "message_list", "MessageList", "message-list-body", "im-message-list"
    };

    private static readonly HashSet<string> Bodies = new(StringComparer.OrdinalIgnoreCase)
    {
        "mmui::ChatTextItemView", "ChatMessageText", "ChatTextItemView", "MessageText",
        "chat-message-text", "message-text", "message_text", "message-content-text", "text-message-content"
    };

    private static readonly string[] Excluded =
    [
        "history", "search", "notification", "notify", "contact", "sessionlist", "session-list",
        "conversationlist", "conversation-list", "draft", "input", "composer", "editor", "password",
        "preview", "roster", "suggest", "sidebar", "toast", "历史", "搜索", "草稿", "通知", "通讯录"
    ];

    internal static bool Blocked(string id, string cls) => Excluded.Any(word =>
        id.Contains(word, StringComparison.OrdinalIgnoreCase) || cls.Contains(word, StringComparison.OrdinalIgnoreCase));
    internal static bool IsPane(string id, string cls) => !Blocked(id, cls) && (Panes.Contains(id) || Panes.Contains(cls));
    internal static bool IsBody(string id, string cls) => !Blocked(id, cls) && (Bodies.Contains(id) || Bodies.Contains(cls));

    internal static ChatHint Inspect(nint foregroundHandle, string goal, string workTerms, CancellationToken cancellation)
    {
        try
        {
            if (foregroundHandle == 0 || cancellation.IsCancellationRequested ||
                GetForegroundWindow() != foregroundHandle ||
                GetWindowThreadProcessId(foregroundHandle, out uint pid) == 0 || pid == 0 || pid > int.MaxValue)
                return ChatHint.Unknown;
            using var owner = Process.GetProcessById((int)pid);
            if (!ChatRules.IsClient(owner.ProcessName)) return ChatHint.Unknown;
            long deadline = Environment.TickCount64 + 1500;
            bool Active() => !cancellation.IsCancellationRequested && Environment.TickCount64 < deadline &&
                GetForegroundWindow() == foregroundHandle && IsWindowVisible(foregroundHandle) &&
                !IsIconic(foregroundHandle) && GetWindowThreadProcessId(foregroundHandle, out var now) != 0 && now == pid;
            if (!Active()) return ChatHint.Unknown;
            var root = AutomationElement.FromHandle(foregroundHandle);
            var window = root.Current.BoundingRectangle;
            if (root.Current.ProcessId != pid || window.IsEmpty || window.Width < 240 || window.Height < 180)
                return ChatHint.Unknown;

            // Hit-test only the middle of the content area. Never enumerate the
            // application's descendants, conversations, contacts or other windows.
            foreach (double y in new[] { .49, .34 })
            {
                if (!Active()) return ChatHint.Unknown;
                var point = new Point(window.Left + window.Width * .67, window.Top + window.Height * y);
                if (!Uncovered(foregroundHandle, point)) continue;
                var pane = Locate(root, point, window, pid, Active);
                if (pane == null) continue;
                if (!Active()) return ChatHint.Unknown;
                if (pane.TryGetCurrentPattern(ScrollPattern.Pattern, out var pattern) &&
                    pattern is ScrollPattern scroll && scroll.Current.VerticallyScrollable &&
                    scroll.Current.VerticalScrollPercent < 99.9) return ChatHint.Unknown;
                var lines = ReadTail(pane, foregroundHandle, pid, Active);
                if (lines.Count == 0 || !Active() || owner.HasExited) return ChatHint.Unknown;
                var result = ChatRules.Analyze(lines, goal, workTerms);
                return Active() ? result : ChatHint.Unknown;
            }
        }
        catch (Exception)
        {
            // UIA providers can disappear, refuse access or fail mid-call.
            // Never log provider exceptions as they can contain private text.
        }
        return ChatHint.Unknown;
    }

    private static AutomationElement? Locate(AutomationElement root, Point point, Rect window,
        uint pid, Func<bool> active)
    {
        var walker = TreeWalker.RawViewWalker;
        AutomationElement? pane = null;
        var node = AutomationElement.FromPoint(point);
        for (int depth = 0; depth < 15 && node != null && active(); depth++)
        {
            var info = node.Current;
            if (info.ProcessId != pid || info.IsPassword || info.ControlType == ControlType.Edit ||
                Blocked(info.AutomationId, info.ClassName)) return null;
            if (Automation.Compare(node, root)) return pane;
            if (pane == null && (info.ControlType == ControlType.List || info.ControlType == ControlType.Group ||
                info.ControlType == ControlType.Pane || info.ControlType == ControlType.Custom))
            {
                Rect area = info.BoundingRectangle;
                if (!info.IsOffscreen && area.Contains(point) && area.Width >= window.Width * .32 &&
                    area.Height >= window.Height * .20 && area.Left + area.Width / 2 >= window.Left + window.Width * .45 &&
                    (IsPane(info.AutomationId, info.ClassName) ||
                     (info.ControlType == ControlType.List && HasMessageLabel(node))))
                    pane = node;
            }
            node = walker.GetParent(node);
        }
        return null; // Did not prove ancestry within the foreground window.
    }

    // A generic list can qualify only by an exact accessibility label AND
    // recognized message text children. No list label is returned to the host.
    private static bool HasMessageLabel(AutomationElement list) =>
        list.FindFirst(TreeScope.Element, new OrCondition(
            new PropertyCondition(AutomationElement.NameProperty, "消息"),
            new PropertyCondition(AutomationElement.NameProperty, "聊天消息"),
            new PropertyCondition(AutomationElement.NameProperty, "Messages"),
            new PropertyCondition(AutomationElement.NameProperty, "Chat messages"))) != null;

    private static List<string> ReadTail(AutomationElement pane, nint hwnd, uint pid, Func<bool> active)
    {
        var walker = TreeWalker.RawViewWalker;
        var viewport = pane.Current.BoundingRectangle;
        List<string> lines = [];
        if (viewport.IsEmpty || !active()) return lines;
        var tail = walker.GetLastChild(pane);
        var row = tail;
        for (int i = 0; row != null && i < 6 && lines.Count < 4 && active(); i++)
        {
            var info = row.Current;
            if (info.ProcessId != pid || info.IsPassword || info.ControlType == ControlType.Edit ||
                Blocked(info.AutomationId, info.ClassName)) return [];
            if (info.IsOffscreen || !viewport.Contains(info.BoundingRectangle)) break;
            var message = row;
            if (!IsBody(info.AutomationId, info.ClassName) &&
                (info.ControlType == ControlType.ListItem || info.ControlType == ControlType.Group ||
                 info.ControlType == ControlType.Custom))
            {
                // At most one wrapper and three direct candidates per message.
                message = walker.GetLastChild(row);
                for (int j = 0; message != null && j < 3 && active(); j++)
                {
                    if (IsBody(message.Current.AutomationId, message.Current.ClassName)) break;
                    message = j < 2 ? walker.GetPreviousSibling(message) : null;
                }
            }
            if (message != null && active())
            {
                var text = message.Current;
                var bounds = text.BoundingRectangle;
                if (text.ProcessId == pid && !text.IsOffscreen && !text.IsPassword &&
                    (text.ControlType == ControlType.Text || text.ControlType == ControlType.ListItem ||
                     text.ControlType == ControlType.Custom || text.ControlType == ControlType.Group) &&
                    IsBody(text.AutomationId, text.ClassName) && !bounds.IsEmpty && bounds.Width > 0 && bounds.Height > 0 &&
                    viewport.Contains(bounds) && Uncovered(hwnd, new Point(bounds.Left + bounds.Width / 2,
                        bounds.Top + bounds.Height / 2)) && active())
                {
                    // Only here is a message's accessible text requested. No value,
                    // clipboard, text pattern, scrolling or navigation action is used.
                    string value = text.Name;
                    if (value.Length > 256 || !active()) return [];
                    if (!string.IsNullOrWhiteSpace(value)) lines.Add(value);
                }
            }
            if (i < 5 && lines.Count < 4 && active()) row = walker.GetPreviousSibling(row);
        }
        // Do not mix samples if a live update changed the tail during inspection.
        return active() && tail != null && walker.GetLastChild(pane) is { } last &&
            Automation.Compare(last, tail) ? lines : [];
    }

    private static bool Uncovered(nint hwnd, Point point) =>
        GetAncestor(WindowFromPoint(new ScreenPoint((int)point.X, (int)point.Y)), 2) == hwnd;

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct ScreenPoint(int X, int Y);

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(ScreenPoint point);
    [DllImport("user32.dll")] private static extern nint GetAncestor(nint hwnd, uint flags);
}
