using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Spaceport
{
    static readonly Color aluminum=new(.65f,.71f,.76f),rubber=new(.045f,.07f,.11f),
        blue=new(.04f,.38f,.58f),beaconRed=new(1,.12f,.03f,0);
    void Pipe(Vector3 a,Vector3 b,float r,Color c,int sides=8)
    {
        var axis=(b-a).normalized;
        var x=Vector3.Cross(axis,Abs(axis.z)>.94f?Vector3.up:Vector3.forward).normalized;
        var z=Vector3.Cross(axis,x);
        int start=vertices.Count;
        for(int j=0;j<sides;j++){
            float t=j*2*PI/sides;
            var dir=r*(Cos(t)*x+Sin(t)*z);
            vertices.Add(a+dir);vertices.Add(b+dir);
            colors.Add(c);colors.Add(c);
            int i=start+2*j,n=start+2*((j+1)%sides);
            triangles.AddRange(new[]{i,n,i+1,n,n+1,i+1});
            if(j>0 && j<sides-1)triangles.AddRange(new[]{start,n,i,start+1,i+1,n+1});
        }
    }
    void ArmDetails(int s)
    {
        for(int j=0;j<3;j++){
            float y=.28f+j*.34f;
            Pipe(new(0,y,.55f),new(8.3f*s,y,.55f),.116f,j==0?blue:j==1?red:aluminum);
            for(int k=0;k<8;k++)Pipe(new((k+.3f)*s,y,.55f),new((k+.39f)*s,y,.55f),.143f,dark);
        }
        for(int j=0;j<3;j++){
            float y=1.69f+.42f*j;
            Box(4.2f*s,y,-.68f,8.4f,.043f,.05f,rail);
        }
        for(int j=0;j<9;j++){
            Box(j*s,2.1f,-.68f,.054f,.91f,.055f,rail);
            Box(j*s,1.52f,-.8f,.29f,.33f,.06f,dark);
            for(int k=-1;k<=1;k+=2)Pipe(new(j*s+.08f*k,1.51f,-.84f),new(j*s+.08f*k,1.51f,-.9f),.046f,aluminum,6);
        }
        for(int i=0;i<2;i++){
            float x=s*(8.65f+(i==0?-.47f:.47f));
            Box(x,.62f,-.994f,.055f,2.13f,.08f,aluminum);
            for(int j=0;j<7;j++)Box(x,.33f*j-.31f,-1.05f,.055f,.06f,.04f,rubber);
        }
        for(int j=0;j<16;j++){
            Vector3 Hose(float t)=>new(s*(1.5f+6.8f*t),-.26f-1.33f*Sin(t*PI),-.52f);
            Pipe(Hose(j/16f),Hose((j+1)/16f),.094f,j%4==0?rail:rubber);
        }
        Pipe(new(8.65f*s,2.04f,0),new(8.65f*s,2.28f,0),.13f,beaconRed);
    }
#if UNITY_EDITOR
    public static void BakeSurface(System.Action<string,Mesh> save)
    {
        var p=new Spaceport();
        void Save(string name)=>save(name,p.Collect(name));
        p.Complex();Save("Launch complex");
        p.Harbour();Save("Coast");
        p.Hardstand();Save("Apron");
        p.Services();Save("Pipework");
        p.Rover();Save("Crawler");
        p.Light();Save("Floodlight");
    }
    void Harbour()
    {
        // Service road, breakwater, assembly hall, tanks and container cranes.
        Box(0,-1.28f,64,359,2,282,steel);
        Box(0,-.13f,161,355,.12f,14,dark);
        for(int j=0;j<45;j++)Box(j*8-176,-.06f,161,4,.048f,.19f,white);
        for(int s=-1;s<=1;s+=2){
            float x=s*119;
            Box(x,15,114,56,31,65,aluminum);
            Box(x,14,81,34,28,2,dark);
            Box(x,13,79,31,26,2,steel);
            Box(x,31,114,58,1.1f,67,white);
            for(int i=0;i<14;i++)Box(x,1+i*1.92f,77.9f,30,.18f,.2f,dark);
            for(int i=0;i<8;i++){
                Box(x-23+i*6.5f,30,80,5.4f,1.2f,1,glass);
                float tx=s*(35+14*i);
                Pipe(new(tx,0,-27),new(tx,13+i%3*3,-27),5.8f,aluminum,16);
                Pipe(new(tx,8,-27),new(tx,9,-27),5.86f,blue,16);
            }
            for(int j=0;j<3;j++){
                x=s*(30+j*53);
                for(int i=-1;i<2;i+=2){
                    Beam(new(x+8*i,0,186),new(x+2*i,29,186),1.4f,red);
                    Beam(new(x+2*i,29,186),new(x+18*s,23,186),.46f,steel);
                    Box(x+i*8,1,186,4,2,7,dark);
                }
                Box(x,23,186,43,1.2f,2,red);
                Box(x,21.65f,186,43,.26f,1.45f,steel);
                for(int i=-10;i<=10;i++){
                    float tip=x+i*2;
                    Beam(new(tip-.86f,21.65f,184.95f),new(tip+.86f,23,184.95f),.24f,red);
                }
                Box(x-18*s,22,186,5,3.5f,4,rail);
                Box(x-18*s,22.4f,183.96f,4,1.35f,.18f,dark);
                Box(x,30,186,.48f,.7f,.48f,beaconRed);
                Box(x+13*s,16,186,.12f,14,.12f,steel);
                Box(x+13*s,9,186,3,1,2,rail);
            }
            for(int i=0;i<24;i++){
                x=s*(20+i%6*9);
                Box(x,1.28f+(i/12)*2.68f,171+(i/6%2)*3.4f,8.7f,2.65f,3,i%3==0?red:i%4==1?blue:steel);
            }
        }
    }
    void Hardstand()
    {
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<32;j++){
                float z=23+3.8f*j;
                Box(s*6,.218f,z,.48f,.045f,1.5f,rail);
                Box(s*8,.23f,z,.31f,.09f,.25f,lamp);
            }
            for(int j=0;j<13;j++){
                float x=s*(1.3f+j*1.12f);
                Beam(new(x,6.25f,13.7f),new(x+s*.85f,6.25f,15.6f),.32f,rail,.04f);
                Box(x,6.25f,16,.85f,.07f,.55f,rubber);
                for(int k=0;k<5;k++)Box(x+.17f*(k-2),6.3f,16,.041f,.04f,.52f,aluminum);
            }
            for(int j=0;j<4;j++){
                float x=s*(20+j*6),z=49+j*4;
                Pipe(new(x,0,z),new(x,10,z),3.58f,white,14);
                Pipe(new(x,7,z),new(x,8,z),3.62f,red,14);
                for(int k=0;k<4;k++)Pipe(new(x,k*2.28f,z),new(x,k*2.28f+.14f,z),3.64f,steel,14);
                Pipe(new(x,11,z-9),new(x,.35f,z-9),.25f,aluminum);
                Box(x,.15f,z-4.5f,1.6f,.4f,10,dark);
            }
            for(int i=0;i<6;i++){
                float x=s*(38+i*10),z=115+i*14;
                Box(x,4.7f,z-8.1f,13,9.5f,.44f,dark);
                for(int j=0;j<7;j++)Box(x,.8f+j*1.28f,z-8.4f,12,1.15f,.28f,aluminum);
                for(int j=-3;j<=3;j++)Box(x+j*2,9.8f,z-8.5f,.88f,.15f,.28f,lamp);
            }
        }
    }
    void Services()
    {
        for(int s=-1;s<=1;s+=2){
            for(int k=0;k<4;k++){
                float x=s*(11.42f+.72f*k);
                Pipe(new(x,0,11.4f),new(x,32,11.4f),.24f,k==1?blue:k==2?red:aluminum);
                for(int j=0;j<16;j++)Pipe(new(x,j*2,11.4f),new(x,j*2+.15f,11.4f),.29f,steel);
                Pipe(new(x,6.72f,11.4f),new(x,6.72f,16),.22f,steel);
            }
            for(int j=0;j<89;j++)Box(s*15.65f,2+j*.35f,11.31f,.82f,.056f,.071f,aluminum);
            for(int j=-1;j<=1;j+=2)Box(s*(15.65f+j*.42f),17.4f,11.31f,.066f,31.8f,.1f,rail);
            for(int k=0;k<8;k++){
                Box(s*13,1+k*5,11.02f,4.4f,.2f,.2f,rubber);
                Box(s*13,.97f+k*5,10.9f,1.66f,.11f,.09f,lamp);
                for(int j=0;j<6;j++)Box(s*(11+j*.76f),k*5-.4f,11.37f,.4f,.26f,.33f,steel);
            }
        }
    }
    void Rover()
    {
        Box(0,.85f,0,2.65f,.73f,6,dark);
        Box(0,1.5f,0,2.62f,.73f,6,rail);
        Box(0,2.33f,-1.8f,2.49f,1.14f,2.12f,rubber);
        Box(0,2.37f,-2.88f,2.32f,.92f,.12f,glass);
        Box(0,2.96f,-1.8f,2.66f,.16f,2.34f,white);
        Box(0,3.18f,-1.8f,.68f,.25f,.28f,beaconRed);
        Pipe(new(0,2.05f,-.64f),new(0,2.05f,2.72f),.88f,white,12);
        for(int s=-1;s<=1;s+=2){
            for(int i=-1;i<=1;i++)Pipe(new(s*1.11f,.5f,i*2.2f),new(s*1.51f,.5f,i*2.2f),.56f,rubber,10);
            Box(s*.94f,1.45f,-3.05f,.44f,.23f,.12f,lamp);
        }
    }
    void Light()
    {
        Box(0,2.6f,0,.18f,5.3f,.18f,steel);
        Box(0,.5f,0,.6f,1.1f,.6f,rail);
        Box(0,5.2f,0,1.6f,.72f,.24f,dark);
        for(int j=-1;j<=1;j++)Box(.49f*j,5.2f,-.14f,.39f,.54f,.09f,lamp);
    }
#endif
}
