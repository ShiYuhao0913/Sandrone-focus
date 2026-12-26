using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class WorkshopActor
{
    public Model3DGroup Root {get;}=new();
    public Point3D CupCenter {get;private set;}
    private enum Joint {Base,Head,Spine,ArmL,ElbowL,HandL,ThighL,KneeL,FootL,ArmR,ElbowR,HandR,ThighR,KneeR,FootR}
    private static readonly Dictionary<string,Joint> Controls=new()
    {
        ["頭"]=Joint.Head,["首"]=Joint.Head,["上半身"]=Joint.Spine,
        ["左腕"]=Joint.ArmL,["左腕補助"]=Joint.ArmL,["左ひじ"]=Joint.ElbowL,["左ひじ補助"]=Joint.ElbowL,["左手首"]=Joint.HandL,
        ["右腕"]=Joint.ArmR,["右腕補助"]=Joint.ArmR,["右ひじ"]=Joint.ElbowR,["右ひじ補助"]=Joint.ElbowR,["右手首"]=Joint.HandR,
        ["左足"]=Joint.ThighL,["左足D"]=Joint.ThighL,["左ひざ"]=Joint.KneeL,["左ひざD"]=Joint.KneeL,["左足首"]=Joint.FootL,["左足首D"]=Joint.FootL,
        ["右足"]=Joint.ThighR,["右足D"]=Joint.ThighR,["右ひざ"]=Joint.KneeR,["右ひざD"]=Joint.KneeR,["右足首"]=Joint.FootR,["右足首D"]=Joint.FootR
    };
    private readonly MatrixTransform3D[] joints=Enum.GetValues<Joint>().Select(_=>new MatrixTransform3D()).ToArray();
    private readonly Point3D[] pivot=new Point3D[Enum.GetValues<Joint>().Length];
    private readonly List<(MeshGeometry3D mesh,Vertex[] data)> flexible=[];
    private readonly List<(MeshGeometry3D mesh,Point3D[] rest,Vector3D[] blink,Vector3D[] smile)> expressions=[];
    private double lastBlink,lastSmile;
    private WorkshopActor(){}
    private void Build(Vertex[] vertices,int[] indices,List<Part> materials,Bone[] skeleton,string folder,
        Dictionary<int,Vector3D> blink,Dictionary<int,Vector3D> smile)
    {
        var floor=vertices.Min(v=>v.Position.Y);
        var height=vertices.Max(v=>v.Position.Y)-floor;
        if(height<.1 || materials.Count==0)throw new InvalidDataException();
        Point3D Normalize(Point3D p)=>new(p.X/height,(p.Y-floor)/height,p.Z/height);
        var channels=new int[skeleton.Length];
        var bound=new HashSet<Joint>();
        for(int i=0;i<channels.Length;i++)
        {
            int current=i;
            for(int hops=0;hops<64 && current>=0;hops++)
            {
                if(Controls.TryGetValue(skeleton[current].Name,out var joint))
                {
                    channels[i]=(int)joint;
                    if(bound.Add(joint))pivot[(int)joint]=Normalize(skeleton[current].Center);
                    break;
                }
                current=skeleton[current].Parent;
            }
        }
        if(bound.Count+1!=joints.Length)throw new InvalidDataException();
        // 同一控制骨的多段辅助权重先合并。刚性三角形走 WPF 变换，仅在关节过渡带重算顶点。
        int[] rigid=new int[vertices.Length];
        for(int i=0;i<vertices.Length;i++)
        {
            var v=vertices[i];
            int n=0;
            for(int j=0;j<v.Bones.Length;j++)
            {
                if(v.Bones[j]<0 || v.Weights[j]<=0)continue;
                int joint=channels[v.Bones[j]];
                int existing=Array.IndexOf(v.Bones,joint,0,n);
                if(existing>=0)v.Weights[existing]+=v.Weights[j];
                else {v.Bones[n]=joint;v.Weights[n++]=v.Weights[j];}
            }
            float total=0;
            for(int j=0;j<n;j++)total+=v.Weights[j];
            if(n==0){n=1;v.Bones[0]=0;total=v.Weights[0]=1;}
            for(int j=0;j<n;j++)v.Weights[j]/=total;
            for(int j=n;j<v.Bones.Length;j++)v.Weights[j]=0;
            rigid[i]=n==1?v.Bones[0]:-1;
            vertices[i]=v with{Position=Normalize(v.Position)};
        }

        var groups=new Dictionary<(string texture,int bone),List<int>>();
        foreach(var m in materials)
        {
            for(int i=m.First;i<m.First+m.Count;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                int bone=rigid[a]==rigid[b] && rigid[a]==rigid[c]?rigid[a]:-1;
                if(!groups.TryGetValue((m.Texture,bone),out var faces))groups[(m.Texture,bone)]=faces=[];
                // 转换坐标系时反转 Z，也要反转面绕序，避免正面使用背面的照明。
                faces.Add(a);faces.Add(c);faces.Add(b);
            }
        }
        var palette=new Dictionary<string,Material>();
        foreach(var (key,faces) in groups)
        {
            if(!palette.TryGetValue(key.texture,out var paint))palette[key.texture]=paint=Paint(folder,key.texture);
            var map=new Dictionary<int,int>();
            var local=new List<Vertex>();
            var triangles=new Int32Collection(faces.Count);
            foreach(int id in faces)
            {
                if(!map.TryGetValue(id,out int index)){map[id]=index=local.Count;local.Add(vertices[id]);}
                triangles.Add(index);
            }
            var uv=new PointCollection(local.Select(v=>v.UV));uv.Freeze();triangles.Freeze();
            var mesh=new MeshGeometry3D
            {
                Positions=new Point3DCollection(local.Select(v=>v.Position)),
                Normals=new Vector3DCollection(local.Select(v=>v.Normal)),
                TextureCoordinates=uv,TriangleIndices=triangles
            };
            var model=new GeometryModel3D(mesh,paint){BackMaterial=paint};
            if(key.bone>=0)
            {
                if(key.bone==(int)Joint.Head && map.Keys.Any(id=>blink.ContainsKey(id) || smile.ContainsKey(id)))
                {
                    var close=new Vector3D[local.Count];var lift=new Vector3D[local.Count];
                    foreach(var (id,localId) in map)
                    {
                        close[localId]=blink.GetValueOrDefault(id)/height;
                        lift[localId]=smile.GetValueOrDefault(id)/height;
                    }
                    expressions.Add((mesh,mesh.Positions.ToArray(),close,lift));
                }
                else mesh.Freeze();
                model.Transform=joints[key.bone];
            }
            else flexible.Add((mesh,local.ToArray()));
            Root.Children.Add(model);
        }
    }
    private void Expression(double blink,double smile)
    {
        if(lastBlink==blink && lastSmile==smile)return;
        lastBlink=blink;lastSmile=smile;
        foreach(var e in expressions)
        {
            var positions=new Point3DCollection(e.rest.Length);
            for(int i=0;i<e.rest.Length;i++)positions.Add(e.rest[i]+e.blink[i]*blink+e.smile[i]*smile);
            e.mesh.Positions=positions;
        }
    }
    private void Blend()
    {
        foreach(var (mesh,data) in flexible)
        {
            var points=new Point3DCollection(data.Length);
            var normals=new Vector3DCollection(data.Length);
            foreach(var v in data)
            {
                var p=new Vector3D();var normal=new Vector3D();
                for(int j=0;j<v.Bones.Length && v.Weights[j]>0;j++)
                {
                    var matrix=joints[v.Bones[j]].Matrix;
                    p+=(Vector3D)matrix.Transform(v.Position)*v.Weights[j];
                    normal+=matrix.Transform(v.Normal)*v.Weights[j];
                }
                points.Add((Point3D)p);normals.Add(normal);
            }
            mesh.Positions=points;mesh.Normals=normals;
        }
    }
}
