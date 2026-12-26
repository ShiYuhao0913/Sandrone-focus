using System.Windows.Media.Media3D;

namespace Atelier;

internal static partial class Transit
{
    private const double CarPitch=1.345;
    private static Pose TrainPose(double time,double back)=>Track.At(3.92+time*Track.Length/32-back,RailY);
    private static void Train(CityScene s)
    {
        int level=s.Levels[3];
        var locomotive=s.Batch(3);
        Engine(locomotive,s.Lamp);
        s.Move(locomotive,c=>TrainPose(c.TrainTime,0).Frame());
        if(level>0)
        {
            // 两侧连杆共用轮缘的线速度，并错开四分之一圈，避免同时到达死点。
            for(int side=-1;side<=1;side+=2)
            {
                var bar=s.Batch(3);
                bar.Box(-.09,.153,.294*side,.75,.028,.034,Gold);
                foreach(double x in new[]{-.457,-.09,.277})
                    bar.Rod(new(x,.153,.277*side),new(x,.153,.322*side),.026,Brass,7);
                double phase=side<0?0:Math.PI/2;
                s.Move(bar,c=>{
                    double t=phase-c.TrainTime*Track.Length/32/.153;
                    return TrainPose(c.TrainTime,0).Frame(x:.074*Math.Cos(t),y:.074*Math.Sin(t));
                });
            }
            // 轮辐相对于轮心旋转，滚动距离与轮缘路程一致。
            foreach(double x in new[]{-.457,-.09,.277})
            {
                var spokes=s.Batch(3);
                foreach(int d in new[]{-1,1})
                {
                    spokes.Torus(0,0,.258*d,.096,.009,Brick,2,12,4);
                    for(int j=0;j<6;j++)
                    {
                        double a=Math.Tau*j/6;
                        spokes.Rod(new(0,0,.258*d),new(.096*Math.Cos(a),.096*Math.Sin(a),.258*d),.009,Brass,4);
                    }
                }
                s.Move(spokes,c=>{
                    var p=TrainPose(c.TrainTime,0);
                    var transform=Matrix3D.Identity;
                    transform.Rotate(new Quaternion(new(0,0,1),-c.TrainTime*Track.Length/32/.153*180/Math.PI%360));
                    transform.Rotate(new Quaternion(new(0,1,0),p.Angle));
                    transform.Translate((Vector3D)p.Offset(x,.153,0));
                    return new MatrixTransform3D(transform);
                });
            }
            for(int i=0;i<6;i++)
            {
                var puff=s.Batch(3);
                string vapor=i%2==0?"#DCDCCD":"#EBE3D6";
                puff.Ball(0,0,0,.123,.108,.119,vapor,9);
                puff.Ball(.105,-.043,-.034,.091,.081,.104,vapor,8);
                puff.Ball(-.083,.041,.053,.096,.089,.081,vapor,8);
                double phase=(i+.28)/6;
                s.Move(puff,c=>{
                    double progress=(c.TrainTime*.83+phase)%1;
                    var past=TrainPose(c.TrainTime-progress*.82,0);
                    // 蒸汽留在排出时的世界坐标，转弯时不会跟着车头横移。
                    return past.Frame(Math.Pow(Math.Sin(Math.PI*progress),.46)*1.205,
                        x:.388-.38*progress*progress,y:1.012+.8*Math.Pow(progress,.715));
                });
            }
        }
        int coaches=level+((s.Parts[3]&2)!=0?1:0);
        for(int i=0;i<coaches;i++)
        {
            var frame=s.Batch(3);
            double back=(i+1)*CarPitch;
            if(i>=level)Freight(frame);
            else Passenger(frame,s.Lamp,i%2==0?Brick:Green);
            s.Move(frame,c=>TrainPose(c.TrainTime,back).Frame());
        }
    }

    private static void Wheels(MeshKit m,double x,double radius)
    {
        m.Rod(new(x,radius,-.223),new(x,radius,.223),radius,Deep,10);
        foreach(int sign in new[]{-1,1})
        {
            m.Rod(new(x,radius,.217*sign),new(x,radius,.248*sign),radius,Brass,10);
            m.Rod(new(x,radius,.247*sign),new(x,radius,.254*sign),radius*.69,Iron,9);
            m.Rod(new(x,radius,.25*sign),new(x,radius,.269*sign),radius*.3,Gold,7);
        }
    }
    private static void Underframe(MeshKit m,bool engine=false)
    {
        if(engine)
        {
            foreach(double x in new[]{-.457,-.09,.277})Wheels(m,x,.153);
            Wheels(m,.522,.088);
        }
        else
        {
            Wheels(m,-.413,.116);
            Wheels(m,.413,.116);
        }
        m.Box(0,.198,0,1.44,.057,.08,Iron);
        m.Box(0,.238,0,1.225,.086,.412,Iron);
        m.Box(0,.287,0,1.225,.032,.484,Gold);
    }

