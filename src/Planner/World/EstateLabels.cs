using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class CityViewport
{
    private readonly List<(Rect box,int id)> tags=[];
    private static readonly Typeface stamp=new(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
    private static readonly Brush tagFill=FrozenBrush("#E5142C42"),tagWarm=FrozenBrush("#FFF8DEAE"),tagCool=FrozenBrush("#FFE8FFFF");
    private static Brush FrozenBrush(string color)
    {
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));b.Freeze();return b;
    }

    // 仅给当前层作标注。标注放在站台的下缘，优先保证选中项和操作条没有重叠。
    private void SiteLabels(DrawingContext dc)
    {
        tags.Clear();
        if(scene?.Estate is {Overview:true} overview)
        {
            OverviewLabels(dc,overview);return;
        }
        if(scene?.Estate is {Shared:true} home)
        {
            for(int slot=0;slot<home.Storeys*2;slot++)
            {
                if(home.Section>=0 && slot/2!=home.Section)continue;
                int id=home.AtSlot(slot);
                var origin=CityScene.RoomOrigin(slot);
                var p=Screen(origin.X,3.97,origin.Y-.25);
                if(!double.IsFinite(p.X) || !double.IsFinite(p.Y))continue;
                int token=id<0?800+slot:400+id;
                bool active=token==selection;
                string name=$"{slot/2+1}F   "+(id<0?"空位":RoomCatalog.Names[id]);
                var caption=new FormattedText(name,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,stamp,11.5,
                    active?tagFill:tagCool,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                var rect=new Rect(Math.Round(p.X-caption.Width/2-9),Math.Round(p.Y-10),Math.Ceiling(caption.Width)+18,20);
                if(rect.Left<0 || rect.Right>ActualWidth || rect.Top<38 || rect.Bottom>ActualHeight-6)continue;
                if(rect.Bottom>ActualHeight-40 && (rect.Left<270 || rect.Right>ActualWidth-90))rect.Y=ActualHeight-61;
                tags.Add((rect,token));
                dc.DrawRoundedRectangle(active?tagWarm:tagFill,null,rect,5,5);
                dc.DrawText(caption,new(rect.Left+9,rect.Top+(20-caption.Height)*.5));
            }
            return;
        }
        if(scene?.Estate is not {Sky:true} e || selection<100 || ActualHeight<80)return;
        var (forward,right,up,focal)=Frame();
        if(focal<=0)return;
        var viewportSize=new Rect(8,46,Math.Max(0,ActualWidth-16),Math.Max(0,ActualHeight-92));
        foreach(int id in SpirePlan.All.Where(i=>i/SpirePlan.Columns==e.Floor).OrderBy(i=>i+100==selection?0:1))
        {
            bool selected=selection==100+id;
            if(e.Cut==0 && e.Stage(id)>0 && (!selected || scene.Full))continue;
            var delta=Site(id)-Eye;
            double depth=Vector3D.DotProduct(forward,delta);
            if(depth<6)continue;
            double k=focal/depth;
            double x=ActualWidth/2+k*Vector3D.DotProduct(right,delta);
            double y=ActualHeight/2-k*Vector3D.DotProduct(up,delta);
            string caption=selected || e.Solo && ActualWidth>900?SpirePlan.Name(id):SpirePlan.Code(id);
            var text=new FormattedText(caption,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,stamp,11.5,selected?tagFill:tagCool,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            var box=new Rect(Math.Round(x-text.Width/2-7),Math.Round(y+Math.Min(45,3.7*k)),Math.Ceiling(text.Width)+14,21);
            bool above=box.Bottom>viewportSize.Bottom && y<ActualHeight-28;
            if(above)box.Y=Math.Round(y-Math.Min(50,4*k)-21);
            if(!viewportSize.Contains(box) || tags.Any(item=>item.box.IntersectsWith(box)))continue;
            tags.Add((box,id+100));
            var fill=selected?tagWarm:tagFill;
            var pen=new Pen(fill,1.5);
            double end=above?box.Bottom-2:box.Top+2;
            dc.DrawLine(pen,new(x,y+(above?-1:1)*Math.Min(36,2.7*k)),new(x,end));
            dc.DrawRoundedRectangle(fill,null,box,6,6);
            dc.DrawText(text,new(box.Left+7,box.Top+(21-text.Height)*.5));
        }
    }

    private void OverviewLabels(DrawingContext dc,EstateView estate)
    {
        if(ActualHeight<120 || View is not (5 or 6))return;
        // 同一座塔只标顶部。城区密集时收短标牌，保留可拾取的实物。
        var tops=SpirePlan.All.Where(id=>estate.Stage(id)>0 && estate.Stage(id+SpirePlan.Columns)==0).ToArray();
        var bounds=new Rect(6,45,Math.Max(0,ActualWidth-12),ActualHeight-94);
        var stroke=new Pen(tagWarm,1.5);
        var dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        foreach(int id in tops)
        {
            var (x,y,z)=SpirePlan.Point(id);
            var point=Screen(x,z,y+2.4);
            if(!bounds.Contains(point))continue;
            var stage=estate.Stage(id);
            var name=SpirePlan.Code(id);
            if(tops.Length<=4)name+=stage==1?"  升降台":"  "+SpirePlan.Works[SpirePlan.Kind(id)]+(stage==3?" · 精修":" · 投产");
            var caption=new FormattedText(name,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,stamp,11.5,tagFill,dpi);
            double width=Math.Ceiling(caption.Width)+16;
            double offset=Math.Clamp(ActualHeight*.06,24,44);
            var box=new Rect(Math.Round(point.X-width/2),Math.Round(point.Y-offset-21),width,21);
            if(box.Top<bounds.Top)box.Y=Math.Round(point.Y+offset);
            if(!bounds.Contains(box) || tags.Any(t=>box.IntersectsWith(t.box)))continue;
            tags.Add((box,100+id));
            dc.DrawLine(stroke,point,new(point.X,box.Y<point.Y?box.Bottom:box.Top));
            dc.DrawEllipse(tagWarm,null,point,2.5,2.5);
            dc.DrawRoundedRectangle(tagWarm,null,box,6,6);
            dc.DrawText(caption,new(box.Left+8,box.Top+(21-caption.Height)*.5));
        }
    }
}
