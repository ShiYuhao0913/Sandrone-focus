using Atelier;

// Synthetic selectors only. Invalid handle and pre-cancelled requests return
// before any Win32 or UI Automation calls.
int passed = 0;
void Check(bool ok)
{
    if (!ok) throw new InvalidOperationException("Message selector case " + (passed + 1));
    passed++;
}
Check(MessagePane.Inspect(0, "", "", default) == ChatHint.Unknown);
Check(MessagePane.Inspect(1, "", "", new CancellationToken(true)) == ChatHint.Unknown);
Check(MessagePane.IsPane("chat-message-list", "panel"));
Check(MessagePane.IsPane("", "mmui::ChatMessageListView"));
Check(MessagePane.IsBody("message_text", "element"));
Check(MessagePane.IsBody("", "mmui::ChatTextItemView"));
Check(!MessagePane.IsPane("ConversationList", "mmui::XListView"));
Check(!MessagePane.IsPane("message-list-results", ""));
Check(!MessagePane.IsBody("label", "Text"));
Check(!MessagePane.IsBody("draft", "mmui::ChatTextItemView"));
Check(!MessagePane.IsBody("message-text", "notification"));
foreach (string forbidden in new[]{ "History", "Search", "Contacts", "Draft", "Input", "Composer",
    "Password", "LoginEditor", "Sidebar", "Notification", "SessionList", "历史", "通讯录", "搜索" })
{
    Check(!MessagePane.IsPane("chat-message-list", forbidden));
    Check(!MessagePane.IsBody(forbidden, "mmui::ChatTextItemView"));
}
var wx = new ActivitySample("Weixin","微信",0);
var policy = new Rules();
int calls = 0;
using var began = new ManualResetEventSlim();
using var cancelled = new ManualResetEventSlim();
var reader = new ChatReader((handle,goal,terms,ct) =>
{
    Interlocked.Increment(ref calls);
    began.Set();
    if (ct.WaitHandle.WaitOne(3000)) cancelled.Set();
    return ChatHint.Social;
});
Check(reader.Annotate(wx,1,0,policy,"",false)?.Chat == ChatHint.Unknown);
policy.ReadChatText = true;
reader.Annotate(wx,1,0,policy,"",true);
reader.Annotate(wx with { Process="browser" },2,0,policy,"",false);
reader.Annotate(wx with { Process="Feishu", Title="云文档 - 飞书" },2,0,policy,"",false);
reader.Annotate(wx with { IdleSeconds=200 },1,0,policy,"",false);
Check(calls==0 && !began.IsSet);
Check(reader.Annotate(wx,1,0,policy,"",false)?.Chat == ChatHint.Unknown);
Check(began.Wait(2000));
Check(reader.Annotate(wx,1,.5,policy,"",false)?.Chat == ChatHint.Unknown && calls==1);
policy.ReadChatText = false;
Check(reader.Annotate(wx,1,1,policy,"",false)?.Chat == ChatHint.Unknown);
Check(cancelled.Wait(2000));
Check(reader.Annotate(wx,1,2,policy,"",false)?.Chat == ChatHint.Unknown && calls==1);
Console.WriteLine($"PASS {passed} synthetic selector, permission and cancellation checks");
