using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

// 站台原点在完成面。每层只负责向下的一段井架以及本层的轨桥。
// 单层展示保留平台上的门厅，隐藏向下的构件，不让下层遮挡选区。
internal static partial class Strata
{
    private const string Coal="#132536", Steel="#324F63", Slate="#456883", Bronze="#A45B33",
        Brass="#DE9141", Gold="#F8C975", Ecru="#FFDEAC", Teal="#117B80", Glass="#46BBC4",
        Mint="#77B99C", Clay="#C55E36", Wine="#A53939", Deep="#245683", Orchid="#7471A1";
    private const string Cyan="!#68ECF6", Honey="!#FFB848", Ember="!#FF7729";
    private static readonly string[] Enamel=[Clay,Deep,Wine,Teal,Mint,Orchid,Deep,Teal];
    private static readonly int[] Signs=[-1,1];
    private static int QuarterTurns(int id)=>((id%SpirePlan.Columns)%3) switch {1=>1,2=>-1,_=>0};
    public static double Front(int id)=>QuarterTurns(id)*PI/2;

    public static void Build(CityScene s)
    {
        var estate=s.Estate;
        for(int level=0;level<SpirePlan.Floors;level++)
        {
            if(!estate.Visible(level))continue;
            for(int n=0;n<SpirePlan.Columns;n++)
            {
                int id=level*SpirePlan.Columns+n;
                if(!SpirePlan.Exists(id))continue;
                int stage=estate.Stage(id);
                if(stage==0 && !estate.Ghost(id))continue;
                var site=new Station(s,id,stage);
                if(stage==0)site.Survey();
                else site.Install();
            }
            foreach(var (a,b) in SpirePlan.Links(level))
                if(estate.Stage(a)>0 && estate.Stage(b)>0)Connect(s,level,a,b);
        }
    }

    private sealed partial class Station
    {
        private readonly CityScene scene;
        private readonly int id,kind,stage;
        private readonly string trim,light;
        private readonly Point3D pivot;
        private readonly MeshKit m;
        private readonly bool finest;
        private readonly int turn;
        private readonly bool ground;

        public Station(CityScene s,int site,int phase)
        {
            scene=s;id=site;stage=phase;
            var (x,y,z)=SpirePlan.Point(id);
            pivot=new(x,y,z);
            ground=id<SpirePlan.Columns;
            kind=SpirePlan.Kind(id);
            trim=Enamel[kind];
            light=s.Night?Honey:s.Lamp;
            finest=stage==3;
            // 同一根塔的电梯导轨在各层对齐，临街朝向随塔位改变。
            turn=QuarterTurns(id);
            m=Part();
        }
        private MeshKit Part()
        {
            var next=scene.Batch(100+id);
            next.Origin=pivot;next.Yaw=turn*90;
            return next;
        }
        private Point3D World(double x,double y,double z)=>turn switch
        {
            1=>new(pivot.X+z,pivot.Y+y,pivot.Z-x),
            -1=>new(pivot.X-z,pivot.Y+y,pivot.Z+x),
            _=>new(pivot.X+x,pivot.Y+y,pivot.Z+z)
        };
        private MeshKit Rotor(double x,double y,double z,int axis,double speed)
        {
            var part=Part();
            if(turn!=0 && axis!=1)
            {
                speed*=axis==0?-turn:turn;
                axis=2-axis;
            }
            scene.Spin(part,World(x,y,z),axis,speed,id*23);
            return part;
        }

        public void Survey()
        {
            // 只画定位圈与十字标，无实心遮挡。所有短划和中央按钮都能选中。
            for(int k=0;k<16;k++)
            {
                double a=PI*k/8;
                m.Box(3.46*Sin(a),0,3.46*Cos(a),k%4==0?1.24:.85,.065,k%4==0?.25:.13,
                    k%4==0?Cyan:"#79B2AB",k*22.5);
            }
            m.Cyl(0,0,0,1.18,.10,Steel,8);
            m.Cyl(0,.07,0,1.02,.05,Teal,8);
            m.Box(0,.13,0,.21,.05,1.28,Cyan);
            m.Box(0,.13,0,1.28,.05,.21,Cyan);
        }

