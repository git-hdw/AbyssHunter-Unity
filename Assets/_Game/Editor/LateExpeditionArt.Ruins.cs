using UnityEngine;

namespace AbyssHunter.EditorTools
{
    internal static partial class LateExpeditionArt
    {
        private static void Temple(Transform root)
        {
            Mood(root, new Color(.087f, .077f, .12f), new Color(1f, .86f, .70f), .016f, 1.24f);
            var ash = Paint("圣殿风化砌石", new Color(.30f, .29f, .33f));
            var bronze = Paint("圣殿氧化古铜", new Color(.36f, .23f, .15f));
            var brass = Paint("圣殿暗金嵌纹", new Color(.67f, .43f, .23f), .23f);
            var halo = Paint("圣殿日轮微光", new Color(.99f, .67f, .34f), .62f);
            var background = Paint("圣殿外侧残基", new Color(.17f, .16f, .22f), .14f);
            var perimeter = new Shape();
            var engraving = new Shape();
            var inlay = new Shape();
            var sun = new Shape();
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 12.3f;
                Module(root, "wall_doorway", new Vector3(x, -5.3f, 32), new Vector3(4.8f, 5.3f, .85f), ash,
                    side * 86f, side * 4f);
                Module(root, "pillar_decorated", new Vector3(x, -4.4f, 25), new Vector3(1.85f, 5.9f, 1.8f), ash, side * 7);
                Module(root, "pillar_decorated", new Vector3(x, -4.8f, 36.9f), new Vector3(2.2f, 6.9f, 2.15f), bronze, -side * 11);
                Module(root, "wall_half", new Vector3(side * 8.6f, -3.6f, 15.3f), new Vector3(8.8f, 2.9f, 1.2f), ash, side * 4);
                Rock(perimeter, new Vector3(side * 14.1f, -6.9f, 6.5f), new Vector3(4.4f, 2.5f, 8.2f), side + 2);
                Rock(perimeter, new Vector3(side * 15.8f, -6f, 36), new Vector3(5.4f, 2.5f, 9.2f), side + 4);
                for (int i = 0; i < 3; i++)
                {
                    var mark = new Vector3(side * 6.2f, .07f, 20.3f + i * 4.8f);
                    inlay.Arc(mark, Quaternion.identity, .53f, .075f, .25f, 2.8f, 9);
                    inlay.Arc(mark, Quaternion.identity, .53f, .075f, 3.40f, 5.95f, 9);
                    inlay.Arc(mark, Quaternion.identity, .22f, .075f, 0, Mathf.PI * 2, 12);
                }
            }
            Module(root, "wall_doorway", new Vector3(0, -.5f, 43.4f), new Vector3(17f, 7.8f, 1.6f), ash);
            Module(root, "pillar_decorated", new Vector3(-5.3f, -1.2f, 42.1f), new Vector3(2.3f, 7.5f, 2.4f), bronze);
            Module(root, "pillar_decorated", new Vector3(5.3f, -1.2f, 42.1f), new Vector3(2.3f, 7.5f, 2.4f), bronze);
            var disc = new Vector3(0, 3.5f, 41.5f);
            var facing = Quaternion.Euler(-65, 0, 0);
            engraving.Arc(disc, facing, 2.85f, .27f, 0, Mathf.PI * 2, 44);
            sun.Arc(disc + Vector3.back * .035f, facing, 2.58f, .07f, 0, Mathf.PI * 2, 44);
            engraving.Arc(disc, facing, 1.24f, .15f, 0, Mathf.PI * 2, 28);
            for (int i = 0; i < 12; i++)
                engraving.Arc(disc, facing, 2.26f, .69f, i * Mathf.PI / 6, i * Mathf.PI / 6 + .042f, 1);
            perimeter.Bake(root, "圣殿下层基础", background);
            inlay.Bake(root, "圣殿石地嵌纹", bronze);
            engraving.Bake(root, "圣殿日轮铜雕", brass);
            sun.Bake(root, "圣殿日轮火光", halo);
            Lamp(root, "圣坛金色反射", new Vector3(0, 3.7f, 39.4f), new Color(1f, .66f, .33f), 2f, 10f);
            Lamp(root, "封门阴影填光", new Vector3(0, 2.2f, 13.4f), new Color(.58f, .61f, .88f), .88f, 6f);
        }

        private static void Throne(Transform root)
        {
            Mood(root, new Color(.080f, .066f, .113f), new Color(.90f, .86f, 1f), .016f, 1.30f);
            var basalt = Paint("王座冷玄岩", new Color(.23f, .23f, .30f));
            var dark = Paint("王座远层玄岩", new Color(.14f, .12f, .21f), .19f);
            var crest = Paint("王座褐铜冠脊", new Color(.42f, .27f, .27f));
            var embers = Paint("王座余烬铜线", new Color(.84f, .52f, .30f), .57f);
            var depth = new Shape();
            var crown = new Shape();
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = 9.8f + i * 4.2f;
                    Module(root, "wall_half", new Vector3(3 + side * 3.1f, -4.7f, z),
                        new Vector3(1.4f, 3.8f, 3.1f), basalt, side * (10 + i * 5));
                }
                foreach (float z in new[] { 3f, 14.5f, 28f, 40f })
                {
                    float x = side * (z is > 8f and < 20f ? 7.8f : 13f);
                    Rock(depth, new Vector3(x + (z is > 8f and < 20f ? 3 : 0), -6.7f, z),
                        new Vector3(3.8f, 2.8f, 5.9f), z + side);
                }
                Module(root, "pillar_decorated", new Vector3(side * 7.4f, -3.3f, 45.9f),
                    new Vector3(2.9f, 9.9f, 2.6f), crest, side * 17f, side * 8f);
                Module(root, "wall_doorway", new Vector3(side * 10.3f, -6.1f, 43.1f),
                    new Vector3(4.6f, 5.3f, 1.0f), basalt, side * 73);
            }
            var pivot = new Vector3(0, 5.6f, 44.1f);
            var angle = Quaternion.Euler(-65f, 0, 0);
            for (int i = 0; i < 5; i++)
            {
                float start = i * Mathf.PI * .4f + .19f;
                crown.Arc(pivot, angle, 4.3f, .19f, start, start + .80f, 10);
                crown.Arc(pivot, angle, 3.78f, .055f, start + .13f, start + .61f, 8);
            }
            depth.Bake(root, "王座深渊岩壁", dark);
            crown.Bake(root, "王座断冠背徽", embers);
            Lamp(root, "长桥余烬反光", new Vector3(3, 1.2f, 15), new Color(.94f, .61f, .36f), .9f, 7f);
            Lamp(root, "王座冷色侧光", new Vector3(-6.6f, 3.5f, 36.6f), new Color(.60f, .44f, .93f), 1.55f, 12f);
        }
    }
}
