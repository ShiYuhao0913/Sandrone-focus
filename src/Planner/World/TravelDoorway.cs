using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class CityViewport
{
    // 私邸与沙盘使用不同比例。以门槛为共同原点、身高为单位对齐两个三维空间。
    // 两个视口使用同一相机、骨骼和落脚变换，只让门外的景物从中间逐步显现。
    private Viewport3D? doorway;
    private MatrixTransform3D? threshold;
    private RadialGradientBrush? opening;
    private ResidentSpot entrance;
    internal bool AtDoorway=>doorway!=null;

    internal void CrossDoorway(CityScene? previous,TravelPath prior,double seconds)
    {
        const double interval=.78;
        if(seconds>=interval){EndDoorway();return;}
        if(doorway==null)
        {
            if(previous==null || previous==scene || previous.Estate.Inside!=prior.Inside)return;
            entrance=prior.At(prior.Duration).Spot;
            threshold=new();
            opening=new RadialGradientBrush(Colors.Transparent,Colors.White)
                {RadiusX=.77,RadiusY=.77,Center=new(.5,.5),GradientOrigin=new(.5,.5)};
            doorway=new Viewport3D{Camera=camera,IsHitTestVisible=false,OpacityMask=opening,ClipToBounds=true};
            doorway.Children.Add(new ModelVisual3D{Content=previous.Root,Transform=threshold});
            doorway.Children.Add(new ModelVisual3D{Content=residentVisual.Content,Transform=placement});
            Children.Insert(Children.IndexOf(lens),doorway);
        }
        var exit=CurrentStep!.Value.Path.At(0).Spot;
        double ratio=exit.Height/entrance.Height;
        var m=Matrix3D.Identity;
        m.Translate(-(Vector3D)entrance.Feet);
        m.Scale(new(ratio,ratio,ratio));
        m.Translate((Vector3D)exit.Feet);
        threshold!.Matrix=m;
        double edge=1.28*TravelPath.Ease(seconds/interval);
        opening!.GradientStops[0].Offset=edge-.26;
        opening.GradientStops[1].Offset=edge;
    }
    private void EndDoorway()
    {
        if(doorway==null)return;
        Children.Remove(doorway);
        doorway.Children.Clear();
        doorway=null;threshold=null;opening=null;
    }
}
