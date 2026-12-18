using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static partial class CabinReview
{
    const string Pending="Starling.Review";
    const string Output="Builds/Views";
    static double deadline;
    static string error;
    static Starling pilot;
    static bool reviewing;
    public static void Run()
    {
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene("Assets/Scenes/Starling.unity");
        SessionState.SetBool(Pending,true);
        Register();
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
    [InitializeOnLoadMethod]
    static void Register()
    {
        if(!SessionState.GetBool(Pending,false))return;
        deadline=EditorApplication.timeSinceStartup+360;
        EditorApplication.update-=Frame;
        EditorApplication.update+=Frame;
        Application.logMessageReceived+=OnLog;
    }
    static void OnLog(string message,string trace,LogType severity)
    {
        if(severity==LogType.Exception||severity==LogType.Error||severity==LogType.Assert)error??=message;
    }
    static void Frame()
    {
        if(EditorApplication.timeSinceStartup>deadline){End("Review timed out");return;}
        if(reviewing || !EditorApplication.isPlaying)return;
        pilot=Object.FindAnyObjectByType<Starling>();
        if(!pilot||pilot.Panel==null){if(error!=null)End(error);return;}
        reviewing=true;
        pilot.StartCoroutine(Check());
    }
    static void End(string failure)
    {
        SessionState.EraseBool(Pending);
        EditorApplication.update-=Frame;
        Application.logMessageReceived-=OnLog;
        if(failure==null)Debug.Log("PASS | Starling cabin, control surface, press gating and eight stops");
        else Debug.LogError("FAIL | "+failure);
        EditorApplication.Exit(failure==null?0:1);
    }
    static void Expect(bool pass,string message){if(!pass)throw new Exception(message);}
    static void CheckTracking()
    {
        var eye=pilot.Eyes.transform;
        var space=eye.parent;
        var origin=space.parent;
        var initial=space.localPosition;
        var start=eye.localPosition;
        var facing=eye.localRotation;
        void Tick(int n,bool tracked=true){for(int i=0;i<n;i++)pilot.UpdateSeat(tracked,1f/72);}
        foreach(var seat in new[]{CrewSeat.Systems,CrewSeat.Flight})
        {
            pilot.TakeSeat(seat);
            pilot.ResetSeat();
            space.localPosition=Vector3.up*1.35f;
            eye.localRotation=Quaternion.Euler(80,178,0);
            Tick(60);
            Expect(!pilot.Ready,"Calibrated looking down");
            eye.localRotation=Quaternion.Euler(8,178,0);
            for(int i=0;i<60;i++){eye.localPosition+=Vector3.up*.01f;Tick(1);}
            Expect(!pilot.Ready,"Calibrated in motion");
            Tick(20);Tick(1,false);Tick(25);
            Expect(!pilot.Ready,"Tracking interruption ignored");
            Tick(30);
            var anchor=pilot.Panel.Anchor;
            Expect(pilot.Ready && Vector3.Distance(eye.position,anchor.position)<.001f &&
                Vector3.Dot(eye.forward,anchor.forward)>.98f,"Seat position or yaw incorrect");
            eye.localPosition+=Vector3.down*.2f;Tick(80);
            Expect(Mathf.Abs(eye.position.y-anchor.position.y+.2f)<.001f,"Normal lean cancelled");
            var oldYaw=origin.rotation;
            eye.localRotation=Quaternion.Euler(0,0,0);
            eye.localPosition+=Vector3.right;
            Tick(300);Tick(90,false);Tick(300);
            Expect(pilot.Ready && Quaternion.Angle(origin.rotation,oldYaw)<.1f &&
                Vector3.Distance(eye.position,anchor.position)>.9f,"Aft look moved seat");
            eye.localPosition-=Vector3.right;
            eye.localRotation=Quaternion.Euler(8,178,0);
            pilot.ResetSeat();
            space.localPosition=initial;Tick(30);
            Expect(!pilot.Ready,"Tracking origin change missed");
            Tick(50);
            Expect(pilot.Ready && Vector3.Distance(eye.position,anchor.position)<.001f,"Below seat after resume");
            foreach(float x in new[]{358f,602f,475f})
            foreach(float y in new[]{91f,156f,287f})
            {
                var p=new Vector2(x,y);
                var panel=pilot.Panel;
                var touch=panel.Surface.TransformPoint(Helm.Local(p));
                var shoulder=anchor.TransformPoint(new Vector3(x<480?-.17f:.17f,-.2f,0));
                Expect(Vector3.Distance(shoulder,touch)<.7f &&
                    (panel.Aim(new Ray(eye.position,touch-eye.position))-p).magnitude<.1f,"Rail reach or aim");
            }
            origin.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            eye.SetLocalPositionAndRotation(start,facing);
        }
        Debug.Log("PASS | Both seats, moving headset, lost tracking, yaw, lean, origin shift and mission reach");
    }
    static IEnumerator Check()
    {
        for(int i=0;i<6;i++)yield return null;
        var helm=pilot.Panel;
        var flight=pilot.Trip;
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-ice")>=0){
            SurfaceStream.AsyncReview=true;
            flight.BeginMission();
            flight.BeginMission(false);
            flight.Mission.Clock=132;
            flight.Mission.Gate=2;
            float deadline=Time.realtimeSinceStartup+30;
            do{flight.Seek(102);yield return null;}
            while(flight.IceLayers!=16 && Time.realtimeSinceStartup<deadline);
            if(flight.IceLayers!=16 || flight.EarthLayers!=0){End("Asynchronous ice request or cancelled launch request failed");yield break;}
            flight.BeginMission();
            do{flight.Seek(102);yield return null;}
            while((flight.EarthLayers!=6 || flight.EarthMaps!=2) && Time.realtimeSinceStartup<deadline);
            if(flight.EarthLayers!=6 || flight.EarthMaps!=2 || flight.IceLayers!=0){End("Pad reload failed");yield break;}
            flight.Tour();
            MissionTrack.Schedule(18000);
            SurfaceStream.AsyncReview=false;
            if(flight.EarthLayers+flight.EarthMaps+flight.IceLayers!=0){End("Tour retained a surface layer");yield break;}
            Debug.Log("PASS | Asynchronous pad cancellation, 16 lunar layers, 6 port layers, 2 Earth maps and tour release");
        }
        try
        {
            Expect(pilot.Ready,"No pilot");
            if(pilot.HandsRig.Length>0)CheckTracking();
            foreach(float stop in new[]{72f,92f,112f,132f})
            {
                float h=Expedition.HeightAt(stop);
                Expect(Mathf.Abs(Expedition.HeightAt(stop-.02f)-h)<.00005f*(h+1) &&
                    Mathf.Abs(Expedition.HeightAt(stop+.02f)-h)<.00005f*(h+1),"Abrupt stop at "+stop);
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-ice")>=0)
            {
                flight.BeginMission(false);
                CheckTrack();CheckSolar();CheckOrbit();CheckLimb();
                foreach(int t in new[]{0,10,18,24,32,44,53,62,72,84,96,110,120,132})
                {
                    flight.Mission.Gear=t>112?1:0;flight.Mission.Clock=t;flight.Mission.Gate=t>112?2:t>72?1:0;
                    Snapshot("ice-"+t,102,0,6,67);
                    Snapshot("scope-"+t,102,0,0,39);
                }
                flight.Tour();flight.Seek(0);
                CheckNavigation();
                TestMission();
            }
            var gate=new PressGate();
            Expect(!gate.Update(0,false,true),"First frame contact");
            Expect(!gate.Update(-.06f,false,true) && gate.Update(-.006f,false,true),"Touch did not fire");
            Expect(!gate.Update(.001f,false,true),"Touch repeated");
            gate.Reset();
            Expect(!gate.Update(-.24f,true,false),"Pinch on tracking return");
            Expect(!gate.Update(-.24f,false,false) && gate.Update(-.24f,true,false),"Pinch did not fire");
            Expect(!gate.Update(-.24f,true,false),"Pinch repeated");
            foreach(var seat in new[]{CrewSeat.Systems,CrewSeat.Flight})
            {
                pilot.TakeSeat(seat);
                var eye=pilot.Eyes.transform.position;
                Expect(Mathf.Abs(eye.x-(seat==CrewSeat.Flight?-.5f:.5f))<.001f,"Seat centre");
                for(int i=1;i<=10;i++)
                {
                    var world=helm.Surface.TransformPoint(Helm.Center((Helm.Key)i));
                    var key=helm.At(helm.Aim(new Ray(eye,world-eye)));
                    Expect((int)key==i,"Touch surface or ray misaligned");
                    Expect(Vector3.Distance(eye,world)<.75f,"Unreachable button");
                }
                foreach(var command in new[]{Helm.Key.Visor,Helm.Key.Defrost,Helm.Key.Light}){
                    var point=Helm.Project(Helm.Center(command));
                    var world=helm.Surface.TransformPoint(Helm.Center(command));
                    Expect(Helm.Pane(point) && helm.ContactDepth(point)==0 && helm.At(helm.Aim(new Ray(eye,world-eye)))==command,"Cabin command alignment");
                    Expect(Vector3.Distance(eye,world)<.75f,"Cabin command reach");
                }
                Snapshot(seat.ToString(),0,0,15,76);
                Snapshot("overhead-"+seat,0,seat==CrewSeat.Flight?-54:54,-32,34);
                Snapshot(seat+"-glass",0,0,33,56);
                CheckSightlines(eye);
                Panorama(seat+"-160");
            }
            CalibrationReview.Run(pilot,name=>Snapshot(name,0,0,33,56));
            for(int i=0;i<=1200;i++){
                flight.Seek(Voyage.Period*i/1200);
                Expect(flight.Altitude>0 && flight.Progress>=-.001f && flight.Progress<1.001f,"Bad approach");
            }
            Expect(flight.Target==0,"Loop");
            for(int i=0;i<Voyage.Stops;i++)Snapshot("0"+i+"-"+Voyage.Names[i],i*Voyage.Leg);
            Snapshot("near",8);Snapshot("midway",17);Snapshot("side",20,-77,0);
            Snapshot("bunk",0,180,8,74,new Vector3(0,.05f,-.57f));
            Snapshot("glass",0,0,30,56);
            Snapshot("bridge",-2,0,9,71,new Vector3(0,.02f,-.31f));
            Snapshot("bow",0,0,7,73,new Vector3(0,.013f,-.397f));
            Snapshot("cabins",0,0,17,65,new Vector3(0,.29f,-1.21f));
            Snapshot("crew",0,180,21,79,new Vector3(0,.26f,.87f));
            Snapshot("desk",0,0,28,57,new Vector3(0,.13f,-.38f));
            Snapshot("helm",0,0,10,74,new Vector3(0,0,-.29f));
            Snapshot("profile",0,41,19,70,new Vector3(-1.06f,.18f,-.59f));
        }
        catch(Exception ex){End(ex.ToString());yield break;}
        foreach(var k in new[]{Helm.Key.Hold,Helm.Key.Next,Helm.Key.Back,Helm.Key.Light,Helm.Key.Hands,
            Helm.Key.Audio,Helm.Key.Fast,Helm.Key.Cruise,Helm.Key.Drift})
        {
            yield return new WaitForSecondsRealtime(.20f);
            try
            {
                Expect(helm.Press(k),"Unresponsive "+k);
                if(k==Helm.Key.Back||k==Helm.Key.Next){flight.Advance(.34f);flight.Advance(.34f);}
                if(k==Helm.Key.Hold)Expect(flight.Paused,"Hold");
                if(k==Helm.Key.Next)Expect(flight.Target==1,"Next");
                if(k==Helm.Key.Back)Expect(flight.Target==0,"Back");
                if(k==Helm.Key.Light){Expect(flight.Dim,"Lights"); Snapshot("dim",0);}
                if(k==Helm.Key.Hands){Expect(helm.Help,"Hands"); Snapshot("hands",0,0,30,56);}
                if(k==Helm.Key.Audio)Expect(helm.Muted,"Mute");
                if(k>=Helm.Key.Drift && k<=Helm.Key.Fast)Expect(flight.Speed==k-Helm.Key.Drift && !flight.Paused,"Speed");
            }
            catch(Exception ex){End(ex.ToString());yield break;}
        }
        if(error==null)
        {
            // Capture six real-time passages. Only the preview changes the viewing angle.
            yield return new WaitForSecondsRealtime(.3f);
            helm.Touch(0,Helm.Project(Helm.Center(Helm.Key.Swap)));
            if(!helm.SwapRequested){End("Swap touch missed");yield break;}
            // The editor can spend a whole frame compiling a new shader.
            // Check the transfer itself after LateUpdate has run.
            // Allow the delayed delta to reach the transfer animation after a stall.
            float limit=Time.realtimeSinceStartup+3;
            int updates=0;
            do {yield return null;updates++;}
            while(helm.SwapRequested && (updates<4 || Time.realtimeSinceStartup<limit));
            if(helm.Seat!=CrewSeat.Systems || helm.Help){End("Could not transfer to Systems");yield break;}
            yield return new WaitForSecondsRealtime(.4f);
            pilot.TakeSeat(CrewSeat.Flight);
            yield return new WaitForSecondsRealtime(.23f);
            helm.Press(Helm.Key.Audio);
            flight.Dim=false;flight.Speed=1;
            yield return new WaitForSecondsRealtime(.32f);
            try { if(Array.IndexOf(Environment.GetCommandLineArgs(),"-preview")>=0)Record(); }
            catch(Exception ex){End(ex.ToString());yield break;}
        }
        if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-testHands")>=0)
        {
            yield return new WaitForSecondsRealtime(.30f);
            var trial=new GlassReach.Trial(pilot);
            foreach(var seat in new[]{CrewSeat.Flight,CrewSeat.Systems})
            {
                pilot.TakeSeat(seat);
                yield return new WaitForSecondsRealtime(.31f);
                flight.Paused=true;
                flight.Seek(Voyage.Leg*(Voyage.Stops-1));
                for(int j=0;j<22;j++)
                {
                    try
                    {
                        trial.Step(j<18?-.052f:-.006f);
                        if(j==18)
                        {
                            Expect(flight.Jumping,"Tracked left fingertip missed Next");
                            flight.Advance(.36f);
                            flight.Advance(.36f);
                            Expect(flight.Target==0,"Next should wrap from Mercury to Earth");
                        }
                    }
                    catch(Exception ex){error=ex.ToString();break;}
                    yield return null;
                }
                try
                {
                    flight.Paused=false;
                    trial.Step(-.006f);
                    Snapshot(seat==CrewSeat.Flight?"touch-test":"systems-touch",0,0,31,64);
                    trial.Verify();
                }
                catch(Exception ex){error??=ex.ToString();}
            }
            if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-preview")>=0)
                yield return Demonstrate(trial);
            if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-tuneFilm")>=0)
                yield return TuneFilm(trial);
            if(error==null)
            {
                try {ReviewCrew(trial);}
                catch(Exception ex){error=ex.ToString();}
            }
            if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-crewFilm")>=0)
                yield return CrewFilm(trial);
            if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-iceFilm")>=0)
                yield return MissionFilm(trial);
            if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-orbitFilm")>=0)
                yield return OrbitFilm();
            if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-solarFilm")>=0)
                yield return OrbitFilm(true);
            if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-mapFilm")>=0)
                yield return OrbitFilm(false,true);
            if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-comfortFilm")>=0)
                yield return ComfortFilm(trial);
            if(error==null && Array.IndexOf(Environment.GetCommandLineArgs(),"-atmosphereFilm")>=0)
                yield return AtmosphereFilm();
            trial.Dispose();
        }
        End(error);
    }
    // These shots drive the same physical finger contact tests as a worn
    // headset. The editor alone supplies joint poses, one pair per frame.
    static IEnumerator Demonstrate(GlassReach.Trial trial)
    {
        var cam=pilot.Eyes;
        var flight=pilot.Trip;
        var frameDir="Temp/TouchFrames";
        Directory.CreateDirectory(frameDir);
        const int w=1600,h=900;
        var image=new Texture2D(w,h,TextureFormat.RGB24,false);
        var output=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;
        try
        {
            cam.targetTexture=output;
            cam.aspect=16f/9;
            cam.fieldOfView=66;
            cam.transform.localRotation=Quaternion.Euler(29,0,0);
            Time.captureFramerate=24;
            for(int i=0;i<240;i++)
            {
                bool systems=i>=120;
                int n=i%120;
                if(n==0)
                {
                    pilot.TakeSeat(systems?CrewSeat.Systems:CrewSeat.Flight);
                    flight.Seek(systems?3*Voyage.Leg-1:0);
                }
                var atRestL=new Vector3(-.171f,-.205f,-.128f);
                var atRestR=new Vector3(.167f,-.20f,-.13f);
                Vector3 Reach(Vector3 start, Helm.Key key, int frame)
                {
                    var goal=Helm.Center(key,-.005f);
                    float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(frame-25,frame-4,n))
                        -Mathf.SmoothStep(0,1,Mathf.InverseLerp(frame+6,frame+28,n));
                    var tip=Vector3.Lerp(start,goal,u);
                    tip.y+=.064f*Mathf.Sin(Mathf.PI*u);
                    float press=Mathf.SmoothStep(0,1,Mathf.InverseLerp(frame-10,frame,n))
                        -Mathf.SmoothStep(0,1,Mathf.InverseLerp(frame+3,frame+12,n));
                    tip.z=Mathf.Lerp(Mathf.Lerp(start.z,-.047f,u),goal.z,press);
                    return tip;
                }
                var lhs=systems?atRestL:Reach(atRestL,n<59?Helm.Key.Hold:Helm.Key.Cruise,n<59?32:85);
                var rhs=systems?Reach(atRestR,Helm.Key.Light,n<59?32:85):atRestR;
                trial.Step(lhs,rhs);
                yield return null;
                if(n==42 || n==95)
                {
                    if((systems?flight.Dim:flight.Paused)!=(n==42))error="Recorded press missed at frame "+i;
                }
                cam.Render();
                RenderTexture.active=output;
                image.ReadPixels(new Rect(0,0,w,h),0,0);
                image.Apply();
                File.WriteAllBytes($"{frameDir}/{i:D4}.jpg",image.EncodeToJPG(95));
                RenderTexture.active=prev;
            }
            FileUtil.MoveFileOrDirectory(frameDir,"Builds/Preview/Touch-"+DateTime.UtcNow.Ticks);
        }
        finally
        {
            cam.targetTexture=null;
            Time.captureFramerate=0;
            RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(output);
            Object.Destroy(image);
        }
    }
    // A repeatable three-job exercise, using the Meta skeleton provider above.
    // Start near the end of a shift, with one dial, one rail and one phase left.
    static IEnumerator TuneFilm(GlassReach.Trial trial)
    {
        var h=pilot.Panel;
        var ship=pilot.Trip.Ship;
        var cam=pilot.Eyes;
        var dir="Temp/TuningFrames";
        Directory.CreateDirectory(dir);
        const int w=1600,height=900,frames=144;
        var image=new Texture2D(w,height,TextureFormat.RGB24,false);
        var output=RenderTexture.GetTemporary(w,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;
        int[] jobs={1,6,8};
        var mix=new System.Text.StringBuilder();
        try
        {
            cam.targetTexture=output;cam.aspect=16f/9;cam.fieldOfView=61;
            cam.transform.localRotation=Quaternion.Euler(31,0,0);
            pilot.Trip.Paused=true;
            pilot.Trip.Seek(0);
            Time.captureFramerate=24;
            for(int i=0;i<12;i++)
                ship.Set((CrewSeat)(i/6),i%6,ship.Goal(i));
            foreach(var j in jobs)ship.Set((CrewSeat)(j/6),j%6,j==6?.34f:.19f);
            for(int i=0;i<frames*3;i++)
            {
                int j=jobs[i/frames],n=i%frames;
                var seat=(CrewSeat)(j/6);
                if(n==0)pilot.TakeSeat(seat);
                bool left=j!=8;
                var restL=new Vector3(-.167f,-.192f,-.143f);
                var restR=new Vector3(.159f,-.197f,-.135f);
                var rest=left?restL:restR;
                var kind=ShipSystems.Jobs[j].Kind;
                Vector3 open=Helm.Local(Helm.PanelCentre(j%6),-.005f);
                var done=Helm.Local(new Vector2(480,291),-.005f);
                float Ease(int a,int b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,n));
                Vector3 Between(Vector3 a,Vector3 b,int first,int end,float lift)
                {
                    float t=Ease(first,end);
                    var p=Vector3.Lerp(a,b,t);
                    p.z-=lift*Mathf.Sin(Mathf.PI*t);
                    return p;
                }
                float value=Mathf.Lerp(j==6?.34f:.19f,ship.Goal(j),Ease(59,93));
                var control=Helm.Local(Helm.PointOnControl(kind,value),-.005f);
                var tip=n<27?Between(rest,open,3,23,.038f):
                    n<56?Between(open,control,27,54,.082f):
                    n<98?control:n<124?Between(control,done,98,121,.088f):
                    Between(done,rest,124,142,.047f);
                bool wasSet=ship.Tuned(j);
                int old=h.Selected;
                trial.Step(left?tip:restL,left?restR:tip);
                float pitch=old!=h.Selected?(h.Selected<0?1.03f:.84f):
                    !wasSet && ship.Tuned(j)?(ship.ReadyCount()==12?1.8f:1.42f):0;
                mix.AppendLine(FormattableString.Invariant($"{ship.Efficiency:F4} {pitch:F2}"));
                yield return null;
                if(n==25 && h.Selected!=j)error??="Could not open instrument "+j;
                if(n==66 && !h.Dragging(left?0:1))error??="Could not drag "+j;
                if(n==95 && !ship.Tuned(j))error??="Not in tune "+j;
                if(n==132 && h.Selected>=0)error??="Could not return to overview";
                if(n==74 || n==96)
                    Snapshot((n==74?"tune-":"locked-")+j,0,0,31,61);
                cam.targetTexture=output;
                cam.Render();RenderTexture.active=output;
                image.ReadPixels(new Rect(0,0,w,height),0,0);
                image.Apply();
                File.WriteAllBytes($"{dir}/{i:D4}.jpg",image.EncodeToJPG(95));
                RenderTexture.active=prev;
            }
            if(ship.ReadyCount()!=12)error??="Incomplete calibration exercise";
            File.WriteAllText(dir+"/tones.txt",mix.ToString());
            FileUtil.MoveFileOrDirectory(dir,"Builds/Preview/Tuning-"+DateTime.UtcNow.Ticks);
            if(error==null)Debug.Log("PASS | Tracked hand dial, slider, phase and 12/12 lock");
        }
        finally
        {
            cam.targetTexture=null;Time.captureFramerate=0;
            RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(output);
            Object.Destroy(image);
        }
    }
    static void CheckSightlines(Vector3 centre)
    {
        var hull=pilot.transform.Find("Cabin").GetComponentInChildren<MeshFilter>();
        var shell=hull.gameObject.AddComponent<MeshCollider>();
        var brow=pilot.transform.Find("Brow").GetComponentInChildren<MeshFilter>();
        var overhead=brow.gameObject.AddComponent<MeshCollider>();
        overhead.sharedMesh=brow.sharedMesh;
        var before=Physics.queriesHitBackfaces;
        try
        {
            shell.sharedMesh=hull.sharedMesh;
            Physics.queriesHitBackfaces=true;
            Physics.SyncTransforms();
            // A positive control ensures these rays actually test the fitted mesh.
            Expect(shell.Raycast(new Ray(centre,Vector3.up),out _,2),"Missing cabin ceiling");
            for(int eye=-1;eye<=1;eye+=2)
            for(int pitch=-3;pitch<=3;pitch+=3)
            for(int step=-320;step<=320;step++)
            {
                var ray=new Ray(centre+eye*.034f*Vector3.right,Quaternion.Euler(pitch,step*.25f,0)*Vector3.forward);
                if(shell.Raycast(ray,out var hit,3) || overhead.Raycast(ray,out hit,3))
                    throw new Exception($"View obstructed at {step*.25f} degrees by {hit.point}");
            }
            // Check the instrument headings and bottom corners against the
            // dashboard moulding as well as the space outside the window.
            for(int i=0;i<6;i++)
            foreach(int edge in new[]{16,304})
            foreach(int h in new[]{15,171})
            {
                var point=new Vector2(i%3*320+edge,(i<3?6:214)+h);
                var offset=pilot.Panel.Surface.TransformPoint(Helm.Local(point))-centre;
                if(shell.Raycast(new Ray(centre,offset),out var hit,offset.magnitude-.001f))
                    throw new Exception($"Instrument {i} obscured at {point} by {hit.point}");
            }
            Debug.Log("Clear from -80 to +80 degrees, both eyes, "+pilot.Panel.Seat);
        }
        finally
        {
            Physics.queriesHitBackfaces=before;
            Object.DestroyImmediate(shell);Object.DestroyImmediate(overhead);
        }
    }

    // Four overlapping perspective renders sampled in angular coordinates.
    // This is a view made by turning the head. The headset keeps its own FOV.
    static void Panorama(string name)
    {
        const int width=3200,height=1700,slice=width/4,rw=1200,rh=3200;
        var cam=pilot.Eyes;
        var orientation=cam.transform.rotation;
        var temp=RenderTexture.GetTemporary(rw,rh,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;
        var segment=new Texture2D(rw,rh,TextureFormat.RGB24,false);
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        var pixels=new Color32[width*height];
        try
        {
            cam.targetTexture=temp;
            cam.aspect=(float)rw/rh;
            cam.fieldOfView=114;
            var focal=.5f*rh/Mathf.Tan(57*Mathf.Deg2Rad);
            var xs=new int[slice];
            var scale=new float[slice];
            for(int x=0;x<slice;++x)
            {
                float a=((x+.5f)/20-20)*Mathf.Deg2Rad;
                xs[x]=(int)(rw*.5f+focal*Mathf.Tan(a));
                scale[x]=focal/Mathf.Cos(a);
            }
            for(int i=0;i<4;i++)
            {
                cam.transform.rotation=Quaternion.Euler(0,-60+i*40,0);
                cam.Render();RenderTexture.active=temp;
                segment.ReadPixels(new Rect(0,0,rw,rh),0,0);
                var colors=segment.GetPixels32();
                for(int y=0;y<height;y++)
                {
                    float v=Mathf.Tan(((y+.5f)/20-53)*Mathf.Deg2Rad);
                    for(int x=0;x<slice;x++)
                        pixels[y*width+i*slice+x]=colors[(int)(rh*.5f+scale[x]*v)*rw+xs[x]];
                }
            }
            image.SetPixels32(pixels);image.Apply();
            File.WriteAllBytes(Output+"/"+name+".jpg",image.EncodeToJPG(95));
        }
        finally
        {
            cam.transform.rotation=orientation;
            cam.targetTexture=null;RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(temp);
            Object.Destroy(segment);Object.Destroy(image);
        }
    }
    static void Record()
    {
        const int w=1600,h=900,rate=24, length=5*rate;
        var cam=pilot.Eyes;
        var startPos=cam.transform.position;
        var dir="Temp/StarlingFrames";
        Directory.CreateDirectory(dir);
        var output=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;
        var image=new Texture2D(w,h,TextureFormat.RGB24,false);
        cam.targetTexture=output;cam.aspect=16f/9;
        try
        {
            for(int i=0;i<6*length;++i)
            {
                int stop=i/length;
                float s=(i%length)/(float)length;
                float t=s*5;
                pilot.Trip.Seek(stop*Voyage.Leg+t+(stop==0?-2.0f:stop==2?-3.1f:stop==3?-1.6f:-2.5f));
                pilot.Panel.Paint();
                var u=Mathf.SmoothStep(0,1,s);
                (Vector3 pos,float pitch,float yaw,float fov) shot=stop switch
                {
                    0 => (new Vector3(0,.042f-.03f*u,-.366f+.11f*u),9f,0f,70f+4*u),
                    1 => (new Vector3(-.50f,0,0),29f-18*u,6*u,59f+17*u),
                    2 => (new Vector3(-.12f+.24f*u,.26f,.87f),21f,174+u*12,79f),
                    3 => (new Vector3(0,.16f-.10f*u,-.64f+.21f*u),10f,0f,67f),
                    4 => (new Vector3(.50f,0,0),29f-17*u,-5*u,60f+16*u),
                    _ => (new Vector3(0,.04f+.23f*u,-.4f-.68f*u),11f+6*u,0f,68f)
                };
                cam.transform.position=shot.pos;
                cam.transform.localRotation=Quaternion.Euler(shot.pitch,shot.yaw,0);
                cam.fieldOfView=shot.fov;
                cam.Render();
                RenderTexture.active=output;
                image.ReadPixels(new Rect(0,0,w,h),0,0);
                image.Apply();
                File.WriteAllBytes($"{dir}/{i:D4}.jpg",image.EncodeToJPG(95));
            }
            Directory.CreateDirectory("Builds/Preview");
            FileUtil.MoveFileOrDirectory(dir,"Builds/Preview/Take-"+DateTime.UtcNow.Ticks);
        }
        finally
        {
            cam.transform.position=startPos;
            cam.targetTexture=null;RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(output);
            Object.Destroy(image);
        }
    }
    static void Snapshot(string name,float time,float yaw=0,float pitch=15,float fov=76,Vector3? viewpoint=null)
    {
        var cam=pilot.Eyes;
        var oldPos=cam.transform.position;
        var output=RenderTexture.GetTemporary(2400,1350,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;
        var image=new Texture2D(output.width,output.height,TextureFormat.RGB24,false);
        try
        {
            pilot.Trip.Seek(time);
            pilot.Panel.MoveCabin(0);
            if(viewpoint.HasValue)cam.transform.position=viewpoint.Value;
            if(!name.Contains("touch") && !name.StartsWith("tune-") && !name.StartsWith("locked-"))pilot.Panel.Pointer[0]=Helm.Away;
            pilot.Panel.Paint();
            cam.fieldOfView=fov;
            cam.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
            cam.targetTexture=output;
            cam.aspect=16f/9;
            cam.Render();RenderTexture.active=output;
            image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);
            image.Apply();
            File.WriteAllBytes(Output+"/"+name+".jpg",image.EncodeToJPG(95));
        }
        finally
        {
            cam.transform.position=oldPos;
            cam.targetTexture=null;RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(output);
            Object.Destroy(image);
        }
    }
}