    private static void Engine(MeshKit m,string lamp)
    {
        Underframe(m,true);
        m.Box(-.38,.486,0,.459,.4,.534,Brick);
        m.Box(-.38,.676,0,.459,.242,.504,White);
        m.Box(-.38,.676,0,.467,.212,.348,lamp);
        m.Box(-.38,.676,0,.365,.212,.512,lamp);
        m.Box(-.38,.676,0,.033,.232,.526,Wood);
        m.Box(-.38,.676,0,.467,.043,.037,Wood);
        m.Box(-.38,.565,0,.474,.036,.556,Brass);
        m.Box(-.38,.844,0,.562,.076,.61,Iron);
        m.Box(-.38,.80,0,.55,.034,.59,Gold);
        m.Rod(new(-.653,.836,0),new(-.107,.836,0),.092,Blue,8);
        m.Rod(new(-.21,.514,0),new(.586,.514,0),.219,Green,12);
        foreach(double x in new[]{-.105,.205,.489})
            m.Rod(new(x,.514,0),new(x+.031,.514,0),.23,Brass,12);
        m.Rod(new(.52,.514,0),new(.61,.514,0),.232,Iron,12);
        m.Rod(new(.61,.514,0),new(.633,.514,0),.17,Brass,12);
        m.Rod(new(.632,.514,0),new(.666,.514,0),.112,lamp,10);
        for(int j=0;j<8;j++)
        {
            double t=Math.Tau*j/8;
            m.Ball(.637,.514+.141*Math.Cos(t),.141*Math.Sin(t),.012,.012,.012,Gold,6);
        }
        m.Cyl(.388,.796,0,.076,.256,Iron,9,.103);
        m.Cyl(.388,.92,0,.111,.106,Brass,9,.158);
        m.Cyl(.388,.98,0,.164,.04,Iron,10);
        m.Cyl(.034,.738,0,.092,.136,Brass,10);
        m.Ball(.034,.816,0,.099,.06,.099,Gold,8);
        m.Box(-.38,.923,0,.365,.028,.115,Brass);
        m.Box(-.38,.939,0,.25,.019,.088,Iron);
        m.Torus(.389,.847,0,.094,.011,Gold,1,10,4);
        m.Rod(new(-.12,.775,.116),new(.055,.81,.116),.019,Brass,6,.044);
        m.Box(.598,.208,0,.097,.153,.5,Red);
        foreach(int sign in new[]{-1,1})
        {
            m.Rod(new(-.162,.54,.23*sign),new(.49,.54,.23*sign),.019,Gold,6);
            m.Box(-.38,.43,.27*sign,.345,.051,.021,Brass);
            foreach(double x in new[]{-.543,-.217})
            {
                m.Rod(new(x,.553,.28*sign),new(x,.774,.28*sign),.013,Gold,6);
                m.Rod(new(x,.393,.272*sign),new(x,.466,.272*sign),.012,Gold,6);
            }
            m.Rod(new(-.156,.477,.242*sign),new(.387,.477,.242*sign),.022,Brass,6);
            m.Rod(new(.387,.477,.242*sign),new(.44,.335,.242*sign),.021,Brass,6);
            m.Box(-.383,.313,.271*sign,.406,.032,.061,Brass);
            m.Box(-.383,.429,.284*sign,.189,.021,.014,Cream);
            m.Rod(new(.46,.324,.242*sign),new(.604,.324,.242*sign),.068,Steel,7);
        }
    }
    private static void Passenger(MeshKit m,string lamp,string paint)
    {
        Underframe(m);
        m.Box(0,.478,0,1.155,.357,.498,paint);
        m.Box(0,.624,0,1.115,.222,.505,lamp);
        m.Box(0,.761,0,1.178,.089,.516,Cream);
        m.Box(0,.498,0,1.158,.035,.524,Gold);
        foreach(int d in new[]{-1,1})
        {
            m.Box(.569*d,.589,0,.044,.36,.5,Wood);
            m.Box(.592*d,.553,0,.023,.435,.232,Iron);
            m.Box(.608*d,.621,0,.017,.155,.148,lamp);
            m.Box(0,.361,.251*d,1.102,.026,.021,Brass);
            m.Box(0,.421,.254*d,.277,.074,.013,Gold);
            m.Box(0,.421,.263*d,.222,.045,.011,Wood);
            foreach(int side in new[]{-1,1})
                m.Rod(new(.54*d,.296,side*.276),new(.54*d,.718,side*.276),.015,Brass,5);
        }
        for(int k=0;k<6;k++)m.Box((k-2.5)*.212,.624,0,.048,.249,.529,Wood);
        m.Box(0,.822,0,1.213,.065,.596,Iron);
        m.Box(0,.872,0,1.189,.046,.449,Blue);
        m.Box(0,.9,0,.845,.029,.174,Brass);
        for(int i=0;i<6;i++)m.Box((i-2.5)*.128,.921,0,.066,.02,.145,Steel);
    }
    private static void Freight(MeshKit m)
    {
        Underframe(m);
        m.Box(0,.35,0,1.185,.134,.552,Wood);
        for(int j=0;j<3;j++)
        {
            double x=(j-1)*.362;
            double h=.32+.1*(j%2);
            m.Box(x,.415+h/2,0,.327,h,.437,j==1?Brass:Cream);
            m.Box(x,.417+h/2,0,.052,h+.016,.45,Steel);
        }
        foreach(int d in new[]{-1,1})m.Box(0,.399,d*.276,1.185,.03,.027,Gold);
    }
}
