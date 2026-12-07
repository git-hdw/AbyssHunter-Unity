using UnityEngine;

namespace AbyssHunter.EditorTools
{
    internal static partial class LateExpeditionArt
    {
        private static readonly Vector2[] Stem =
        {
            new(.46f, -.25f), new(.33f, .1f), new(.19f, .43f), new(.16f, .95f), new(.25f, 1.44f)
        };

        private static readonly Vector2[][] Caps =
        {
            new Vector2[] { new(1.08f, 1.37f), new(1.18f, 1.45f), new(.97f, 1.68f), new(.63f, 1.87f), new(.23f, 1.94f), new(0, 1.96f) },
            new Vector2[] { new(.97f, 1.40f), new(1.10f, 1.50f), new(.92f, 1.55f), new(.52f, 1.64f), new(.22f, 1.77f), new(0, 1.8f) },
            new Vector2[] { new(.70f, 1.36f), new(.80f, 1.47f), new(.84f, 1.73f), new(.71f, 2.02f), new(.44f, 2.25f), new(0, 2.37f) }
        };

        private static void Forest(Transform mission, Transform root)
        {
            var soil = ForestFloor();
            var basinTexture = Pattern("菌林积水沉积纹理", new Color(.46f, .48f, .50f), new Color(.78f, .85f, .85f), false);
            var spots = Pattern("菌盖菌斑纹理", new Color(.55f, .49f, .53f), new Color(.99f, .94f, .84f), true);
            var silt = Paint("菌林湿苔", new Color(.70f, .77f, .70f), texture: soil);
            var bank = Paint("菌林灰岩", new Color(.16f, .26f, .26f));
            var deep = Paint("菌林远岩", new Color(.11f, .20f, .24f), .13f);
            var stem = Paint("菌柄褐纤维", new Color(.44f, .56f, .48f));
            var gills = Paint("菌褶冷光", new Color(.18f, .68f, .56f), .54f);
            var veins = Paint("岩隙菌丝", new Color(.26f, .53f, .43f), .20f);
            var basinMat = Paint("菌林洞底积水", new Color(.076f, .17f, .19f), .29f, basinTexture);
            var crowns = new[]
            {
                Paint("蜡面青菌盖", new Color(.20f, .56f, .46f), texture: spots),
                Paint("绒面紫红菌盖", new Color(.64f, .31f, .48f), texture: spots),
                Paint("黄褐层生菌盖", new Color(.68f, .52f, .34f), texture: spots)
            };
            var ground = mission.Find("菌丝河床");
            var floorMesh = Object.Instantiate(ground.GetComponent<MeshCollider>().sharedMesh);
            var projected = new Vector2[floorMesh.vertexCount];
            Vector3[] surface = floorMesh.vertices;
            for (int i = 0; i < surface.Length; i++)
                projected[i] = new Vector2((surface[i].x + 12) / 28, (surface[i].z + 10) / 50);
            floorMesh.uv = projected;
            ground.GetComponent<MeshFilter>().sharedMesh = Asset("菌林地表铺纹", floorMesh, "asset");
            ground.GetComponent<MeshRenderer>().sharedMaterials = new[] { silt, bank };
            foreach (Transform child in mission)
                if (child.name == "菌冠") child.GetComponent<MeshRenderer>().enabled = false;

            Mood(root, new Color(.045f, .092f, .115f), new Color(.72f, .88f, .83f), .014f, 1.3f);
            var basin = new Shape();
            var southWest = new Vector3(-34, -7.7f, -24);
            var northWest = new Vector3(-34, -7.7f, 55);
            var southEast = new Vector3(37, -7.7f, -24);
            var northEast = new Vector3(37, -7.7f, 55);
            basin.Triangle(southWest, northWest, southEast);
            basin.Triangle(southEast, northWest, northEast);
            basin.Bake(root, "菌林洞底积水", basinMat);
            var crossing = mission.Find("采药人的菌脉/隐生栈菌与采药营地");
            if (crossing != null)
            {
                var shelf = Object.Instantiate(crossing.GetComponent<MeshCollider>().sharedMesh);
                var points = shelf.vertices;
                var shelfUv = new Vector2[points.Length];
                for (int i = 0; i < points.Length; i++) shelfUv[i] = new Vector2(points[i].x, points[i].z) / 4;
                shelf.uv = shelfUv;
                crossing.GetComponent<MeshFilter>().sharedMesh = Asset("采药栈菌铺纹", shelf, "asset");
                var skin = Paint("采药栈菌湿纹", new Color(.28f, .58f, .54f), texture: basinTexture);
                var renderer = crossing.GetComponent<MeshRenderer>();
                var materials = renderer.sharedMaterials;
                materials[0] = skin;
                renderer.sharedMaterials = materials;
            }
            var random = new System.Random(817);
            float R(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            for (int grove = 0; grove < 3; grove++)
            {
                var stems = new Shape(); var underside = new Shape(); var glints = new Shape();
                var top = new[] { new Shape(), new Shape(), new Shape() };
                var ledges = new Shape(); var far = new Shape();
                Transform part = Node(root, new[] { "入口菌谷", "孢雾岩隘", "母床穹窟" }[grove], Vector3.zero);
                float from = grove == 0 ? -8 : grove == 1 ? 9 : 21;
                float to = grove == 0 ? 9 : grove == 1 ? 21 : 41;
                foreach (int sign in new[] { -1, 1 })
                {
                    for (float z = from + R(0, 2); z < to; z += R(2.5f, 4.65f))
                    {
                        float edge = Edge(z, sign);
                        int type = (grove + (int)(z + 9) + (sign > 0 ? 1 : 0)) % Caps.Length;
                        Vector3 foot = new(edge + sign * R(2.35f, 3.4f), R(-.6f, -.16f), z);
                        bool trailOpening = sign < 0 && z > -5f && z < 1.6f;
                        Mushroom(foot, new Vector3(R(.85f, 1.7f), R(.9f, 2.25f), R(.82f, 1.5f)) *
                            (trailOpening ? .48f : 1f), type, R(-.32f, .32f));
                        Mushroom(foot + new Vector3(sign * .6f, -.14f, R(.85f, 1.5f)),
                            Vector3.one * R(.44f, .78f) * (trailOpening ? .43f : 1f), (type + 1) % Caps.Length, R(-.33f, .33f));
                        Mushroom(new Vector3(edge - sign * .40f, .03f, z + .5f), new Vector3(.23f, .23f, .22f), type, -.22f);
                        Rock(ledges, new Vector3(edge + sign * 1.1f, -2.3f, z), new Vector3(R(1.3f, 2.7f), 1.23f, R(1.7f, 3.3f)), R(0, 6));
                        Rock(far, new Vector3(edge + sign * R(5.2f, 8), -5.5f, z + 2), new Vector3(R(2.6f, 4.8f), R(1.2f, 2.5f), R(3.4f, 5.0f)), R(0, 6));
                        float inset = edge - sign * .65f;
                        glints.Ribbon(new[] { new Vector3(inset, .013f, z - .7f), new Vector3(inset - sign * .21f, .013f, z), new Vector3(inset - sign * .67f, .013f, z + .28f) }, .037f);
                    }
                }
                if (grove == 1)
                {
                    Mushroom(new Vector3(-5.9f, -.57f, 15.9f), new Vector3(2.45f, 2.75f, 2.4f), 1, .27f);
                    Mushroom(new Vector3(5.9f, -.18f, 14.7f), new Vector3(2.1f, 2.85f, 2.2f), 0, -.24f);
                }
                if (grove == 2)
                {
                    Mushroom(new Vector3(9.1f, -.65f, 39.2f), new Vector3(3.2f, 3.0f, 2.35f), 1, -.17f);
                    Mushroom(new Vector3(1.2f, -1.1f, 40.6f), new Vector3(1.75f, 2.9f, 1.9f), 2, .30f);
                }
                stems.Bake(part, $"菌谷{grove} · 纤维菌柄", stem);
                underside.Bake(part, $"菌谷{grove} · 荧光菌褶", gills);
                glints.Bake(part, $"菌谷{grove} · 岩隙菌丝", veins);
                ledges.Bake(part, $"菌谷{grove} · 断崖基岩", bank);
                far.Bake(part, $"菌谷{grove} · 远层岩壁", deep);
                for (int i = 0; i < top.Length; i++) top[i].Bake(part, $"菌谷{grove} · 菌盖{i}", crowns[i]);

                void Mushroom(Vector3 foot, Vector3 scale, int style, float tilt)
                {
                    float phase = R(0, 6);
                    var rotation = Quaternion.Euler(tilt * 55, R(0, 360), tilt * 48);
                    Vector3 Pose(Vector3 v)
                    {
                        v.x += tilt * v.y * v.y;
                        return foot + rotation * Vector3.Scale(v, scale);
                    }
                    float lip = Caps[style][0].x;
                    stems.Lathe(9, Stem, Pose, .055f, phase);
                    underside.Lathe(22, new Vector2[] { new(.24f, 1.36f), new(lip * .66f, 1.30f), new(lip, 1.37f) },
                        Pose, .082f, phase);
                    top[style].Lathe(22, Caps[style], Pose, .082f, phase);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6;
                        Vector3 Ray(float r, float y) => Pose(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                        glints.Ribbon(new[] { Ray(.26f, 1.345f), Ray(lip * .73f, 1.294f), Ray(lip * .94f, 1.32f) }, .018f);
                    }
                }
            }
            Lamp(root, "隘口冷色反光", new Vector3(2.95f, 1.6f, 12.4f), new Color(.22f, .8f, .63f), 1.35f, 5.3f);
            Lamp(root, "母床孢子散射", new Vector3(8f, 2.8f, 34.6f), new Color(.82f, .35f, .62f), 1.9f, 8f);
        }

        private static float Edge(float z, int sign)
        {
            var banks = FungalForestSetup.Banks;
            for (int i = 1; i < banks.Length; i++)
            {
                var a = banks[i - 1]; var b = banks[i];
                if (z > b.z) continue;
                var section = Vector3.Lerp(a, b, Mathf.InverseLerp(a.z, b.z, z));
                return sign < 0 ? section.x : section.y;
            }
            var last = banks[banks.Length - 1];
            return sign < 0 ? last.x : last.y;
        }

        private static void Rock(Shape shape, Vector3 at, Vector3 size, float twist)
        {
            var face = Quaternion.Euler(0f, twist * 57f, 7 * Mathf.Sin(twist));
            shape.Lathe(7, new Vector2[] { new(1.04f, -.6f), new(1.0f, 0f), new(.89f, .72f), new(.50f, 1.18f), new(0f, 1.32f) },
                v => at + face * Vector3.Scale(v, size), .22f, twist);
        }

        private static Texture2D ForestFloor()
        {
            const int width = 512, height = 1024;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var pixels = new Color[width * height];
            for (int j = 0; j < height; j++)
                for (int i = 0; i < width; i++)
                {
                    float x = -12f + 28f * i / (width - 1);
                    float z = -10f + 50f * j / (height - 1);
                    float moss = Mathf.PerlinNoise(x * .52f + 8, z * .52f + 19);
                    float grit = Mathf.PerlinNoise(x * 4.9f + 21, z * 4.9f + 13);
                    float grains = Mathf.PerlinNoise(x * 12.2f + 17, z * 12.2f + 11);
                    float centre = 5 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(15, 32, z));
                    centre += .65f * Mathf.Sin(z * .35f);
                    float boundary = Mathf.Abs(x - centre) + .8f * (moss - .5f);
                    float path = 1 - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.85f, 3.0f, boundary));
                    float contrast = Mathf.Clamp01(.57f * moss + .35f * grit + .14f * grains);
                    var growth = Color.Lerp(new Color(.20f, .29f, .24f), new Color(.47f, .59f, .39f), contrast);
                    var stone = Color.Lerp(new Color(.32f, .31f, .26f), new Color(.59f, .53f, .42f), contrast);
                    pixels[j * width + i] = Color.Lerp(growth, stone, .75f * path);
                }
            texture.SetPixels(pixels);
            texture.Apply(true);
            return Asset("菌林湿苔纹理", texture, "asset");
        }

        private static Texture2D Pattern(string name, Color dark, Color light, bool spores)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float coarse = TileNoise(u, v, 5);
                    float detail = TileNoise(u, v, 27);
                    float grit = TileNoise(u, v, 84);
                    float tone = spores ? .46f + .34f * coarse + .2f * (detail > .60f ? 1 : 0)
                        : Mathf.Clamp01(.69f * coarse + .24f * detail + .22f * grit);
                    pixels[y * size + x] = Color.Lerp(dark, light, tone);
                }
            texture.SetPixels(pixels);
            texture.Apply(true);
            return Asset(name, texture, "asset");
        }

        private static float TileNoise(float u, float v, float rate)
        {
            float N(float x, float y) => Mathf.PerlinNoise(x * rate + 17.24f, y * rate + 33.7f);
            return Mathf.Lerp(Mathf.Lerp(N(u, v), N(u - 1, v), u),
                Mathf.Lerp(N(u, v - 1), N(u - 1, v - 1), u), v);
        }
    }
}
