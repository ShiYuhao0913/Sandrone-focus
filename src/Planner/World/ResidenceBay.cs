using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class CityScene
{
    // 剖面用开放式蓝图台标注预留位置，空位的点击编号与建成房间分开。
    private void VacantBay(int slot,bool ceiling)
    {
        const string steel="#283D4C",slate="#315363",brass="#B58348",gold="#E3B268",line="#56868B";
        string light=Night?"!#6AEDD7":"!#B0F1DE";
        var m=Batch(800+slot);
        m.Origin=RoomOrigin(slot);
        int side=slot%2==0?-1:1;
        m.Box(0,-.282,0,10.08,.472,7.64,steel);
        m.Box(0,-.349,0,10.14,.071,7.701,brass);
        m.Box(0,-.149,0,10.281,.054,7.794,gold);
        m.Box(0,-.026,0,10.04,.056,7.59,slate);
        for(int i=-6;i<=6;i++)m.Box(i*.72,.008,0,.017,.01,6.48,line);
        for(int j=-4;j<=4;j++)m.Box(0,.008,j*.72,9.36,.01,.017,line);
        foreach(int sign in new[]{-1,1})
        {
            m.Box(4.68*sign,.014,0,.045,.021,6.48,brass);
            m.Box(0,.014,3.24*sign,9.36,.021,.045,brass);
            for(int j=-4;j<=4;j++)
            {
                m.Cyl(j*1.113,.39,3.55*sign,.038,.78,brass,6);
                m.Box(j*1.113,.201,3.55*sign,.115,.214,.115,steel);
            }
            m.Box(0,.789,sign*3.55,9.05,.064,.072,gold);
            m.Box(0,.19,sign*3.55,9.05,.086,.086,brass);
            m.Box(4.846*side,.334,sign*3.598,.308,.68,.304,steel);
            m.Box(4.846*side,.705,sign*3.598,.331,.088,.327,gold);
        }
        m.Box(side*4.845,.79,0,.081,.086,7.267,gold);
        // 单层剖切时也切掉上层梁架，避免挡住用于选址的「＋」。
        if(ceiling)
        {
            // 立柱抵到上一层楼板下缘，斜撑靠两侧，不穿过中央选址标记。
            foreach(int end in new[]{-1,1})
            {
                double z=end*3.581;
                m.Box(0,4.01,z,10.088,.332,.251,steel);
                m.Box(0,3.852,z,10.072,.071,.287,brass);
                foreach(int edge in new[]{-1,1})
                {
                    double x=edge*4.851;
                    m.Cyl(x,2.007,z,.128,4.014,steel,8);
                    foreach(double y in new[]{.118,.771,2.974,3.792})
                    {
                        m.Cyl(x,y,z,.185,.176,brass,8);
                        m.Cyl(x,y+.072,z,.189,.046,gold,8);
                    }
                    m.Rod(new(x,2.911,z),new(edge*3.439,3.984,z),.101,steel,6);
                    m.Rod(new(x,2.982,z+.081),new(edge*3.478,3.989,z+.081),.038,brass,6);
                }
                m.Rod(new(side*4.851,.786,z),new(side*4.851,3.983,0),.073,brass,6);
            }
            m.Box(side*4.849,4.019,0,.221,.307,7.345,steel);
        }
        // 金属底座上的垂直圆牌在平视下也可辨认，俯视时保留台面十字。
        m.Cyl(0,.086,0,1.56,.159,steel,24);
        m.Torus(0,.177,0,1.446,.037,gold,1,32,5);
        m.Cyl(0,.206,-.423,.562,.166,brass,12,.367);
        m.Cyl(0,.481,-.423,.105,.499,steel,8);
        m.Rod(new(0,1.47,-.539),new(0,1.47,-.362),.944,steel,32);
        m.Torus(0,1.47,-.351,.91,.061,gold,2,32,5);
        m.Torus(0,1.47,-.351,.743,.022,line,2,28,4);
        m.Box(0,1.47,-.321,.134,1.059,.076,light);
        m.Box(0,1.47,-.321,1.059,.134,.076,light);
        m.Box(0,.185,.527,.115,.03,.84,light);
        m.Box(0,.185,.527,.84,.03,.115,light);
    }
}
