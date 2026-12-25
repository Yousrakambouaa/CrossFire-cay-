using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Cay
{
    public static class CrewReview
    {
        const string Key="Cay.CrewReview", Dir="Verification/Crew/";
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        [MenuItem("Cay/Review crew")]
        public static void Start()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir+"Review.txt","Unity Editor Play Mode\n");
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if(!SessionState.GetBool(Key,false)) return;
            SessionState.EraseBool(Key);
            var g=Object.FindFirstObjectByType<CayGame>();
            g.StartCoroutine(Run(g));
        }

        static IEnumerator Run(CayGame g)
        {
            var cam=Camera.main;
            var before=PlayerPrefs.GetString(Profile.Key,"");
            bool background=Application.runInBackground;
            Application.runInBackground=true;
            Time.captureFramerate=10;
            g.p.sandbox=true;
            var ui=(InkUI)typeof(CayGame).GetField("u",Private).GetValue(g);
            var buttons=(List<InkUI.ActionZone>)typeof(InkUI).GetField("buttons",Private).GetValue(ui);
            void Invoke(string method,params object[] args)=>typeof(CayGame).GetMethod(method,Private).Invoke(g,args);
            void Tap(Vector2 at){g.Press(417,at);g.Release(417,at);}
            void Verify(bool ok,string label)
            {
                File.AppendAllText(Dir+"Review.txt",(ok?"PASS ":"FAIL ")+label+"\n");
                if(!ok) throw new System.Exception(label);
            }
            RenderTexture rt=null;
            Texture2D image=null;
            string prefix="";
            IEnumerator Shot(string id,int frames=10)
            {
                for(int i=0;i<frames;i++) yield return null;
                var prior=RenderTexture.active;
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                RenderTexture.active=prior;
                File.WriteAllBytes(Dir+prefix+id+".jpg",image.EncodeToJPG(93));
            }
            try
            {
                foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(540,960),new Vector2Int(540,1190),new Vector2Int(1024,768),new Vector2Int(768,1024)})
                {
                    prefix=size.x==960?"L":size.y==960?"P":size.x+"x"+size.y;
                    rt=new RenderTexture(size.x,size.y,24);
                    cam.targetTexture=rt;
                    image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    yield return null;
                    void Click(string name)=>Tap(buttons.Find(b=>b.rect.name==name).bounds.center);
                    g.p.actor=0;g.p.roster=3;g.p.cash=420;
                    g.p.rifle=0;g.p.helmet=g.p.vest=false;
                    typeof(CayGame).GetField("agent",Private).SetValue(g,0);
                    Invoke("Go",Page.Crew);
                    for(int i=0;i<4;i++)
                    {
                        Click("Portrait "+i);
                        yield return Shot("Agent"+i);
                    }
                    Verify(g.p.actor==0 && g.p.cash==420,prefix+" preview only");
                    Click("Portrait 2");Click("RECRUIT    $380");
                    Verify(g.page==Page.Confirm,prefix+" confirm recruit");
                    Click("CANCEL");
                    Verify(g.p.cash==420 && g.p.actor==0,prefix+" cancel");
                    Click("RECRUIT    $380");Click("BUY FOR $380");
                    Verify(g.p.cash==40 && g.p.actor==2 && g.p.roster==7,prefix+" buy");
                    yield return Shot("Recruit");
                    Click("Portrait 1");Click("DEPLOY");
                    yield return Shot("Deploy",3);
                    for(int j=0;j<25 && g.page==Page.Crew;j++)yield return null;
                    Verify(g.p.actor==1 && g.page==Page.Home,prefix+" deploy");
                    g.p.helmet=g.p.vest=true;
                    for(int i=0;i<4;i++)
                    {
                        g.p.rifle=i%2+1;
                        typeof(CayGame).GetField("agent",Private).SetValue(g,i);
                        Invoke("Go",Page.Crew);
                        yield return Shot("Kit"+i);
                    }
                    Invoke("Go",Page.Home);
                    cam.targetTexture=null;rt.Release();Object.Destroy(rt);Object.Destroy(image);
                    rt=null;image=null;
                }
                Verify(PlayerPrefs.GetString(Profile.Key,"")==before,"profile unchanged");
                File.AppendAllText(Dir+"Review.txt","DONE\n");
            }
            finally
            {
                cam.targetTexture=null;
                if(rt){rt.Release();Object.Destroy(rt);}
                if(image)Object.Destroy(image);
                Time.captureFramerate=0;
                Application.runInBackground=background;
                EditorApplication.isPlaying=false;
            }
        }
    }
}
