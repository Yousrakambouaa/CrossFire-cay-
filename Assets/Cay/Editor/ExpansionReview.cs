using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Cay
{
    public static class ExpansionReview
    {
        const string Key = "CayExpansion", Focus = "CayHarbourOnly";
        static string Dir => SessionState.GetBool(Focus,false) ? "Verification/Harbour/Detail/" : "Verification/Harbour/";
        [MenuItem("Cay/Harbour closeups")]
        public static void Closeups()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(Focus,true);
            Start();
        }
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        [MenuItem("Cay/Expansion review")]
        public static void Start()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (Application.isBatchMode) UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Cay/Crossfire Cay.unity");
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir + "Review.txt", "Unity Play Mode / " + SystemInfo.graphicsDeviceName + "\n");
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (!SessionState.GetBool(Key, false)) return;
            SessionState.EraseBool(Key);
            var game = Object.FindFirstObjectByType<CayGame>();
            game.StartCoroutine(Test(game));
        }

        static void Check(bool pass, string message)
        {
            if (pass) return;
            File.AppendAllText(Dir+"Review.txt", "FAIL " + message + "\n");
            throw new System.Exception(message);
        }

        static IEnumerator Test(CayGame g)
        {
            var cam = Camera.main;
            bool background = Application.runInBackground;
            Application.runInBackground = true;
            Time.captureFramerate = 12;
            RenderTexture rt = null;
            Texture2D frame = null;
            string tag = "";
            void Go(Page page) => typeof(CayGame).GetMethod("Go", Hidden).Invoke(g,new object[]{page});
            void Shot(string name)
            {
                Check(cam.targetTexture == rt, tag+" camera target");
                var old = RenderTexture.active;
                RenderTexture.active = rt;
                frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                RenderTexture.active = old;
                File.WriteAllBytes(Dir+tag+name+".jpg",frame.EncodeToJPG(89));
            }
            try
            {
                yield return null;
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new Profile()),g.p);
                g.p.sandbox = true;
                g.p.rifle = 2; g.p.bags[2].count[0] = 1;
                Check(g.book.missions.Length == 14,"contracts");
                var test = new Profile { sandbox = true, cleared = 5, stage = 6 };
                for(int i=5;i<14;i++)
                {
                    test.Victory(i,g.book);
                    Check(test.stage == Mathf.Min(i+2,14),"unlock "+i);
                }
                string key = "Cay.ExpansionReview." + System.Guid.NewGuid();
                try
                {
                    var legacy = new Profile { cleared = 6, stage = 6, cash = 817 };
                    PlayerPrefs.SetString(key, JsonUtility.ToJson(legacy));
                    var migrated = Profile.Read(key);
                    Check(migrated.stage == 7 && migrated.cash == 817,"migration");
                    legacy.stage = legacy.cleared = legacy.selectedContract = 12;
                    PlayerPrefs.SetString(key, JsonUtility.ToJson(legacy));
                    migrated = Profile.Read(key);
                    Check(migrated.stage == 13 && migrated.selectedContract == 13,"harbour migration");
                    migrated.selectedContract = 2;
                    PlayerPrefs.SetString(key, JsonUtility.ToJson(migrated));
                    Check(Profile.Read(key).selectedContract == 2,"replay save");
                }
                finally { PlayerPrefs.DeleteKey(key); }
                var ui = (InkUI)typeof(CayGame).GetField("u",Hidden).GetValue(g);
                void Tap(Vector2 pos) { g.Press(913,pos); g.Release(913,pos); }
                foreach(bool wide in new[]{true,false})
                {
                    rt = new RenderTexture(wide?800:450,wide?450:800,24);
                    cam.targetTexture = rt;
                    cam.rect = new Rect(0,0,1,1);
                    frame = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    yield return null;
                    foreach(int index in SessionState.GetBool(Focus,false) ? new[]{12,13} : new[]{12,13,0,1,2,3,4,5,6,7,8,9,10,11})
                    {
                        tag = (wide?"L":"P") + index;
                        g.mission = index;
                        if (index==12)
                        {
                            g.mission=10;
                            g.p.stage=12; g.p.cleared=11;
                            Go(Page.Campaign);
                            var open=typeof(CayGame).GetMethod("OpenContracts",Hidden);
                            open.Invoke(g,new object[]{4});
                            Check(!(bool)typeof(CayGame).GetField("contractsOpen",Hidden).GetValue(g),tag+" lock");
                            g.p.stage=13; g.p.cleared=12;
                            open.Invoke(g,new object[]{4});
                            yield return null; yield return null; yield return null;
                            Tap(new Vector2(wide?Mathf.Min(ui.W*.44f,430)/2:200,ui.H-43));
                            Check(g.mission==12 && g.page==Page.Match && g.p.selectedContract==13,tag+" selection");
                            Go(Page.Home);
                            File.AppendAllText(Dir+"Review.txt",tag+" save migration, locks, selection and replay PASS\n");
                        }
                        g.p.stage = 14; g.p.cleared = 13;
                        Go(Page.Home); yield return null; yield return null;
                        if(index>=12) Shot("Home");
                        Go(Page.Campaign); yield return null; yield return null;
                        if(index>=12) Shot("Select");
                        Random.InitState(731);
                        g.StartBattle();
                        // Check a full traverse without advancing the recorded scene.
                        var probe = new Duel(g.book, g.p, index, 144);
                        probe.Tick(2.15f,0);
                        probe.left=.01f; probe.Tick(.02f,0);
                        for(int step=0;step<65;step++) probe.Tick(1f/60,1);
                        Check(Mathf.Abs(probe.player.x-Duel.Lane)<.01f,tag+" lane");
                        for(int step=0;step<126;step++) probe.Tick(1f/60,-1);
                        Check(Mathf.Abs(probe.player.x+Duel.Lane)<.01f && Mathf.Abs(probe.enemy.x)<=Duel.Lane,tag+" bounds");
                        if (index==13)
                        {
                            var stack=probe.props.Single(b=>b.home && b.bottom>0 && b.kind==Prop.Crate);
                            var support=probe.props.Single(b=>b.home && b.kind==Prop.Steel && Mathf.Abs(b.x-stack.x)<.8f);
                            var settle=typeof(Duel).GetMethod("Settle",Hidden);
                            settle.Invoke(probe,new object[]{.1f});
                            Check(stack.bottom==support.Top,tag+" support");
                            support.hp=0;
                            settle.Invoke(probe,new object[]{.1f});
                            Check(stack.bottom>0 && stack.bottom<support.Top,tag+" smooth fall");
                            settle.Invoke(probe,new object[]{.5f});
                            Check(stack.bottom==0,tag+" landed");
                        }
                        var d = g.duel;
                        var enemyCover = d.props.First(b=>!b.home && (index<6 ? b.kind==Prop.Crate : index>=12 ? b.kind==(index==12?Prop.Steel:Prop.Crate) : b.kind is Prop.Steel or Prop.Fence or Prop.Bags));
                        Check(d.Trace(false,new Vector2(0,1.5f),out _) == null && d.Trace(true,new Vector2(0,1.5f),out _) == null,tag+" center");
                        yield return null; yield return null; if(index>=12) Shot("Intro");
                        d.left=.01f;
                        yield return null;
                        var aim = new Vector2(enemyCover.x+(index==12?.34f:0),index==12?.47f:.63f);
                        for(int j=0;j<6;j++) yield return null;
                        Shot("Attack");
                        if(index>=12) File.AppendAllText(Dir+"Review.txt",tag+" harbour camera and lanes PASS, Editor frame "+UnityStats.batches+" batches "+UnityStats.triangles+" triangles\n");
                        if (wide && index == 12)
                        {
                            var canvas = GameObject.Find("Field HUD").GetComponent<Canvas>();
                            canvas.enabled = false;
                            yield return null; yield return null;
                            Shot("Preview");
                            canvas.enabled = true;
                        }
                        for(int j=0;j<4 && enemyCover.hp>0;j++)
                        {
                            Check(d.Shoot(aim),tag+" cover");
                            yield return null; yield return null;
                            if (index>=12 && j==0) Shot("Contact");
                            if(index>=12 && j<2 && enemyCover.hp>0)
                            {
                                for(int settle=0;settle<4;settle++) yield return null;
                                var pos=cam.transform.position; var rot=cam.transform.rotation;
                                float fov=cam.fieldOfView;
                                cam.fieldOfView=52;
                                var focus=enemyCover.Volume.center;
                                for(int side=-1;side<=1;side+=2)
                                {
                                    cam.transform.position=focus+new Vector3(.22f,.28f,side*(wide?1.85f:3.25f));
                                    cam.transform.LookAt(focus);
                                    cam.Render();
                                    Shot("Damage"+j+(side<0?"Front":"Back"));
                                }
                                cam.transform.SetPositionAndRotation(pos,rot);
                                cam.fieldOfView=fov;
                            }
                            while(d.gun.cool>0) yield return null;
                        }
                        Check(enemyCover.hp==0,tag+" break");
                        var drum = d.props.First(b=>!b.home && b.kind==Prop.Barrel);
                        d.Shoot(new Vector2(drum.x,.54f));
                        Check(drum.hp==0,tag+" barrel");
                        yield return null; yield return null; if(index>=12) Shot("Blast");
                        d.left=.01f; yield return null;
                        d.left=.01f; yield return null;
                        d.shotIn=.28f;
                        d.mark=new Vector2(0,1.04f);
                        bool loss=index%2==1;
                        if(loss) d.player.health=1;
                        yield return null; yield return null; if(index>=12) Shot("Defense");
                        for(int j=0;j<4;j++) yield return null;
                        if (index==12)
                            Check(d.player.health==d.player.max && d.props.Any(b=>b.home && b.kind==Prop.Steel && b.hp<b.max),tag+" crouching behind steel");
                        else Check(d.player.health<d.player.max,tag+" incoming");
                        if(!loss)
                        {
                            d.left=.01f; yield return null;
                            for(int j=0;j<210 && !d.VictorySequence;j++)
                            {
                                if(d.phase == Phase.Attack) d.Shoot(new Vector2(d.enemy.x,d.enemy.Head));
                                yield return null;
                            }
                            Check(d.VictorySequence,tag+" launch");
                            yield return null; if(index>=12) Shot("Flight");
                        }
                        for(int j=0;j<125 && g.page==Page.Match;j++) yield return null;
                        Check(g.page==Page.Results && d.Won!=loss,tag+" result");
                        for(int j=0;j<5;j++) yield return null;
                        if(index>=12) Shot("Result");
                        File.AppendAllText(Dir+"Review.txt",tag+" "+d.level.title+" "+enemyCover.kind+" destroyed, barrel, defense, "+(loss?"defeat":"cinematic victory")+" PASS\n");
                    }
                    Go(Page.Home);
                    cam.targetTexture=null; rt.Release(); Object.Destroy(rt); Object.Destroy(frame);
                    rt=null; frame=null;
                }
                File.AppendAllText(Dir+"Review.txt","DONE\n");
            }
            finally
            {
                cam.targetTexture=null;
                if(rt) { rt.Release(); Object.Destroy(rt); }
                if(frame) Object.Destroy(frame);
                bool passed=File.ReadAllText(Dir+"Review.txt").EndsWith("DONE\n");
                SessionState.EraseBool(Focus);
                Application.runInBackground=background;
                Time.captureFramerate=0;
                if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
                else EditorApplication.isPlaying=false;
            }
        }
    }
}
