using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Atelier;

internal static partial class Verification
{
    // 单独验证本机素材，所有行程和城市均使用测试账本。截图只写入指定的检查目录。
    internal static int RunVisits(string output)
    {
        Directory.CreateDirectory(output);
        var path=Path.Combine(output,"visits.txt");
        try
        {
            var w=new MainWindow(true);
            var result=w.CheckResident(output);
            w.Close();File.WriteAllText(path,result);return 0;
        }
        catch(Exception ex){File.WriteAllText(path,ex.ToString());return 1;}
    }
}

internal partial class MainWindow
{
    internal string CheckResident(string dir)
    {
        if(!test)throw new InvalidOperationException();
        var log=new List<string>();
        void Check(bool value,string name)
        {
            if(!value)throw new InvalidOperationException(name);
            log.Add("PASS "+name);
        }
        void Press(Button button)=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
        void Capture(string name,int width=1100,int height=760)
        {
            var target=(FrameworkElement)Content;
            target.Measure(new Size(width,height));
            target.Arrange(new Rect(0,0,width,height));target.UpdateLayout();
            var source=new RenderTargetBitmap(width*2,height*2,192,192,PixelFormats.Pbgra32);
            source.Render(target);
            var visual=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
            using(var dc=visual.RenderOpen())
            {
                dc.DrawRectangle(Background,null,new Rect(0,0,width,height));
                dc.DrawImage(source,new Rect(0,0,width,height));
            }
            var final=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            final.Render(visual);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(final));
            using var stream=File.Create(Path.Combine(dir,name+".png"));png.Save(stream);
        }
        SelectPage(9);
        var model=ResidentFile.Find(false);
        Check(!city.LoadResident(null),"无 PMX 时可进入巡检模式");
        Press(city.FollowButton);
        var camera=city.FollowCamera;
        Check(city.Following && camera.Resident?.Kind=="camp" && !camera.HasActor,"空城有检修台，缺模型仍可查看活动");
        Press(city.FollowButton);
        if(model!=null)Check(city.LoadResident(model),"本机模型与贴图载入");
        city.RefreshView();
        Check(city.World.HasActor==(model!=null),"城市常驻模型与可用资源一致");
        Capture("entry",820,566);
        Press(city.FollowButton);Capture("camp",820,566);
        Check(camera.HasActor==(model!=null) && city.VisitChoices.Items.Count==2,"开工前可跟随");
        Press(city.FollowButton);
        city.TogglePreview();
        Capture("preview");
        var before=planner.Balance;
        var scene=city.World.ActiveScene;
        var eye=city.World.Eye;
        Press(city.FollowButton);
        var items=city.VisitChoices;
        Check(items.Items.Count>58 && camera.Resident!=null,"竣工预览开放街区及高架");
        void FinishRoute()
        {
            if(city.Rehearsal is {} trip)camera.Step(trip.Duration+5);
        }
        Press(city.JourneyButton);
        var demo=city.Rehearsal!;
        Check(demo.From.Id==4 && demo.From.Kind=="room" && demo.To.Kind=="deck" && SpirePlan.Kind(demo.To.Id)==5,
            "从已建茶会厅出发，目的地为已投产研究院");
        camera.Step(4.6);
        double played=0;
        var routeLog=new List<string>();
        var shots=new HashSet<string>();
        foreach(var part in demo.Paths)
        {
            foreach(var leg in part.Legs)
            {
                string phase=leg.Phase;
                string label=(part.Inside?"室内":"城外")+" "+leg.Title;
                double dt=leg.Seconds*.5;
                if(!part.Inside && leg==part.Legs[0])
                {
                    double at=Math.Min(dt*.5,.39);
                    camera.Step(at);
                    Check(camera.AtDoorway,"门槛处按身高对齐室内和室外两个模型");
                    Capture("portal");
                    camera.Step(dt-at);
                }
                else camera.Step(dt);
                played+=dt;
                var actual=camera.CurrentSpot;
                routeLog.Add($"{played:F2}  {label}  {actual.Feet.X:F3}, {actual.Feet.Y:F3}, {actual.Feet.Z:F3}");
                if(camera.CurrentStep?.Leg!=leg || (actual.Feet-leg.Sample(.5).Feet).Length>.0001)
                    throw new InvalidOperationException("画面与行程不同步 "+label);
                string? name=phase switch
                {
                    "walk" when part.Inside && leg.Title.Contains("轿厢")=>"threshold",
                    "walk" when part.Inside && leg.Title.Contains("正门")=>"doorway",
                    "walk" when part.Inside=>"hall",
                    "lift" when part.Inside=>"elevator",
                    "walk" when leg.Title.Contains("码头")=>"porch",
                    "walk"=>"station",
                    "train"=>"train",
                    "board" when leg.Walking=>shots.Contains("board")?"exit":"board",
                    "lift"=>"ascend",
                    _=>null
                };
                if(name!=null && shots.Add(name))Capture(name);
                if(phase=="train")
                {
                    var eyeAtRest=camera.Eye;
                    camera.PauseMotion();camera.Step(9);city.Tick();
                    Check(camera.CurrentSpot==actual && camera.Eye==eyeAtRest && camera.TransitVisible,"暂停时列车、乘客与相机同步停下");
                    camera.PauseMotion();
                    double clock=testNow;
                    testNow+=600;city.Tick();
                    Check(city.JourneyButton.Visibility==Visibility.Collapsed && camera.CurrentSpot==actual,
                        "真实时段更替不打断正在播放的路线");
                    testNow=clock;city.Tick();
                    Press(city.JourneySpeed);camera.Step(.1);dt-=.2;played+=.2;
                    Check(camera.CurrentStep?.Leg==leg && (camera.CurrentSpot.Feet-actual.Feet).Length>.1,"两倍速随行，车厢内持续位移");
                    Press(city.JourneySpeed);Press(city.JourneySpeed);
                }
                camera.Step(dt);played+=dt;
            }
        }
        camera.Step(.01);
        File.WriteAllLines(Path.Combine(dir,"journey.txt"),routeLog);
        Check(shots.IsSupersetOf(["hall","elevator","board","train","exit"]) && !camera.TransitVisible && !camera.AtDoorway &&
            city.Rehearsal==null && camera.Resident==demo.To && camera.Resident.Action=="work" &&
            (camera.CurrentSpot.Feet-ResidentSpots.Deck(demo.To.Id).Feet).Length<.0001,
            $"连续行程经过中庭、升降梯与车厢，在研究台结束，共 {demo.Duration:F1} 秒");
        Capture("arrival",820,566);
        VerifyRoutes(Check);
        void Place(string key,string name,string expected)
        {
            items.SelectedIndex=Enumerable.Range(1,items.Items.Count-1).First(i=>items.Items[i].ToString()!.Contains(key));
            FinishRoute();
            Check(camera.Resident?.Action==expected && camera.HasActor==(model!=null),key+" 与动作匹配");
            camera.Step(.82);Capture(name);
        }
        Place("藏书室","library","read");
        camera.FocusResident(true,.60);Capture("reading");
        Place("茶会厅","tea","tea");
        camera.Step(1.82);camera.FocusResident(true,.60);Capture("sip");
        Place("研究院","research","work");
        Place("音乐休息室","music","music");
        Place("实验室","lab","work");
        items.SelectedIndex=1;FinishRoute();Capture("workshop");
        items.SelectedIndex=items.Items.Count-1;FinishRoute();Capture("street");
        Press(city.LiveButton);var first=camera.Resident!;
        var scheduled=city.Scheduled!;
        var origin=testNow;
        testNow=origin+600-scheduled.Duration*.65;city.Tick();
        var position=camera.CurrentSpot;
        Check(camera.CurrentStep!=null && city.Rehearsal==null,"实时行程自动提前出发");
        camera.PauseMotion();testNow+=14;city.Tick();camera.PauseMotion();city.Tick();
        Check((camera.CurrentSpot.Feet-position.Feet).Length<.001,"暂停十四秒从原处恢复，不跳过沿途行程");
        testNow-=14;Press(city.LiveButton);
        Press(city.FollowButton);Press(city.FollowButton);
        Check((camera.CurrentSpot.Feet-position.Feet).Length<.001,"中途返回再跟随，仍在同一条路线的同一位置");
        testNow=origin+599.999;city.Tick();
        camera.Orbit(.36,.045);
        var lastPoint=camera.CurrentSpot;
        var priorEye=camera.Eye;
        testNow=origin+600;city.Tick();
        Check((camera.CurrentSpot.Feet-lastPoint.Feet).Length<.01 && !camera.TransitVisible,"跨整分自然抵达，清理接驳设施");
        Check(camera.Resident!.Start==first.End && items.SelectedIndex==0,"实时跟随跨越时段，解除预演");
        Check((camera.Eye-priorEye).Length<.12,"抵达时保留手动旋转后的跟随角度");
        camera.Orbit(.15,.04);camera.Magnify(1.3);
        Press(city.FollowButton);
        ((FrameworkElement)Content).UpdateLayout();
        Check(!city.Following && scene==city.World.ActiveScene,"退出跟随恢复原沙盘");
        Check(camera.ActiveScene==null && camera.Resident==null,"退出时释放跟随视口的场景缓存");
        Check((eye-city.World.Eye).Length<.001,"退出跟随后保留原镜头");
        CheckSceneLifetime(Check);
        city.TogglePreview();
        Check(planner.Balance==before && !planner.Data.Founded && !city.Previewing,"行程与预演不改建造进度");
        return string.Join(Environment.NewLine,log);
    }
}