        public void Install()
        {
            if(!scene.Estate.Solo)Lift();
            Platform();
            int above=id+SpirePlan.Columns;
            if(scene.Estate.Solo || above>=SpirePlan.Count || !scene.Estate.Visible(above/SpirePlan.Columns)
                || scene.Estate.Stage(above)==0)Cap();
            if(stage==1)
            {
                foreach(int sign in Signs)
                {
                    m.Box(sign*1.88,.18,-.5,1.85,.36,2.75,Steel);
                    m.Box(sign*1.88,.39,-.5,1.68,.08,2.56,Bronze);
                    for(int i=0;i<3;i++)
                        m.Box(sign*1.88,.46,-1+i*.53,1.28,.07,.17,Gold,-25);
                }
                return;
            }
            switch(kind)
            {
                case 0:Furnace();break;
                case 1:Exchange();break;
                case 2:Foundry();break;
                case 3:Apartments();break;
                case 4:Conservatory();break;
                case 5:Institute();break;
                case 6:Belfry();break;
                case 7:Orrery();break;
            }
        }

        private void Platform()
        {
            // 入站区在半径 3.6 以外，环形边梁与轨道端部衔接。斜撑只占用下悬 1.36 米。
            int sides=kind is 1 or 2 or 5?8:12;
            m.Cyl(0,-.96,0,1.2,.8,Steel,sides,2.24);
            m.Cyl(0,-.72,0,2.13,.13,Brass,sides);
            m.Cyl(0,-.485,0,3.27,.25,Coal,sides,4.11);
            m.Cyl(0,-.29,0,4.10,.16,trim,sides);
            m.Cyl(0,-.145,0,4.11,.13,Gold,sides);
            m.Cyl(0,-.04,0,4.07,.08,Slate,sides);
            m.Cyl(0,.007,0,3.29,.014,Coal,sides);
            for(int i=0;i<sides;i++)
            {
                double angle=(i+.5)*Tau/sides;
                double sn=Sin(angle),cs=Cos(angle),yaw=(i+.5)*360/sides;
                m.Box(sn*3.72,-.39,cs*3.72,.63,.62,.66,Bronze,yaw);
                m.Box(sn*4.07,-.3,cs*4.07,.37,.16,.06,i%3==0?Cyan:light,yaw);
                if((i&1)==0)m.Rod(new(sn*1.13,-1.21,cs*1.13),new(sn*3.65,-.56,cs*3.65),.14,Brass,4,.074);
            }
            Gallery();
        }

        private void Gallery()
        {
            // 轨道的局部朝向先扣去工位朝向。连接桥建成时，入口两侧的护栏自动退让。
            var gates=SpirePlan.Neighbours(id).Where(i=>scene.Estate.Stage(i)>0).Select(i=>{
                var (x,_,z)=SpirePlan.Point(i);
                return Atan2(x-pivot.X,z-pivot.Z)-turn*PI/2;
            }).ToArray();
            const int count=24;
            const double r=3.688;
            static Point3D Rim(double a,double y)=>new(r*Sin(a),y,r*Cos(a));
            for(int k=0;k<count;k++)
            {
                double a=k*Tau/count;
                if(gates.Any(g=>Cos(g-a)>.925))continue;
                var start=Rim(a-PI/count,.454);
                var end=Rim(a+PI/count,.454);
                m.Box(start.X,.252,start.Z,.078,.502,.078,Brass);
                m.Box((start.X+end.X)/2,.455,(start.Z+end.Z)/2,.989,.065,.067,Gold,k*15);
                if(finest && k%3==0)m.Box(start.X,.536,start.Z,.115,.162,.112,light);
                if(gates.Any(g=>Cos(g-a-Tau/count)>.925))m.Box(end.X,.252,end.Z,.078,.502,.078,Brass);
            }
            m.Box(0,.019,2.48,1.4,.027,2.053,Steel);
            for(int i=0;i<5;i++)
            {
                double z=1.633+i*.392;
                m.Box(0,.038,z,1.286,.022,.051,Slate);
            }
            foreach(int sign in Signs)
            {
                m.Box(sign*.68,.054,2.54,.078,.045,1.95,Gold);
                m.Box(sign*.579,.069,3.26,.098,.042,.366,Cyan);
            }
        }

