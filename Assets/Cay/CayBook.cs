using UnityEngine;
using UnityEngine.Audio;
using System;
using System.Linq;
namespace Cay
{
    [Serializable]
    public class Item
    {
        public string title, model;
        public int cost, unlock, power, mag;
        public float rate, reload, guard;
        public Item(string label, string asset, int price, int level, int damage = 0, int rounds = 0, float frequency = 0, float seconds = 0, float protection = 0)
        {
            title = label; model = asset; cost = price; unlock = level; power = damage; mag = rounds; rate = frequency; reload = seconds; guard = protection;
        }
    }
    [Serializable]
    public class Contract
    {
        public string title;
        public int rival, layout, health, damage, reward;
        public float duration, speed, interval, error;
        public Contract(string label, int opponent, int pattern, int hp, int hit, int bounty, float seconds, float run, float delay, float spread)
        {
            title = label; rival = opponent; layout = pattern; health = hp; damage = hit; reward = bounty; duration = seconds; speed = run; interval = delay; error = spread;
        }
    }
    [Serializable]
    public class CombatRules
    {
        [Range(0, 1)] public float enemyWeaponWeight = .35f;
        public float graze = .42f, critical = 1.36f, head = 2, blastShield = .32f;
        public float powerPerRank = .12f, guardPerRank = .035f;
        public int vestHealth = 8, heavyHit = 35;
        public float slowTrack = 3.9f, fastTrack = 6.8f, slowReaction = .31f, fastReaction = .13f;
        public float easyCommit = .45f, hardCommit = .29f, wideError = .31f;
        public Vector3 recoil = new Vector3(.08f, .052f, .115f);
        public float Factor(Hit zone) => zone switch { Hit.Graze => graze, Hit.Body or Hit.Blast => 1, Hit.Critical => critical, Hit.Head => head, _ => 0 };
        public int Power(Item item, int rank) => Mathf.RoundToInt(item.power * (1 + powerPerRank * Mathf.Max(0, rank - 1)));
        public float Guard(Item item, int rank) => Mathf.Clamp01(item.guard + guardPerRank * Mathf.Max(0, rank - 1));
    }
    [CreateAssetMenu(menuName = "Cay/Field Guide")]
    public class CayBook : ScriptableObject
    {
        public GameObject[] models, particles;
        public Texture2D[] art;
        public AudioClip[] sounds;
        public AudioMixer mixer;
        public Font display, body;
        public Material sand, wave;
        public CombatRules combat = new CombatRules();
        public float blastRadius = 2.65f;
        public int blastDamage = 94, concrete = 66, wood = 78;
        public Item[] items ={
  new("Tidewatch","Standard sniper rifle",65,1,34,19,2.5f,1.7f),
  new("Reef Runner","Advanced sniper rifle",350,2,28,27,3.5f,1.32f),
  new("Sunbreaker","Legendary sniper rifle",900,5,58,14,1.75f,1.48f),
  new("Ranger helm","Protective helmet",100,1,protection:.32f),
  new("Reef armor","Body armor",180,1,protection:.16f),
  new("Supply drop","Reward chest",120,1)
 };
        public static readonly string[] Arenas = { "Tropical Island", "Desert Outpost", "Abandoned Farm", "Urban City", "Industrial Harbour" };
        public static int Arena(int index) => index < 6 ? 0 : 1 + (index - 6) / 2;
        public AudioClip[] arenaMusic = new AudioClip[Arenas.Length];
        public Contract[] missions ={
  new("Palm Point",1,0,105,23,125,7,1.1f,1.85f,.31f),
  new("The Landing",1,1,124,26,145,7,1.55f,1.62f,.26f),
  new("Breakwater",2,2,172,30,180,7.5f,1.24f,1.65f,.23f),
  new("Smuggler’s Run",3,0,142,31,205,6.5f,2.15f,1.38f,.2f),
  new("Last Anchorage",2,1,212,35,240,7,1.55f,1.4f,.18f),
  new("High Tide",3,2,180,35,300,6,2.5f,1.24f,.14f),
  new("Dust Patrol",1,3,185,32,310,7,1.8f,1.45f,0.19f),
  new("Fort Mirage",2,4,224,36,345,7,1.7f,1.42f,0.17f),
  new("Haywire",1,5,199,35,365,7,2.1f,1.36f,0.17f),
  new("Silo Siege",3,6,206,36,395,6.8f,2.4f,1.28f,0.15f),
  new("Gridlock",2,7,235,37,420,7,1.9f,1.33f,0.16f),
  new("Last Exit",3,8,222,38,475,6.6f,2.5f,1.24f,0.14f),
  new("Dock Strike",2,9,250,39,520,7,2.12f,1.26f,.15f),
  new("Heavy Lift",3,10,238,40,565,6.7f,2.55f,1.21f,.14f)
 };
        public string[] cast = { "Main player sniper", "Enemy sniper", "Heavy enemy", "Elite female sniper" };
        public string[] names = { "Scout", "Rook", "Brick", "Viper" };
        public int[] prices = { 0, 150, 380, 520 }, hp = { 110, 105, 140, 118 };
        public GameObject Model(string id) => Array.Find(models, a => a.name == id);
        public Texture2D Pic(string id) => Array.Find(art, a => a.name == id);
        public AudioClip Audio(string id) => Array.Find(sounds, a => a.name == id);
    }
}
