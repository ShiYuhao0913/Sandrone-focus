using System.Windows;

namespace Atelier;

internal partial class MainWindow
{
    private readonly ChatReader chatReader=new();
    private readonly BrowserReader browserReader=new();
    private bool domainEnabled;
    private void ClearReaders(){chatReader.Clear();browserReader.Clear();}
    private Rules? activeChat;
    private bool RecentChat => activeChat?.WatchChats==true && session.Last is {} s &&
        Applications.Conversation(s.Process,s.Title);

    private ActivitySample? ReadActivity()
    {
        if(test||session.Phase!=Phase.Working||protectedDesktop||exiting)return null;
        var sample=Atelier.Foreground.Read(out var handle);
        if(domainEnabled && sample!=null && Applications.Browser(sample.Process))
            sample=sample with {Domain=browserReader.Read(handle,sample.Process,sample.Title,Now)};
        else browserReader.Clear();
        if(activeChat?.WatchChats!=true && sample!=null && Applications.Conversation(sample.Process,sample.Title))
            return null;
        return chatReader.Annotate(sample,handle,Now,activeChat,session.Goal,
            sample!=null && session.HasChatMark(sample));
    }

    private void LoadChat()
    {
        var r=prefs.Rules;
        WatchChats.IsChecked=r.WatchChats;
        ReadChatText.IsChecked=r.ReadChatText;
        ChatSec.Text=r.ChatSeconds.ToString();
        WorkTerms.Text=r.WorkTerms;
    }
    private void ResetWorkTerms(object sender,RoutedEventArgs e)=>WorkTerms.Text=ChatRules.DefaultWorkTerms;

    private void ApplyChat(object sender,RoutedEventArgs e)
    {
        bool watch=WatchChats.IsChecked==true;
        bool text=watch && ReadChatText.IsChecked==true;
        var rules=prefs.Rules;
        bool revokingText=rules.ReadChatText && !text;
        bool invalid=!int.TryParse(ChatSec.Text,out int seconds)||seconds is <2 or >3600;
        if(invalid && watch && !revokingText)
        {
            ChatSec.Focus();ChatSec.SelectAll();Notify("聊天时长可填 2 到 3600 秒的整数。");return;
        }
        // 撤销读取权限优先，不能让无效时长阻止保存关闭操作。
        if(invalid) seconds=rules.ChatSeconds;
        if(session.InProgress && activeChat!=null&& (!watch||!text))
        {
            if(!watch)activeChat.WatchChats=false;
            activeChat.ReadChatText=false;
            chatReader.Clear();
            if(popupFor?.Info.Kind is "chat" or "chatcheck")StopAll();
        }
        rules.WatchChats=watch;rules.ReadChatText=text;
        rules.ChatSeconds=seconds;rules.WorkTerms=WorkTerms.Text.Trim();
        Save();SelectPage(0);
        Notify(!watch?"已关闭聊天监督。":revokingText?(invalid?"已关闭正文读取。时长输入无效，保留原时长。":"已关闭正文读取。"):
            session.InProgress?"新开启的功能和时长调整从下轮生效。":
            text?"自习期间仅在本机分析可见消息。":"已启用聊天计时，不读取聊天正文。");
    }
}
