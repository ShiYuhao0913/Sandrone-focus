using System.Windows;
using System.Windows.Controls;

namespace Atelier;

internal partial class MainWindow
{
    // 使用测试账本与虚拟时钟，验证收起后可以释放网格，重建时不丢失正在预演的行程。
    private void CheckSceneLifetime(Action<bool,string> check)
    {
        if(!test)throw new InvalidOperationException();
        void Press(Button button)=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
        Press(city.FollowButton);
        Press(city.JourneyButton);
        var camera=city.FollowCamera;
        camera.Step(16);
        camera.Orbit(.25,.08);camera.Magnify(1.25);
        var step=camera.CurrentStep;
        var eye=camera.Eye;
        bool actor=camera.HasActor;
        var world=city.World.ActiveScene;
        TrimScenes(Now,true);
        SelectPage(0);
        TrimScenes(Now+10,true);
        check(world!=null && city.World.ActiveScene==world && camera.ActiveScene!=null,
            "短时切出保留三维场景缓存");
        TrimScenes(Now+31,true);
        check(city.World.ActiveScene==null && camera.ActiveScene==null && !camera.HasActor && miniature.ActiveScene!=null,
            "长时回到首页后释放沙盘与跟随场景，保留首页缩略图");
        TrimScenes(Now+62,false);
        check(miniature.ActiveScene==null,"长时收起后释放首页缩略图");
        SelectPage(9);
        check(step!=null && camera.CurrentStep==step && camera.HasActor==actor && city.Following &&
              (camera.Eye-eye).Length<.001,"重建后回到同一段行程，保留人物和手动镜头");
        Press(city.FollowButton);
    }
}
