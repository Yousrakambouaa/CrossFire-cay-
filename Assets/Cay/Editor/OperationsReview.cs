using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Cay
{
    public static class OperationsReview
    {
        const string Key="Cay.OperationsReview", Dir="Verification/Operations/";
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        [MenuItem("Cay/Review operations")]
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
                foreach(bool wide in new[]{true,false})
                {
                    prefix=wide?"L":"P";
                    rt=new RenderTexture(wide?960:540,wide?540:960,24);
                    cam.targetTexture=rt;
                    image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    yield return null;
                    void Show(int cleared,int mission)
                    {
                        g.p.cleared=cleared;g.p.stage=Mathf.Min(14,cleared+1);
                        g.mission=mission;
                        Invoke("Go",Page.Campaign);
                    }
                    bool Detail()=>(bool)typeof(CayGame).GetField("contractsOpen",Private).GetValue(g);
                    InkUI.ActionZone Card(int i)=>buttons.Find(b=>b.rect.name=="Operation "+(i+1));
                    Show(0,0);
                    yield return Shot("Start");
                    Tap(Card(1).bounds.center);
                    Verify(!Detail() && g.mission==0,prefix+" locked card");
                    yield return Shot("Locked1");
                    for(int i=2;i<=4;i++)
                    {
                        Invoke("FocusOperation",i);
                        yield return Shot("Locked"+i);
                    }
                    var a=Card(4).bounds.center;
                    g.Press(417,a);
                    g.Drag(417,a+(wide?Vector2.right:Vector2.up)*110);
                    g.Release(417,a+(wide?Vector2.right:Vector2.up)*110);
                    Verify(!Detail() && (int)typeof(CayGame).GetField("campaignArena",Private).GetValue(g)==3,prefix+" swipe");
                    Show(3,3);
                    yield return Shot("Partial");
                    Show(8,1);
                    Invoke("FocusOperation",2);
                    yield return Shot("Available");
                    for(int i=0;i<5;i++)
                    {
                        int first=i==0?0:4+i*2;
                        Show(first,0);
                        Invoke("FocusOperation",i);
                        if(i!=0) yield return Shot("Available"+i);
                        if(i>0)
                        {
                            typeof(CayGame).GetField("unlockedOperation",Private).SetValue(g,i);
                            Show(first,first);
                            yield return Shot("Unlock"+i,12);
                        }
                        Show(first,first);
                        yield return Shot("Active"+i);
                        Tap(Card(i).bounds.center);
                        Verify(Detail(),prefix+" enter "+i);
                        yield return Shot("Sheet"+i);
                        Tap(buttons.Find(b=>b.rect.name=="<").bounds.center);
                        Verify(!Detail() && g.page==Page.Campaign,prefix+" back "+i);
                        Show(14,first);
                        yield return Shot("Cleared"+i);
                        Tap(Card(i).bounds.center);
                        yield return Shot("Replay"+i);
                    }
                    typeof(CayGame).GetField("unlockedOperation",Private).SetValue(g,4);
                    Show(12,12);
                    yield return Shot("Reveal",12);
                    Show(14,0);
                    yield return Shot("Full");
                    Tap(Card(0).bounds.center);
                    yield return Shot("Roster");
                    Tap(buttons.Find(b=>b.rect.name=="Contract 5").bounds.center);
                    yield return Shot("Picked");
                    Verify(g.mission==4 && g.p.selectedContract==5,prefix+" replay selection");
                    Tap(buttons.Find(b=>b.rect.name=="Deploy").bounds.center);
                    Verify(g.page==Page.Match && g.duel.level==g.book.missions[4],prefix+" deploy");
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
