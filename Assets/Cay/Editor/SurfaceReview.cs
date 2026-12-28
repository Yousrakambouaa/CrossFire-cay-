using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.IO;
namespace Cay
{
    public static class SurfaceReview
    {
        const string Key="CaySurfaceReview";
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        public static void Start()
        {
            if (!Application.isBatchMode) throw new System.InvalidOperationException("Batch review only");
            EditorSceneManager.OpenScene("Assets/Cay/Crossfire Cay.unity");
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (!SessionState.GetBool(Key,false)) return;
            SessionState.EraseBool(Key);
            var g=Object.FindFirstObjectByType<CayGame>();
            g.StartCoroutine(Test(g));
        }

        static IEnumerator Test(CayGame g)
        {
            int failures=0;
            void Fail(string label) { failures++; Debug.LogError(label); }
            Time.captureFramerate=30;
            yield return null;
            g.p.sandbox=true;
            var cam=Camera.main;
            var rt=new RenderTexture(896,504,24);
            var tex=new Texture2D(896,504,TextureFormat.RGB24,false);
            cam.targetTexture=rt;
            var resolve=typeof(Duel).GetMethod("Resolve",Private);
            const string dir="Logs/Surfaces/";
            Directory.CreateDirectory(dir);
            void Save(string id)
            {
                var prior=RenderTexture.active;
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,896,504),0,0);
                tex.Apply();
                File.WriteAllBytes(dir+id+".jpg",tex.EncodeToJPG(90));
                RenderTexture.active=prior;
            }
            void Look(Vector3 from,Vector3 to,float fov)
            {
                cam.transform.position=from;
                cam.transform.LookAt(to);
                cam.fieldOfView=fov;
            }
            foreach(int index in new[]{6,8,10,12,13,7,9,11,0})
            {
                g.enabled=true;
                g.mission=index;
                g.StartBattle();
                g.duel.left=.01f;
                for(int j=0;j<10;j++) yield return null;
                Save(index+"_Play");
                g.enabled=false;
                Object.FindFirstObjectByType<Canvas>().enabled=false;
                var d=g.duel;
                var island=(Island)typeof(CayGame).GetField("island",Private).GetValue(g);
                var id=index+"_";
                Look(new Vector3(0,2.6f,-4.4f),new Vector3(0,1,10),42);
                yield return null; yield return null;
                Save(id+"Arena");
                Look(new Vector3(0,2,15),new Vector3(0,1,23),52);
                yield return null; yield return null;
                Save(id+"Far");
                foreach(bool home in new[]{false,true})
                {
                    var lane=d.props.Where(b=>b.home==home).ToArray();
                    var eye=d.Origin(home);
                    var victim=home ? d.player : d.enemy;
                    for(int k=0;k<108;k++)
                    {
                        var ground=new Vector2((k%2==0 ? 1 : -1)*(.4f+.045f*k),.06f);
                        if(victim.Zone(ground)!=Hit.Miss || d.TraceRay(home,ground,out _)!=null) continue;
                        if(!island.SandHit(eye,new Vector3(ground.x,ground.y,home?0:Duel.Distance),out var pt)) continue;
                        Look(pt+new Vector3(1,1.1f,home?-1:1),pt,42);
                        resolve.Invoke(d,new object[]{home,ground,20});
                        for(int j=0;j<3;j++){island.Tick();yield return null;}
                        Save(id+"Ground"+home);
                        Debug.Log("GROUND "+id+home);
                        break;
                    }
                    Vector2 Aim(Vector3 at) => Vector3.LerpUnclamped(eye,at,Duel.Distance/Mathf.Abs(at.z-eye.z));
                    foreach(var b in lane)
                    {
                        if(d.TraceRay(home,Aim(b.Volume.center),out _)!=b) Fail("Blocked "+index+" "+b.kind+" "+b.x);
                    }
                    if(index>=12)
                    {
                        foreach(var b in lane.Where(x=>x.bottom==0 && x.kind!=Prop.Barrel))
                        {
                            var head=new Vector2(b.x,1.08f);
                            if(d.TraceRay(home,head,out _)==null) Fail("Exposed "+index+" "+b.x);
                        }
                    }
                    foreach(var b in lane.OrderBy(x=>x.kind==Prop.Barrel?1:0).GroupBy(x=>x.kind).Select(x=>x.First()))
                    {

                        var center=b.Volume.center;
                        var aim=Aim(center);
                        var name=id+b.kind+(home?"Near":"Far");
                        var front=Vector3.forward*(home?1:-1);
                        Look(center+front*(b.kind==Prop.Barrel?3.7f:2.26f)+new Vector3(.32f,.32f,0),center,38);
                        void Fire(int power) => resolve.Invoke(d,new object[]{home,aim,power});
                        Fire(Mathf.Max(1,b.max/(b.Soft ? 3 : 2)));
                        for(int i=0;i<3;i++){ island.Tick(); yield return null; }
                        Save(name+"Hit");
                        if(b.kind!=Prop.Barrel)
                        {
                            if(b.hp<=0 || d.TraceRay(home,aim,out _)!=b) Fail(name+" premature breach");
                            Look(center-front*.62f+new Vector3(-.09f,.12f,0),center,78);
                            for(int i=0;i<6;i++){ island.Tick(); yield return null; }
                            Save(name+"Back");
                            if(b.Soft)
                            {
                                aim=Aim(center+new Vector3(.195f,.13f,0));
                                Fire(b.max/3);
                                for(int i=0;i<10;i++){ island.Tick(); yield return null; }
                                Save(name+"Worn");
                                if(b.hp<=0 || d.TraceRay(home,aim,out _)!=b) Fail(name+" lost cover early");
                            }
                            Look(center+front*2.26f+new Vector3(.32f,.32f,0),center,38);
                            Fire(b.max);
                            for(int i=0;i<5;i++){ island.Tick(); yield return null; }
                            Save(name+"Break");
                            if(b.Soft)
                            {
                                Look(center+front*3.35f+new Vector3(1.26f,1.25f,0),center+front*.44f-Vector3.up*.31f,38);
                                for(int i=0;i<25;i++){ island.Tick(); yield return null; }
                                Save(name+"Rest");
                                Look(center-front*2.5f+new Vector3(-1.2f,1.46f,0),center+front*.45f-Vector3.up*.32f,39);
                                yield return null;yield return null;
                                Save(name+"Reverse");
                            }
                        }
                        if(b.hp!=0 || d.TraceRay(home,aim,out _)==b) Fail(name+" blocked after break");
                        else Debug.Log("SURFACE "+name+" cleared");
                    }
                }
            }
            cam.targetTexture=null;
            rt.Release();
            Time.captureFramerate=0;
            Debug.Log("SURFACES DONE");
            EditorApplication.Exit(failures==0 ? 0 : 1);
        }
    }
}
