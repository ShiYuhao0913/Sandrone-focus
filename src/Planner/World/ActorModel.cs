using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Atelier;

// 只读取角色显示所需的 PMX 数据。贴图必须在同一素材目录内，不接受网络、绝对或上行路径。
internal sealed partial class WorkshopActor
{
    private readonly record struct Vertex(Point3D Position,Vector3D Normal,Point UV,int[] Bones,float[] Weights);
    private readonly record struct Part(string Name,string Texture,int First,int Count);
    private readonly record struct Bone(string Name,Point3D Center,int Parent);
    private sealed class Pmx(BinaryReader reader)
    {
        private byte[] header=[];
        private Encoding encoding=Encoding.Unicode;
        private byte Byte()=>reader.ReadByte();
        private float Float()
        {
            float value=reader.ReadSingle();
            if(!float.IsFinite(value) || Math.Abs(value)>100000)throw new InvalidDataException();
            return value;
        }
        private int Number(int limit)
        {
            int n=reader.ReadInt32();
            return n>=0 && n<=limit?n:throw new InvalidDataException();
        }
        private string Text()
        {
            int n=Number(65536);
            return encoding.GetString(reader.ReadBytes(n));
        }
        private void Skip(int n)=>reader.BaseStream.Seek(n,SeekOrigin.Current);
        private int Index(int type)=>header[type] switch
        {
            1=>type==2?Byte():reader.ReadSByte(),2=>type==2?reader.ReadUInt16():reader.ReadInt16(),
            4=>reader.ReadInt32(),_=>throw new InvalidDataException()
        };
        private Point3D Point3()=>new(Float(),Float(),-Float());
        public void Read(WorkshopActor actor,string folder)
        {
            if(reader.ReadInt32()!=0x20584D50 || Float() is <2 or >2.11f || Byte()!=8)throw new InvalidDataException();
            header=reader.ReadBytes(8);
            if(header[1]>4)throw new InvalidDataException();
            encoding=header[0]==0?Encoding.Unicode:Encoding.UTF8;
            for(int i=0;i<4;i++)Text();
            var vertices=new Vertex[Number(180000)];
            for(int i=0;i<vertices.Length;i++)
            {
                var position=Point3();
                var normal=(Vector3D)Point3();
                var uv=new Point(Float(),Float());
                Skip(16*header[1]);
                int type=Byte();
                int count=type switch{0=>1,1 or 3=>2,2 or 4=>4,_=>throw new InvalidDataException()};
                int[] bones=new int[count];
                float[] weights=new float[count];
                for(int j=0;j<count;j++)bones[j]=Index(5);
                if(count==1)weights[0]=1;
                else if(count==2){weights[0]=Float();weights[1]=1-weights[0];}
                else for(int j=0;j<count;j++)weights[j]=Float();
                if(type==3)Skip(36);
                Skip(4);
                vertices[i]=new(position,normal,uv,bones,weights);
            }
            int[] indices=new int[Number(800000)];
            for(int i=0;i<indices.Length;i++)indices[i]=Index(2);
            var textures=new string[Number(128)];
            for(int i=0;i<textures.Length;i++)textures[i]=Text();
            var parts=new List<Part>();
            int n=Number(256),offset=0;
            for(int i=0;i<n;i++)
            {
                string name=Text(); Text();Skip(12);
                var alpha=Float();
                Skip(49);
                int ix=Index(3);Index(3);Byte();
                if(Byte()==0)Index(3);else Byte();
                Text();
                int count=Number(indices.Length-offset);
                if(count%3!=0)throw new InvalidDataException();
                // 跳过 MMD 专用的叠加反光层，避免遮住眼睛和头发的底色。
                if(alpha>0 && ix>=0 && !name.EndsWith('+') && !name.EndsWith('内'))
                    parts.Add(new(name,textures[ix],offset,count));
                offset+=count;
            }
            Bone[] skeleton=new Bone[Number(4096)];
            for(int i=0;i<skeleton.Length;i++)
            {
                string name=Text();Text();
                skeleton[i]=new(name,Point3(),Index(5));
                Skip(4);
                var flags=reader.ReadUInt16();
                if((flags&1)!=0)Index(5);else Skip(12);
                if((flags&0x300)!=0){Index(5);Skip(4);}
                if((flags&0x400)!=0)Skip(12);
                if((flags&0x800)!=0)Skip(24);
                if((flags&0x2000)!=0)Skip(4);
                if((flags&0x20)!=0)
                {
                    Index(5);Skip(8);
                    int links=Number(512);
                    for(int j=0;j<links;j++){Index(5);if(Byte()!=0)Skip(24);}
                }
            }
            // 只取原模型的眨眼和嘴角表情，其他表情和物理、脚本均不求值。
            var blink=new Dictionary<int,Vector3D>();
            var smile=new Dictionary<int,Vector3D>();
            int morphs=Number(4096);
            for(int k=0;k<morphs;k++)
            {
                string name=Text();Text();Byte();
                if(Byte()!=1)break;
                int changes=Number(vertices.Length);
                var target=name switch{"まばたき"=>blink,"口角上げ"=>smile,_=>null};
                if(target==null)Skip(changes*(header[2]+12));
                else for(int j=0;j<changes;j++)target[Index(2)]=(Vector3D)Point3();
                if(smile.Count>0 && blink.Count>0)break;
            }
            actor.Build(vertices,indices,parts,skeleton,folder,blink,smile);
        }
    }
    public static WorkshopActor? Load(string file)
    {
        try
        {
            using var reader=new BinaryReader(File.OpenRead(file));
            if(reader.BaseStream.Length>48*1024*1024)return null;
            var actor=new WorkshopActor();
            new Pmx(reader).Read(actor,Path.GetDirectoryName(Path.GetFullPath(file))!);
            actor.Pose("idle",0);
            return actor;
        }
        catch(Exception ex) when(ex is not OutOfMemoryException){return null;}
    }

    private static Material Paint(string folder,string texture)
    {
        var path=Path.GetFullPath(texture,folder);
        if(Path.IsPathRooted(texture) || !path.StartsWith(Path.TrimEndingDirectorySeparator(folder)+Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase) || !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase)
            || new FileInfo(path).Length>20_000_000)throw new InvalidDataException();
        using var stream=File.OpenRead(path);
        var image=new BitmapImage();
        image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
        image.StreamSource=stream;
        image.DecodePixelWidth=texture.Contains('目')?256:768;
        image.EndInit();image.Freeze();
        var brush=new ImageBrush(image)
        {
            TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,
            Viewport=new(0,0,1,1),Stretch=Stretch.Fill
        };
        brush.Freeze();
        // 贴图已烘焙明暗，自发光保留夜景面部细节，漫反射接受房间的局部色温。
        var light=new MaterialGroup();
        bool face=texture.Contains('颜') || texture.Contains('目');
        light.Children.Add(new DiffuseMaterial(brush){Color=face?Color.FromRgb(26,25,21):Color.FromRgb(94,90,91),
            AmbientColor=Color.FromRgb(42,42,48)});
        light.Children.Add(new EmissiveMaterial(brush){Color=face?Color.FromRgb(218,210,206):Color.FromRgb(176,175,179)});
        light.Freeze();return light;
    }
}
