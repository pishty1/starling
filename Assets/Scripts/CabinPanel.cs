using UnityEngine;

public sealed partial class Helm
{
    public readonly CabinAtmosphere Cabin;
    public void MoveCabin(float dt)=>Cabin.Update(Trip,dt,Muted);

    void CabinCommands()
    {
        Button(Key.Visor,"VISOR",Cabin.Visor?Lilac:Navy,!Cabin.Visor);
        Button(Key.Defrost,"DEFROST",Cabin.Heater?Peach:Navy,!Cabin.Heater);
        Button(Key.Light,"LAMPS",Trip.Dim?Navy:Gold,Trip.Dim);
    }

    void CabinStrip(bool flight)
    {
        if(flight){
            depth=-.031f;
            var m=Trip.Mission;
            for(int i=0;i<2;i++){
                Vector2 centre=new(480+.5f/Pixel,200+(i==0?-.103f:.103f)/Pixel);
                float value=i==0?(m.Active?m.Thrust:Ship.Drive):(m.Passage?m.Temperature:Ship.Heat)*.01f;
                Spot(centre,49,Ink);Ring(centre,47,1.6f,Gold);
                Vector2 Tip(float fraction,float r){
                    float a=Mathf.Lerp(-2.26f,2.26f,fraction);
                    return centre+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*r;
                }
                for(int j=0;j<=24;j++)Line(Tip(j/24f,j%4==0?32:37),Tip(j/24f,42),j%4==0?2.6f:1.3f,j>19?Peach:White);
                Text(i==0?"THR":"TEMP",centre.x,centre.y+18,11,Ice,true);
                Line(centre,Tip(value,38),3.8f,Peach);
                Spot(centre,6,Gold);Spot(centre,3,Ink);
            }
        }
        depth=0;
    }
}
