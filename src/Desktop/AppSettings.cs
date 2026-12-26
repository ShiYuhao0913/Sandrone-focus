using System.Windows;
using System.Windows.Controls;

namespace Atelier;

internal partial class MainWindow
{
    private string DescribeLast(ActivitySample sample)
    {
        var name=session.Describe(sample).Name;
        var host=sample.Site;
        return $"{name}  ·  {sample.Process}.exe"+(host.Length>0?"  ·  "+host:"");
    }

    private void LoadApplications()
    {
        var rules=prefs.Rules;
        ReadDomain.IsChecked=rules.ReadBrowserDomain;
        AllowDomains.Text=rules.AllowedSites;
        BlockDomains.Text=rules.BlockedSites;
        AppOverrides.Text=rules.PersonalApps;
        AppSearch.Clear();
        FillApp.IsEnabled=session.Last is {} s && !Applications.Browser(s.Process) &&
            Applications.Find(s.Process)?.Policy!="chat";
        AppsReport.IsEnabled=session.Phase!=Phase.Review;
        FilterApplications(null,null);
    }

    private void FilterApplications(object? sender,TextChangedEventArgs? e)
    {
        if(AppList==null||AppOverrides==null)return;
        var text=AppSearch.Text.Trim();
        if(text.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))text=text[..^4];
        Applications.TryPersonal(AppOverrides.Text,out var overrides,out _);
        var rows=overrides.Values.Concat(Applications.Catalog).Where(x=>
            text.Length==0 || new[]{x.Name,x.Aliases,x.Purpose,x.Label,x.Reason}.Any(
                part=>part.Contains(text,StringComparison.OrdinalIgnoreCase))).ToArray();
        CatalogTitle.Text=text.Length==0?$"应用映射  ·  {Applications.AliasCount} 个进程名":$"找到 {rows.Length} 条规则";
        AppList.ItemsSource=rows;
        if(rows.Length!=0)AppList.ScrollIntoView(rows[0]);
    }

    private void FillRecentApp(object sender,RoutedEventArgs e)
    {
        if(session.Last is not {} sample)return;
        var key=Applications.Key(sample.Process);
        if(Applications.Browser(key) || Applications.Find(key)?.Policy=="chat")
        {Notify("浏览器和聊天客户端请使用各自的规则。");return;}
        var app=session.Describe(sample);
        var policy=app.Policy switch {"work"=>"工作","game" or "leisure"=>"分心","media"=>"视频",_=>"中性"};
        var lines=AppOverrides.Text.Split('\n');
        var existing=lines.FirstOrDefault(line=>Applications.Key(line.Split('|','｜')[0])==key);
        if(existing==null)AppOverrides.AppendText((string.IsNullOrWhiteSpace(AppOverrides.Text)?"":"\n")+
            $"{sample.Process} | {app.Name} | {policy}");
        AppOverrides.Focus();
        AppOverrides.Select(existing!=null?AppOverrides.Text.IndexOf(existing,StringComparison.Ordinal):AppOverrides.Text.LastIndexOf('\n')+1,
            existing?.Length??AppOverrides.Text.Split('\n')[^1].Length);
        AppOverrides.ScrollToEnd();
    }

    private void RestoreDomains(object sender,RoutedEventArgs e)
    {
        AllowDomains.Text=SitePolicy.DefaultAllowed;
        BlockDomains.Text=SitePolicy.DefaultBlocked;
    }

    private bool ReadList(TextBox field,out string normalized)
    {
        normalized="";
        var hosts=new List<string>();
        foreach(var raw in FocusEngine.Split(field.Text))
        {
            var host=SitePolicy.NormalizeHost(raw);
            if(host.Length==0 || raw.IndexOfAny(['/', '?','#','@'])>=0)
            {
                field.Focus();field.Select(field.Text.IndexOf(raw,StringComparison.Ordinal),raw.Length);
                Notify("名单里请只写域名，例如 bilibili.com。不填网址路径或通配符。");
                return false;
            }
            hosts.Add(host);
        }
        normalized=string.Join(", ",hosts.Distinct());
        if(normalized.Length<=field.MaxLength)return true;
        Notify("域名条目过多，请缩短名单。");return false;
    }

    private void ApplyApplications(object sender,RoutedEventArgs e)
    {
        bool enabled=ReadDomain.IsChecked==true;
        var rules=prefs.Rules;
        if(!enabled && (domainEnabled || rules.ReadBrowserDomain))
        {
            domainEnabled=rules.ReadBrowserDomain=false;
            browserReader.Clear();
            Save();
        }
        if(!ReadList(BlockDomains,out var blocked)||!ReadList(AllowDomains,out var allowed))return;
        if(!Applications.TryPersonal(AppOverrides.Text,out _,out var error))
        {AppOverrides.Focus();Notify(error);return;}
        rules.BlockedSites=blocked;
        rules.AllowedSites=allowed;
        rules.ReadBrowserDomain=enabled;
        rules.PersonalApps=AppOverrides.Text.Trim();
        Save();SelectPage(0);
        Notify(session.InProgress?"已保存，下轮应用新规则。关闭域名读取立即生效。":"已保存应用与网站规则。");
    }

    private void OpenReports(object sender,RoutedEventArgs e)
    {
        if(session.Phase==Phase.Review){Notify("请先完成复盘，再给下一轮报备。");return;}
        noticeUntil=0;
        SelectPage(5);
    }

    private void LoadReports()
    {
        var site=session.Last?.Site??"";
        UseRecentSite.IsEnabled=site.Length>0;
        RecentWebsite.Text=site.Length>0?"最近识别 · "+site:"可在开始前报备，也可在自习中追加。";
        PassDuration.SelectedIndex=0;
        PassDomain.Text=site;
        PassPurpose.Clear();
        ReportHint.Text=session.InProgress?"立即生效。暂停和休息不占用报备时间。":"从下次按「开始自习」起计时。只保留域名。";
        DrawPasses();
    }
    private void ChooseBili(object sender,RoutedEventArgs e)=>PassDomain.Text="bilibili.com";
    private void ChooseRecentSite(object sender,RoutedEventArgs e)=>PassDomain.Text=session.Last?.Site??"";

    private void ReportSite(object sender,RoutedEventArgs e)
    {
        if(session.Phase==Phase.Review)return;
        int minutes=PassDuration.SelectedIndex switch {0=>10,1=>25,_=>0};
        string host=SitePolicy.NormalizeHost(PassDomain.Text);
        if(!session.Passes.Add(host,PassPurpose.Text,minutes,session.Elapsed))
        {
            PassDomain.Focus();PassDomain.SelectAll();
            Notify("请填有效的网站域名或链接，也可以点击「填入 B 站」。");
            return;
        }
        if(session.Last is {} sample && SitePolicy.IsMatch(sample.Site,host))
        {
            if(session.LastTriggered is {} last)last.Vote=-1;
            StopAll();
            session.PassesChanged();
        }
        PassDomain.Clear();PassPurpose.Clear();
        DrawPasses();
        Notify("已报备 "+host+(minutes==0?"，到本轮结束。":$"，放行 {minutes} 分钟。"));
    }

    private void DrawPasses()
    {
        var all=session.Passes.Entries;
        var count=all.Count(p=>p.Active(session.Elapsed));
        string label=count>0?$"学习报备 · {count}":"学习报备";
        PlanReport.Content=LiveReport.Content=label;
        PassHeading.Text=session.InProgress?"本轮报备":"待开始的报备";
        PassList.Children.Clear();
        if(all.Count==0)PassList.Children.Add(new TextBlock {Text="暂无报备。报备后可以在这里撤销。",Style=(Style)FindResource("Hint")});
        foreach(var pass in all.Reverse())
        {
            var row=new DockPanel {Margin=new Thickness(0,4,0,0)};
            bool active=pass.Active(session.Elapsed);
            var button=new Button {Content=active?"撤销":"移除",FontSize=13,MinHeight=30,Padding=new Thickness(13,3,13,3)};
            button.Click+=(_,_)=>{
                session.Passes.Remove(pass.Domain);
                if(session.Last is {} recent && SitePolicy.IsMatch(recent.Site,pass.Domain))
                {session.PassesChanged();StopAll();}
                DrawPasses();Notify("已移除这条报备。");
            };
            DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);
            var duration=pass.Minutes==0?"至本轮结束":!active?"已到期":!session.InProgress?$"{pass.Minutes} 分钟":
                $"剩余 {Math.Ceiling((pass.Since+pass.Minutes*60-session.Elapsed)/60)} 分钟";
            row.Children.Add(new TextBlock {Text=pass.Domain+"    ·    "+duration+
                (pass.Purpose.Length>0?"    ·    "+pass.Purpose:""),TextWrapping=TextWrapping.Wrap,
                Margin=new Thickness(0,0,12,0),Foreground=BrushOf(active?"#244768":"#747782")});
            PassList.Children.Add(row);
        }
        nextPassChange=all.Where(p=>p.Minutes>0 && p.Active(session.Elapsed))
            .Select(p=>p.Since+60*(1+Math.Floor((session.Elapsed-p.Since)/60))).DefaultIfEmpty(double.PositiveInfinity).Min();
        activePassCount=count;
    }
    private double nextPassChange;
    private int activePassCount;
    private void UpdatePasses()
    {
        if(!session.InProgress || session.Passes.Entries.Count==0)return;
        if(activePassCount!=session.Passes.Entries.Count(p=>p.Active(session.Elapsed)) ||
            tab==5 && session.Elapsed>=nextPassChange)DrawPasses();
    }

    private void ClearTransientFields()
    {
        PassPurpose.Clear();PassDomain.Clear();PassList.Children.Clear();RecentWebsite.Text="";
        AppSearch.Clear();AppOverrides.Clear();
        PlanReport.Content=LiveReport.Content="学习报备";
    }
}
