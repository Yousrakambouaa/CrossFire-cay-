using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;

using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Collections;

namespace Cay
{
    public static class SoftReview
    {
        const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
        const string Key="SoftReview";
        public static void Start()
        {
            if (!Application.isBatchMode) return;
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
            g.StartCoroutine(Record(g));
        }
        static IEnumerator Record(CayGame g)
        {
            const int w=1280,h=720;
            const string dir="Logs/Soft/";
            Directory.CreateDirectory(dir);
            Time.captureFramerate=30;
            yield return null;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new Profile()),g.p);
            g.p.sandbox=true; g.p.music=0; g.p.sticky=true;
            var cam=Camera.main;
            var rt=new RenderTexture(w,h,24);
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
            cam.targetTexture=rt;
            var field=typeof(CayGame).GetField("aim",Hidden);
            var scope=typeof(CayGame).GetMethod("Scope",Hidden);
            var shoot=typeof(CayGame).GetMethod("Shoot",Hidden);
            int failures=0;
            foreach(int index in new[]{6,8})
            {
                Random.InitState(620);
                g.mission=index;g.StartBattle();
                var d=g.duel;
                var b=d.props.First(p=>p.Soft && !p.home);
                var eye=d.Origin(false);
                Vector2 At(float x,float y)=>Vector3.LerpUnclamped(eye,b.Volume.center+new Vector3(x,y,0),Duel.Distance/b.Z);
                var targets=new[]{At(-.24f,.16f),At(.19f,-.07f),At(.03f,.12f)};
                d.left=.02f;
                for(int i=0;i<9;i++) yield return null;
                bool sound=AudioRenderer.Start();
                var path=dir+b.kind;
                using(var raw=new BinaryWriter(File.Create(path+".pcm")))
                {
                    for(int frame=0;frame<182;frame++)
                    {
                        if(frame==9) scope.Invoke(g,null);
                        int n=frame<59?0:frame<89?1:2;
                        field.SetValue(g,Vector2.Lerp(targets[Mathf.Max(0,n-1)],targets[n],Mathf.SmoothStep(0,1,(frame-(n==1?59:89))/10f)));
                        if(frame==43 || frame==73 || frame==103)
                        {
                            int hp=b.hp;
                            shoot.Invoke(g,null);
                            Debug.Log("SHOT "+b.kind+" "+frame+" "+hp+" -> "+b.hp);
                            if(hp==b.hp || (n==2)!=(b.hp==0)) failures++;
                        }
                        yield return null;
                        var old=RenderTexture.active; RenderTexture.active=rt;
                        tex.ReadPixels(new Rect(0,0,w,h),0,0); tex.Apply(); RenderTexture.active=old;
                        File.WriteAllBytes(path+frame.ToString("D3")+".jpg",tex.EncodeToJPG(94));
                        if(sound)
                        {
                            int count=AudioRenderer.GetSampleCountForCaptureFrame();
                            if(count>0) using(var data=new NativeArray<float>(count*2,Allocator.Temp))
                                {
                                    if(!AudioRenderer.Render(data)) failures++;
                                    raw.Write(data.Reinterpret<byte>(4).ToArray());
                                }
                        }
                    }
                }
                if(sound) AudioRenderer.Stop();
                Debug.Log("FILMED "+b.kind+" rate "+AudioSettings.outputSampleRate+" sound "+sound+" failures "+failures);
            }
            cam.targetTexture=null;rt.Release();Object.Destroy(tex);
            Time.captureFramerate=0;
            EditorApplication.Exit(failures==0?0:1);
        }
    }
}