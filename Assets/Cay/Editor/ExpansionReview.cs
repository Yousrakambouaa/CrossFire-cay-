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
        const string Key = "CayExpansion", Dir = "Verification/Expansion/";
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        [MenuItem("Cay/Expansion review")]
        public static void Start()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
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
                Check(g.book.missions.Length == 12,"contracts");
                var test = new Profile { sandbox = true, cleared = 5, stage = 6 };
                for(int i=5;i<12;i++)
                {
                    test.Victory(i,g.book);
                    Check(test.stage == Mathf.Min(i+2,12),"unlock "+i);
                }
                string key = "Cay.ExpansionReview." + System.Guid.NewGuid();
                try
                {
                    var legacy = new Profile { cleared = 6, stage = 6, cash = 817 };
                    PlayerPrefs.SetString(key, JsonUtility.ToJson(legacy));
                    var migrated = Profile.Read(key);
                    Check(migrated.stage == 7 && migrated.cash == 817,"migration");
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
                    frame = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    yield return null;
                    foreach(int index in new[]{6,8,10,7,9,11,0})
                    {
                        tag = (wide?"L":"P") + index;
                        g.mission = index;
                        if (index==6)
                        {
                            g.mission=0;
                            g.p.stage=6; g.p.cleared=5;
                            Go(Page.Campaign);
                            Tap(new Vector2(ui.Center+(wide?167:155),wide?86:153));
                            var first = wide ? new Vector2(ui.Center-Mathf.Min(385,(ui.W-24)/2)*.5f,ui.H-52) :
                                new Vector2(200,ui.H-151);
                            Tap(first);
                            Check(g.mission==0 && g.page==Page.Campaign,tag+" lock");
                            g.p.stage=7; g.p.cleared=6;
                            typeof(CayGame).GetMethod("Draw",Hidden).Invoke(g,null);
                            Tap(first);
                            Check(g.mission==6 && g.page==Page.Home && g.p.selectedContract==7,tag+" selection");
                            File.AppendAllText(Dir+"Review.txt",tag+" save migration, locks, selection and replay PASS\n");
                        }
                        g.p.stage = 12; g.p.cleared = 11;
                        Go(Page.Home); yield return null; yield return null;
                        if(index%2==0) Shot("Home");
                        Go(Page.Campaign); yield return null; yield return null;
                        if(index%2==0) Shot("Select");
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
                        var d = g.duel;
                        var enemyCover = d.props.First(b=>!b.home && (index==0? b.kind==Prop.Crate : b.kind is Prop.Steel or Prop.Fence or Prop.Bags));
                        Check(d.Trace(false,new Vector2(0,1.5f),out _) == null && d.Trace(true,new Vector2(0,1.5f),out _) == null,tag+" center");
                        yield return null; yield return null; Shot("Intro");
                        d.left=.01f;
                        yield return null;
                        var aim = new Vector2(enemyCover.x,.63f);
                        for(int j=0;j<6;j++) yield return null;
                        Shot("Attack");
                        if (wide && index >= 6 && index%2 == 0)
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
                            while(d.gun.cool>0) yield return null;
                        }
                        Check(enemyCover.hp==0,tag+" break");
                        var drum = d.props.First(b=>!b.home && b.kind==Prop.Barrel);
                        d.Shoot(new Vector2(drum.x,.54f));
                        Check(drum.hp==0,tag+" barrel");
                        yield return null; yield return null; Shot("Blast");
                        d.left=.01f; yield return null;
                        d.left=.01f; yield return null;
                        d.shotIn=.28f;
                        d.mark=new Vector2(0,.78f);
                        bool loss=index%2==1;
                        if(loss) d.player.health=1;
                        yield return null; yield return null; Shot("Defense");
                        for(int j=0;j<4;j++) yield return null;
                        Check(d.player.health<d.player.max,tag+" incoming");
                        if(!loss)
                        {
                            d.left=.01f; yield return null;
                            for(int j=0;j<210 && !d.VictorySequence;j++)
                            {
                                if(d.phase == Phase.Attack) d.Shoot(new Vector2(d.enemy.x,d.enemy.Head));
                                yield return null;
                            }
                            Check(d.VictorySequence,tag+" launch");
                            yield return null; Shot("Flight");
                        }
                        for(int j=0;j<125 && g.page==Page.Match;j++) yield return null;
                        Check(g.page==Page.Results && d.Won!=loss,tag+" result");
                        for(int j=0;j<5;j++) yield return null;
                        Shot("Result");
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
                Application.runInBackground=background;
                Time.captureFramerate=0;
                EditorApplication.isPlaying=false;
            }
        }
    }
}
