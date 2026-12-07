using System;
using UnityEngine.SceneManagement;

namespace AbyssHunter.UI
{
    public sealed class LevelDefinition
    {
        public readonly string Id, Scene, Title, Prerequisite, Opening;
        public readonly int Shards;
        public LevelDefinition(string id, string scene, string title, string prerequisite, int shards, string opening)
        { Id = id; Scene = scene; Title = title; Prerequisite = prerequisite; Shards = shards; Opening = opening; }
        public bool IsUnlocked => string.IsNullOrEmpty(Prerequisite) || PlayFabAuthentication.Instance.Progress?.Completed(Prerequisite) == true;
    }
    public static class LevelCatalog
    {
        public static readonly LevelDefinition[] All = {
            new("sunken-ruins", "SampleScene", "沉没遗迹追猎", null, 4, "猎杀侵蚀守卫  /  夺回核心  /  点亮归途"),
            new("abyss-depths", "AbyssDepths", "裂隙回廊", "sunken-ruins", 6, "穿越悬浮群岛  /  夺回中央核心  /  六枚碎片点亮归途"),
            new("fungal-forest", "FungalForest", "腐化菌林", "abyss-depths", 3, "深入菌林  /  以护火灯驱散孢雾  /  带回菌床中的核心"),
            new("lost-temple", "LostTemple", "失落圣殿", "fungal-forest", 3, "叩启三印门  /  肃清内殿  /  取回圣坛核心"),
            new("abyss-throne", "AbyssThrone", "深渊王座", "lost-temple", 3, "跨越余烬长桥  /  以护焰破夜  /  带回最后的火种")
        };
        public static LevelDefinition Find(string id) => Array.Find(All, l => l.Id == id);
        public static LevelDefinition ForScene(string scene) => Array.Find(All, l => l.Scene == scene);
        public static LevelDefinition Current => ForScene(SceneManager.GetActiveScene().name) ?? All[0];
        public static string[] BuildScenes
        {
            get
            {
                var paths = new string[All.Length + 1];
                paths[0] = "Assets/Scenes/MainMenu.unity";
                for (int i = 0; i < All.Length; i++) paths[i + 1] = "Assets/Scenes/" + All[i].Scene + ".unity";
                return paths;
            }
        }
    }
}