        private void Cap()
        {
            m.Box(0,1.12,0,1.43,2.24,1.36,Steel);
            m.Box(0,1.12,.7,1.24,1.93,.13,Brass);
            m.Box(0,.96,.8,.94,1.87,.085,Coal);
            foreach(int sign in Signs)
            {
                m.Box(sign*.23,.936,.857,.421,1.79,.056,Teal);
                m.Box(sign*.23,1.332,.892,.235,.493,.052,light);
                m.Box(sign*.23,.492,.895,.257,.588,.061,Steel);
                m.Box(sign*.598,1,.832,.086,1.938,.142,Bronze);
                foreach(int end in Signs)
                    m.Rod(new(sign*.784,2.39,end*.784),new(sign*.267,3.39,end*.267),.045,Gold,4);
            }
            m.Box(0,.079,1.095,1.31,.152,.48,Brass);
            m.Box(0,.078,1.449,1.43,.083,.228,Bronze);
            m.Box(0,1.98,.86,.77,.12,.13,Cyan);
            m.Box(0,2.26,0,1.61,.25,1.62,Gold);
            m.Cyl(0,2.87,0,1.12,1.01,trim,4,.39,45);
            m.Cyl(0,3.388,0,.44,.094,Gold,8);
            m.Cyl(0,3.51,0,.34,.31,light,8);
            m.Cyl(0,3.84,0,.46,.43,Brass,8,.04);
            if(!finest)return;
            m.Cyl(0,4.58,0,.056,1.3,Gold,5);
            m.Ball(0,5.2,0,.14,.14,.14,Cyan,6);
        }

        private void Lift()
        {
            double depth=ground?pivot.Y:SpirePlan.Step;
            double bottom=-depth+(ground?.54:0),top=-1.28;
            double h=top-bottom,mid=(bottom+top)*.5;
            if(ground)
            {
                m.Box(0,bottom-.32,0,3.22,.64,3.22,Steel);
                m.Box(0,bottom,0,3.14,.15,3.14,Brass);
                foreach(int sign in Signs)
                {
                    m.Box(sign*1.24,bottom+1,0,.41,2,1.91,Coal);
                    m.Box(sign*1.24,bottom+1,.99,.16,1.7,.13,light);
                }
            }
            m.Box(0,mid,0,1.25,h,1.21,Coal);
            foreach(int sign in Signs)
            {
                m.Box(sign*.675,mid,-.62,.21,h,.24,Bronze);
                m.Box(sign*.675,mid,.65,.23,h,.25,Brass);
                m.Box(sign*.56,mid,.91,.12,h,.20,Gold);
                m.Box(sign*.5,mid,-.78,.16,h,.14,trim);
                m.Box(sign*.75,mid,0,.095,h,.11,Cyan);
                for(int k=0;k<3;k++)
                {
                    double start=k%2==0?-.63:.63;
                    m.Rod(new(sign*.78,bottom+h*k/3,start),new(sign*.78,bottom+h*(k+1)/3,-start),.091,Steel,4);
                }
            }
            m.Box(0,bottom+.18,0,1.64,.35,1.58,Bronze);
            m.Box(0,top-.22,0,1.71,.43,1.68,Gold);
            // 独立轿厢只在两站之间往复。顶点与下层站台间的行程已扣除门架及轿厢尺寸。
            var cabin=Part();
            cabin.Box(0,0,1.09,.96,1.31,.75,trim);
            cabin.Box(0,.11,1.09,.99,.54,.8,light);
            cabin.Box(0,.11,1.51,.081,.56,.05,Coal);
            foreach(int sign in Signs)cabin.Box(0,sign*.65,1.09,1.04,.131,.84,Brass);
            scene.Move(cabin,c=>new TranslateTransform3D(0,mid+(h/2-.94)*Cos(c.TrainTime*.88+id*1.37),0));
        }
    }
}
