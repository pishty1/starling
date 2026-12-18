using System;
using System.IO;

// Raw JPL DE440s type 2 segments in TDB seconds from J2000.
// Clenshaw evaluation preserves kilometres through origin changes.
public static class PlanetKernel
{
    sealed class Segment
    {
        readonly double start,step;
        readonly int n;
        readonly double[] data;
        public Segment(BinaryReader b)
        {
            start=b.ReadDouble();step=b.ReadDouble();
            n=b.ReadInt32();int rows=b.ReadInt32();
            data=new double[rows*n];
            Buffer.BlockCopy(b.ReadBytes(8*data.Length),0,data,0,8*data.Length);
        }
        double Axis(int i,int count,double t)
        {
            double a=0,b=0;
            for(int j=i+count-1;j>i;j--){double v=data[j]+2*t*a-b;b=a;a=v;}
            return data[i]+t*a-b;
        }
        public SpaceVector At(double seconds)
        {
            double time=seconds+2019.5*SolarSystem.Day;
            int i=(int)Math.Floor((time-start)/step)*n,k=(n-2)/3;
            if(i<0 || i>=data.Length)throw new ArgumentOutOfRangeException(nameof(seconds));
            double u=(time-data[i])/data[i+1];
            return new SpaceVector(Axis(i+2,k,u),Axis(i+2+k,k,u),Axis(i+2+2*k,k,u));
        }
    }
    static readonly Segment[] segments=Load();
    static Segment[] Load()
    {
        var table=new Segment[400];
        using var reader=new BinaryReader(new MemoryStream(Voyage.Read<UnityEngine.TextAsset>("Planets").bytes));
        while(reader.BaseStream.Position<reader.BaseStream.Length)table[reader.ReadInt32()]=new Segment(reader);
        return table;
    }
    public static SpaceVector Lunar(double t)=>segments[301].At(t)-segments[399].At(t);
    public static SpaceVector SunRelative(int body,double t)
    {
        if(body==399)return segments[3].At(t)+segments[399].At(t)-segments[10].At(t);
        return segments[body].At(t)-segments[10].At(t);
    }
    public static SpaceVector Planet(int index,double t)
    {
        if(index==2)return SolarSystem.Position(399,t);
        if(index==5)return SolarSystem.Position(699,t);
        return SunRelative(index+1,t);
    }
    public static SpaceVector Velocity(int index,double t)=>(Planet(index,t+60)-Planet(index,t-60))*(1.0/120);
}
