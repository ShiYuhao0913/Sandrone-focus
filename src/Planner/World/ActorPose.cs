using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class WorkshopActor
{
    private static readonly Vector3D X=new(1,0,0),Y=new(0,1,0),Z=new(0,0,1);
    private string? previous;
    private double stamp;
    private Point3D Center(Joint joint)=>pivot[(int)joint];
    private void Set(Joint joint,Matrix3D matrix)=>joints[(int)joint].Matrix=matrix;
    private static Matrix3D Turn(Point3D around,Vector3D axis,double angle)
    {
        var result=Matrix3D.Identity;
        result.RotateAt(new Quaternion(axis,angle),around);
        return result;
    }
    private static Matrix3D Aim(Point3D from,Vector3D original,Point3D to,Vector3D target)
    {
        original.Normalize();target.Normalize();
        var axis=Vector3D.CrossProduct(original,target);
        var result=Matrix3D.Identity;
        result.Translate(-(Vector3D)from);
        if(axis.LengthSquared>1e-10)
            result.Rotate(new Quaternion(axis,Vector3D.AngleBetween(original,target)));
        result.Translate((Vector3D)to);
        return result;
    }
    // 两段式逆向运动学，手腕跟随道具。肘部向外打开，保持上臂、前臂各自原长。
    private void Arm(int side,Matrix3D torso,Point3D goal,Vector3D fingers)
    {
        var arm=side==1?Joint.ArmL:Joint.ArmR;
        var elbow=arm+1;var hand=arm+2;
        var a=Center(arm);var b=Center(elbow);var c=Center(hand);
        var start=torso.Transform(a);
        double upper=(b-a).Length,lower=(c-b).Length;
        var direction=goal-start;
        var reach=Math.Clamp(direction.Length,Math.Abs(upper-lower)+.001,upper+lower-.0003);
        direction.Normalize();
        var hint=new Vector3D(side*.76,-1,-.63);
        var bend=hint-direction*Vector3D.DotProduct(hint,direction);
        bend.Normalize();
        var split=(upper*upper-lower*lower+reach*reach)/(2*reach);
        var mid=start+direction*split+bend*Math.Sqrt(Math.Max(0,upper*upper-split*split));
        var wrist=start+direction*reach;
        Set(arm,Aim(a,b-a,start,mid-start));
        Set(elbow,Aim(b,c-b,mid,wrist-mid));
        Set(hand,Aim(c,c-b,wrist,fingers));
    }
    private void Step(int side,double stride,double lift)
    {
        var thigh=side==1?Joint.ThighL:Joint.ThighR;
        var hip=Turn(Center(thigh),X,-stride*12-6*lift);
        var knee=Turn(Center(thigh+1),X,16*lift)*hip;
        var foot=Turn(Center(thigh+2),X,stride*12-8*lift)*knee;
        Set(thigh,hip);Set(thigh+1,knee);Set(thigh+2,foot);
    }
    public void Pose(string action,double seconds)
    {
        if(!double.IsFinite(seconds))return;
        bool walk=action=="walk";
        if(previous==action && seconds>=stamp && seconds-stamp<1d/(walk?24:15))return;
        previous=action;stamp=seconds;
        double breath=Math.Sin(seconds*1.85),look=Math.Sin(seconds*.92);
        double phase=seconds*5.2;
        double sip=action=="tea"?Math.Pow((1-Math.Cos(seconds*1.16))*.5,2):0;
        var torso=Turn(Center(Joint.Spine),X,(action is "music" or "work"?4:0)+.75*breath);
        if(walk)torso*=Turn(Center(Joint.Spine),Y,-4*Math.Sin(phase));
        Set(Joint.Spine,torso);
        double nod=action switch
        {
            "tea"=>6-10*sip,"read"=>17+look,"work"=>13+2*look,"rest"=>10+2*breath,
            "music"=>6+3*Math.Sin(seconds*4),_=>1+breath
        };
        var head=Center(Joint.Head);
        Set(Joint.Head,Turn(head,X,nod)*Turn(head,Y,(action is "read" or "work" or "tea"?3:10)*look)*torso);
        CupCenter=new(-.067+.047*sip,.666+.158*sip,.18-.062*sip);
        for(int side=-1;side<=1;side+=2)
        {
            double s=walk?Math.Sin(phase)*side:0;
            Step(side,s,walk?Math.Max(0,Math.Cos(phase)*side):0);
            double note=Math.Sin(seconds*5+side*1.57);
            switch(action)
            {
                case "read":
                    Arm(side,torso,new(side*.109,.635,.163),new(-side*.44,.45,.78));break;
                case "tea" when side<0:
                    Arm(side,torso,CupCenter+new Vector3D(-.052,-.03,-.022),new(.62,.38,.72));break;
                case "tea":
                    Arm(side,torso,new(.069,.617,.128),new(-.75,.28,.49));break;
                case "work":
                    Arm(side,torso,new(side*(.085+.019*note),.624+.008*look,.147+.012*note),new(-side*.33,-.4,.88));break;
                case "music":
                    Arm(side,torso,new(side*(.076+.013*look),.622+.02*note,.146),new(-side*.18,-.31+.16*note,.96));break;
                case "rest":
                    Arm(side,torso,new(side*.062,.629+(side<0?.021:0),.116),new(-side*.93,-.27,.25));break;
                default:
                    Arm(side,torso,new(side*.165,.54+.004*breath,.045-.063*s),new(-side*.05,-1,.1-.23*s));break;
            }
        }
        var blink=Math.Clamp(1.32-Math.Abs((seconds+.85)%4.63-3.8)*10,0,1);
        Expression(action=="rest"?1:Math.Max(blink,Math.Clamp((sip-.82)*6,0,1)),action is "tea" or "rest"?.45:0);
        Blend();
    }
}
