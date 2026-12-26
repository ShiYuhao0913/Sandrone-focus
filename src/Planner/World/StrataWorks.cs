using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Strata
{
    private sealed partial class Station
    {
        private void Drum(double x,double z,double h,string body,string glow)
        {
            m.Cyl(x,.22,z,1.02,.44,Steel,10,.9);
            m.Cyl(x,h/2+.15,z,.88,h-.3,body,10);
            m.Cyl(x,h-.19,z,.93,.24,Gold,10);
            m.Cyl(x,h+.032,z,.87,.21,Coal,10,.67);
            m.Cyl(x,h*.58,z,.91,.19*h,glow,10);
            foreach(int sign in Signs)
                m.Cyl(x,h*(.58+.094*sign),z,.936,.086,Gold,10);
            for(int i=0;i<5;i++)
            {
                double a=i*Tau/5;
                m.Box(x+.862*Sin(a),h/2+.06,z+.862*Cos(a),.129,h-.35,.157,Brass,i*72);
            }
        }
        private void Flywheel(double x,double y,double z,double r,double speed)
        {
            var wheel=Rotor(x,y,z,2,speed);
            wheel.Gear(x,y,z,r,.17,12,Gold);
            double face=Sign(z);
            m.Rod(new(x,y,z-.56*face),new(x,y,z+.19*face),.155,Coal,8);
            m.Rod(new(x,y,z+.18*face),new(x,y,z+.26*face),.102,Cyan,8);
        }
        private void Boiler(double x,double h)
        {
            const double z=-.33;
            Drum(x,z,h,Clay,Ember);
            m.Cyl(x,h+.5,z,.63,.83,Steel,10,.39);
            m.Cyl(x,h+.82,z,.48,.17,Brass,10);
            m.Cyl(x,h+1.16,z,.34,.56,Ember,8);
            m.Cyl(x,h+1.51,z,.47,.2,Coal,8,.59);
            m.Cyl(x,h+1.643,z,.61,.08,Gold,8);
            m.Cyl(x,h+1.719,z,.47,.1,Coal,8);
            for(int i=0;i<4;i++)
            {
                double a=i*PI/2;
                m.Box(x+.34*Sin(a),h+1.169,z+.34*Cos(a),.103,.629,.103,Bronze);
            }
            if(finest)Flywheel(x,1.46,z+1.12,.87,24*Sign(x));
        }
        private void Furnace()
        {
            Boiler(-1.95,finest?3.88:2.61);
            Boiler(1.95,2.57);
            foreach(int sign in Signs)
            {
                m.Rod(new(sign*1.95,2.1,-.94),new(sign*1.95,2.1,-1.92),.185,Brass,6);
                m.Rod(new(sign*1.95,2.1,-1.92),new(0,2.1,-1.92),.21,Bronze,6);
                m.Cyl(sign*1.95,1.04,-1.92,.26,2.21,Brass,6);
                m.Cyl(sign*1.95,.41,1.94,.53,.8,Steel,8);
                m.Cyl(sign*1.95,.78,1.94,.559,.181,Brass,8);
                m.Cyl(sign*1.95,.9,1.94,.375,.21,Ember,8);
            }
            m.Cyl(0,1.42,-1.93,.82,2.84,Teal,10);
            m.Ball(0,2.8,-1.93,.82,.55,.82,Brass,10);
            for(int i=0;i<3;i++)m.Cyl(0,.45+i,-1.93,.866,.148,Gold,10);
        }

        private void Crate(double x,double y,double z,string color)
        {
            m.Box(x,y+.32,z,1.43,.613,.98,color);
            foreach(int side in Signs)m.Box(x+side*.49,y+.324,z,.097,.649,1.034,Gold);
        }
        private void Exchange()
        {
            // 货架与起重门架各自占用一侧，货箱在横梁下方独立升降。
            for(int i=0;i<3;i++)
            {
                double z=i*1.11-1.26;
                for(int j=0;j<=i%2+(finest?2:1);j++)
                    Crate(-1.96,.045+j*.655,z,((i+j)%3) switch {0=>Clay,1=>Teal,_=>Deep});
            }
            foreach(int sign in Signs)
            {
                m.Box(-1.96+sign*.786,1.53,-.21,.134,3.06,3.44,Steel);
                m.Box(1.94+sign*.89,1.84,-.36,.214,3.68,.85,Brass);
                m.Box(1.94+sign*.89,1.94,.086,.103,2.533,.076,Coal);
                m.Box(1.94+sign*.89,1.94,.143,.052,2.329,.049,light);
                foreach(int row in Signs)
                {
                    double x=-1.96+.86*sign;
                    m.Rod(new(x,.223,-.21+1.59*row),new(x,2.871,-.21-1.59*row),.087,Brass,4);
                    m.Box(x,1.518,-.21+1.64*row,.136,2.982,.116,Bronze);
                }
                m.Box(1.94+sign*.89,.23,-.36,.417,.46,1.76,Coal);
                m.Box(1.94+sign*.89,3.79,-.36,.34,.24,1.12,Gold);
            }
            m.Box(-1.96,3.09,-.21,1.96,.16,3.82,Gold);
            m.Box(-1.96,3.31,-.21,1.65,.34,3.44,trim);
            for(int j=-3;j<=3;j++)m.Box(-1.96,3.502,-.21+j*.482,1.562,.095,.079,Brass);
            m.Box(-1.96,2.849,1.42,1.16,.12,.17,light);
            m.Box(1.94,3.58,-.36,2.03,.225,1.12,Steel);
            if(!finest){Crate(1.94,.04,-.36,Clay);return;}
            m.Rod(new(1.94,3.76,-.68),new(1.94,3.76,.21),.482,Bronze,8);
            Flywheel(1.94,3.76,.38,.61,-28);
            var crate=Part();
            crate.Box(1.94,0,-.36,1.433,.71,.98,Clay);
            foreach(int sign in Signs)
                crate.Box(1.94+sign*.48,0,-.36,.073,.745,1.003,Gold);
            // 拉索与吊箱共用同一个高度函数，固定端始终停在卷筒下。
            var cables=Part();
            foreach(int side in Signs)cables.Box(1.94+side*.48,2.975,-.36,.044,1,.044,Gold);
            double Drop(CityScene c)=>1.70+1.00*Cos(c.TrainTime*1.15+id);
            scene.Move(crate,c=>new TranslateTransform3D(0,3.115-Drop(c),0));
            scene.Move(cables,c=>new ScaleTransform3D(1,Drop(c),1,0,pivot.Y+3.475,0));
        }
        private void Foundry()
        {
            // 左侧为铸模压力机，右侧是飞轮与双级传动箱。
            const double x=-1.84,z=-.23;
            m.Box(x,.315,z,2.03,.63,2.23,Steel);
            m.Box(x,.693,z,1.35,.128,1.58,Ember);
            foreach(int sign in Signs)
            {
                m.Box(x+sign*.901,2.19,z,.23,3.33,1.17,Bronze);
                m.Box(x+sign*.901,2.17,z+.615,.137,3.397,.115,Gold);
                m.Box(x+sign*.901,2.17,z-.61,.133,3.397,.13,Gold);
            }
            m.Box(x,3.67,z,2.135,.73,1.8,Wine);
            m.Box(x,4.06,z,1.93,.15,1.67,Gold);
            foreach(int side in Signs)
            {
                m.Box(x,3.685,z+.916*side,1.539,.362,.072,Steel);
                m.Box(1.94+.935*side,1.666,z,.102,1.946,1.207,Coal);
                for(int i=-2;i<=2;i++)
                {
                    m.Box(x+i*.284,3.691,z+.968*side,.145,.217,.062,Ember);
                    m.Box(1.94+.985*side,1.669+i*.363,z,.064,.163,1.12,Brass);
                }
            }
            var press=Part();
            press.Box(x,1.023,z,1.426,.46,1.68,Steel);
            m.Cyl(x,2.938,z,.49,.768,Coal,8);
            press.Cyl(x,1.99,z,.356,1.55,Gold,8);
            scene.Move(press,c=>new TranslateTransform3D(0,.557*(1+Cos(c.GearTime*1.96+id)),0));
            m.Box(1.94,1.51,z,1.81,3.02,1.81,Teal);
            m.Box(1.94,3.03,z,2.05,.215,2.03,Gold);
            m.Box(1.94,.21,z,2.03,.42,1.937,Bronze);
            Flywheel(1.94,1.68,1.03,1.035,-40);
            if(finest)
            {
                m.Box(1.94,3.81,z,1.57,1.52,1.46,Wine);
                m.Box(1.94,4.59,z,1.69,.21,1.55,Brass);
                Flywheel(1.94,3.77,.776,.762,53);
                m.Cyl(x,4.564,z,.74,.936,Bronze,8);
                m.Cyl(x,5.019,z,.82,.155,Gold,8);
                m.Cyl(x,5.244,z,.356,.35,Cyan,8);
            }
            m.Box(0,.687,-1.98,4.61,1.375,1.194,Steel);
            for(int i=-3;i<=3;i++)m.Box(i*.604,1.377,-1.98,.364,.168,.857,i%2==0?Ember:Brass);
            foreach(int sign in Signs)Crate(1.83*sign,.047,1.989,Bronze);
        }
    }
}
