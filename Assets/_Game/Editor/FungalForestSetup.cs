using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbyssHunter.Character;
using AbyssHunter.Enemy;
using AbyssHunter.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace AbyssHunter.EditorTools
{
    public static class FungalForestSetup
    {
        private const string ScenePath = "Assets/Scenes/FungalForest.unity";
        private const string Art = "Assets/_Game/Art/FungalForest";
        // Left bank, right bank and Z coordinate. The fog occupies the narrowest passage.
        internal static readonly Vector3[] Banks = {
            new(-5, 5, -9), new(-9, 7, -5), new(-9, 9, 3), new(-5, 8, 8),
            new(-2.6f, 2.6f, 12), new(-2.6f, 2.6f, 16), new(-4, 9, 20),
            new(-6, 13, 26), new(-3, 13, 32), new(1, 10, 37), new(3, 8, 39)
        };

        [MenuItem("Tools/深渊猎手/关卡/创建或检查腐化菌林 #&F7")]
        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                Verify();
                return;
            }
            if (AssetDatabase.IsValidFolder(Art)) throw new InvalidOperationException("菌林资源已存在，请先检查现有资产。");
            if (!AssetDatabase.CopyAsset("Assets/Scenes/AbyssDepths.unity", ScenePath)) throw new IOException(ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var mission = Object.FindFirstObjectByType<AbyssExpedition>();
            var root = mission.transform;
            if (mission.gameObject.scene.path != ScenePath) throw new InvalidOperationException(ScenePath);
            var surface = root.GetComponent<NavMeshSurface>();
            surface.RemoveData();
            surface.navMeshData = null;
            // A pool can live inside the template's map hierarchy. Preserve all pool references.
            foreach (var pool in root.GetComponentsInChildren<EnemyPool>(true)) pool.transform.SetParent(null, true);
            foreach (var child in root.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            Object.DestroyImmediate(root.GetComponent<AbyssAtmosphere>());
            Object.DestroyImmediate(root.GetComponent<AbyssSoundscape>());
            root.name = "腐化菌林";
            AssetDatabase.CreateFolder("Assets/_Game/Art", "FungalForest");
            Terrain(root);
            GrowFungi(root);
            var player = Object.FindFirstObjectByType<PlayerMovement>();
            player.transform.SetPositionAndRotation(new Vector3(0, 1, -5), Quaternion.identity);
            var beacon = Node(root, "菌林入口 · 归途信标", new Vector3(0, .1f, -6));
            var core = Node(root, "孢子母床 · 深渊核心", new Vector3(5, .1f, 34));
            var gold = Paint("火种琥珀", new Color(.98f, .53f, .13f), 1.7f);
            Marker(beacon, gold, .65f);
            var heart = Marker(core, gold, 1.15f);
            var data = new SerializedObject(mission);
            Set(data, "core", core); Set(data, "beacon", beacon); Set(data, "coreVisual", heart);
            Set(data, "watchSupply", null);
            Set(data, "beaconLight", PointLight(beacon, new Color(1, .65f, .22f)));
            Set(data, "altarLight", PointLight(core, new Color(.2f, .95f, .64f)));
            data.FindProperty("returnLights").ClearArray();
            data.FindProperty("returnRunes").ClearArray();
            data.FindProperty("requiredShards").intValue = UI.LevelCatalog.Find("fungal-forest").Shards;
            data.FindProperty("levelTitle").stringValue = "腐化菌林";
            Strings(data, "objectives", "穿过菌冠林缘", "穿过孢雾，肃清母床");
            Strings(data, "clearTitles", "林缘已肃清", "孢子母床已解封");
            Strings(data, "clearDetails", "沿青色菌褶向北，在孢雾前按 F 举灯。", "取回核心，携三枚碎片返回入口信标。");
            var waves = Object.FindFirstObjectByType<EnemyWaveSpawner>();
            Encounters(root, waves);
            FungalRusherSetup.Configure(waves);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            AssetDatabase.CreateAsset(surface.navMeshData, Art + "/菌林导航.asset");
            var gate = FogGate(root, player.GetComponentInChildren<LastLight>());
            Set(data, "sporeGate", gate);
            data.ApplyModifiedPropertiesWithoutUndo();
            FungalTrailSetup.Install(mission);
            FungalGuardianSetup.Install(mission);
            var framing = new SerializedObject(Object.FindFirstObjectByType<TopDownCamera>());
            framing.FindProperty("environmentalFraming").boolValue = false;
            framing.ApplyModifiedPropertiesWithoutUndo();
            RenderSettings.fog = true; RenderSettings.fogColor = new Color(.046f, .105f, .105f);
            RenderSettings.fogDensity = .019f;
            RenderSettings.ambientSkyColor = new Color(.48f, .57f, .55f);
            Camera.main.backgroundColor = RenderSettings.fogColor;
            LateExpeditionArt.Install(mission);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
            if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            AssetDatabase.SaveAssets();
            Verify();
        }

        private static void Verify()
        {
            var mission = Object.FindFirstObjectByType<AbyssExpedition>();
            var path = new NavMeshPath();
            if (mission == null || mission.gameObject.scene.path != ScenePath || !Object.FindFirstObjectByType<SporeGate>() ||
                !NavMesh.CalculatePath(mission.Beacon.position, mission.Core.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete) throw new InvalidOperationException("菌林场景或归途导航不完整");
            Directory.CreateDirectory("Logs/p2-forest");
            File.WriteAllText("Logs/p2-forest/navigation.txt", "PASS | 入口信标、雾门、母床核心与连续导航");
        }

        private static Transform Node(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false); t.position = position; return t;
        }

        private static Material Paint(string name, Color color, float emission = 0)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color); mat.SetFloat("_Smoothness", .22f);
            if (emission > 0) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", color * emission); }
            AssetDatabase.CreateAsset(mat, Art + "/" + name + ".mat");
            return mat;
        }

        private static void Terrain(Transform root)
        {
            var ground = Node(root, "菌丝河床", Vector3.zero);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var banks = new List<int>();
            for (int i = 0; i < Banks.Length; i++)
            {
                var b = Banks[i];
                vertices.Add(new Vector3(b.x - 1, -3, b.z)); vertices.Add(new Vector3(b.x, 0, b.z));
                vertices.Add(new Vector3(b.y, 0, b.z)); vertices.Add(new Vector3(b.y + 1, -3, b.z));
                if (i == 0) continue;
                for (int j = 0; j < 3; j++)
                {
                    int a = (i - 1) * 4 + j;
                    (j == 1 ? triangles : banks).AddRange(new[]{a, a + 4, a + 1, a + 1, a + 4, a + 5});
                }
                Boundary(ground, vertices[(i-1)*4+1], vertices[i*4+1]);
                Boundary(ground, vertices[(i-1)*4+2], vertices[i*4+2]);
            }
            Boundary(ground, vertices[1], vertices[2]);
            Boundary(ground, vertices[vertices.Count-3], vertices[vertices.Count-2]);
            var mesh = new Mesh { name = "腐殖河床" };
            mesh.SetVertices(vertices); mesh.subMeshCount = 2;
            mesh.SetTriangles(triangles, 0); mesh.SetTriangles(banks, 1); mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, Art + "/腐殖河床.asset");
            ground.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[]{Paint("湿苔", new Color(.13f,.25f,.22f)), Paint("腐殖断层", new Color(.11f,.075f,.15f))};
            ground.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static void Boundary(Transform root, Vector3 a, Vector3 b)
        {
            var bank = Node(root, "菌根边界", (a + b) / 2 + Vector3.up);
            bank.rotation = Quaternion.LookRotation(b-a);
            bank.gameObject.AddComponent<BoxCollider>().size = new Vector3(.45f, 3, Vector3.Distance(a,b)+.25f);
        }

        private static void GrowFungi(Transform root)
        {
            var mesh = Mushroom();
            var stem = Paint("纤维菌柄", new Color(.23f,.32f,.31f));
            var gills = Paint("荧光菌褶", new Color(.15f,.83f,.62f), 1.1f);
            var jade = Paint("青黛菌盖", new Color(.085f,.39f,.36f));
            var violet = Paint("紫孢菌盖", new Color(.40f,.18f,.47f));
            var random = new System.Random(731);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            for (int i = 1; i < Banks.Length; i++)
            {
                for (int side = 0; side < 2; side++)
                for (int j = 0; j < 5; j++)
                {
                    var b = Vector3.Lerp(Banks[i-1], Banks[i], (j + .3f) / 5);
                    float sign = side == 0 ? -1 : 1;
                    float scale = j % 3 == 0 ? Range(1.05f, 2.25f) : Range(.34f, .85f);
                    float x = (side == 0 ? b.x : b.y) + sign * Range(-.35f, 1.7f);
                    var t = Node(root, "菌冠", new Vector3(x, -.1f, b.z));
                    t.localScale = new Vector3(scale, scale*Range(.8f,1.25f), scale);
                    t.rotation = Quaternion.Euler(Range(-9,9), Range(0,360), Range(-14,14));
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[]{stem, gills, (i+j)%3==0 ? violet : jade};
                }
            }
        }

        private static Mesh Mushroom()
        {
            const int sides = 9;
            float[] radii = {.30f,.18f,.19f,1.12f,.88f,.37f,0};
            float[] heights = {0,.85f,1.48f,1.39f,1.73f,2.02f,2.06f};
            var verts = new List<Vector3>(); var tris = new[]{new List<int>(),new List<int>(),new List<int>()};
            Vector3 Ring(int row, int side)
            {
                float angle = 2*Mathf.PI*side/sides;
                float r = radii[row]*(1+.07f*Mathf.Sin(angle*3));
                return new Vector3(r*Mathf.Cos(angle)+heights[row]*.09f, heights[row], r*Mathf.Sin(angle));
            }
            for (int row = 0; row < radii.Length-1; row++)
            for (int side = 0; side < sides; side++)
            {
                int n = verts.Count;
                verts.Add(Ring(row,side)); verts.Add(Ring(row+1,side));
                verts.Add(Ring(row,(side+1)%sides)); verts.Add(Ring(row+1,(side+1)%sides));
                var group = tris[row<2 ? 0 : row==2 ? 1 : 2];
                group.AddRange(new[]{n,n+1,n+2});
                if (radii[row+1]>0) group.AddRange(new[]{n+2,n+1,n+3});
            }
            var mesh = new Mesh { name = "伞状荧光菌" };
            mesh.SetVertices(verts); mesh.subMeshCount = 3;
            for (int i=0;i<3;i++) mesh.SetTriangles(tris[i],i);
            mesh.RecalculateNormals(); AssetDatabase.CreateAsset(mesh, Art + "/菌冠.asset"); return mesh;
        }

        private static GameObject Marker(Transform anchor, Material mat, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "琥珀火种"; go.transform.SetParent(anchor,false);
            go.transform.localPosition = Vector3.up; go.transform.localScale = new Vector3(.65f,1,.65f)*size;
            go.GetComponent<Renderer>().sharedMaterial = mat; return go;
        }

        private static Light PointLight(Transform anchor, Color color)
        {
            var lamp = Node(anchor,"微光",anchor.position + Vector3.up*1.8f).gameObject.AddComponent<Light>();
            lamp.color=color; lamp.intensity=2; lamp.range=6; return lamp;
        }

        private static SporeGate FogGate(Transform root, LastLight lantern)
        {
            var t = Node(root, "孢雾隘口", new Vector3(0,1.4f,14));
            t.gameObject.AddComponent<BoxCollider>().size = new Vector3(5.8f,3.6f,1.5f);
            var modifier = t.gameObject.AddComponent<NavMeshModifier>(); modifier.ignoreFromBuild = true;
            var mist = Node(t, "紫孢浓雾", t.position).gameObject.AddComponent<ParticleSystem>();
            var main = mist.main; main.prewarm = true; main.startLifetime = 1.6f; main.startSpeed = .15f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f,2.1f); main.maxParticles = 100;
            var emission = mist.emission; emission.rateOverTime = 45;
            var shape = mist.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(5.2f,1.8f,.7f);
            var color = mist.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient(); var purple = new Color(.72f,.32f,.77f);
            gradient.SetKeys(new[]{new GradientColorKey(purple,0),new GradientColorKey(new Color(.44f,.75f,.46f),1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.72f,.2f),new GradientAlphaKey(.5f,.74f),new GradientAlphaKey(0,1)});
            color.color = gradient;
            var tex = new Texture2D(32,32,TextureFormat.RGBA32,false);
            var pixels = new Color[32*32];
            for (int y=0;y<32;y++) for(int x=0;x<32;x++)
            {
                float a = Mathf.Clamp01(1-new Vector2(x-15.5f,y-15.5f).magnitude/15.5f);
                pixels[y*32+x] = new Color(1,1,1,a*a);
            }
            tex.SetPixels(pixels); tex.Apply(); AssetDatabase.CreateAsset(tex,Art + "/雾团.asset");
            var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            mat.SetTexture("_BaseMap", tex); mat.SetFloat("_Surface",1); mat.SetFloat("_ZWrite",0);
            mat.SetFloat("_SrcBlend",5); mat.SetFloat("_DstBlend",10); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000; AssetDatabase.CreateAsset(mat,Art + "/浮孢.mat");
            mist.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            var gate = t.gameObject.AddComponent<SporeGate>();
            var data = new SerializedObject(gate); Set(data,"lantern",lantern); Set(data,"mist",mist);
            data.ApplyModifiedPropertiesWithoutUndo(); return gate;
        }

        private static void Encounters(Transform root, EnemyWaveSpawner waves)
        {
            var data = new SerializedObject(waves);
            var areas = data.FindProperty("encounters"); areas.arraySize = 2;
            var all = new List<Transform>();
            for (int i=0;i<2;i++)
            {
                var area = areas.GetArrayElementAtIndex(i);
                var center = i==0 ? new Vector3(0,0,3) : new Vector3(4,0,27);
                area.FindPropertyRelative("title").stringValue = i==0 ? "菌冠林缘 · 巡猎者" : "孢子母床 · 锤卫与咒师";
                area.FindPropertyRelative("normalCount").intValue = i==0 ? 2 : 1;
                area.FindPropertyRelative("casterCount").intValue = i;
                area.FindPropertyRelative("heavyCount").intValue = i;
                area.FindPropertyRelative("activationRadius").floatValue = 4;
                area.FindPropertyRelative("approach").objectReferenceValue = Node(root,"遭遇入口",center + Vector3.back*2);
                var slots = area.FindPropertyRelative("positions"); slots.arraySize = i+2;
                for (int j=0;j<slots.arraySize;j++)
                {
                    var p = Node(root,"守卫驻点",center + new Vector3(j==0 ? -3 : j==1 ? 3 : 0,.5f,j==2 ? 4 : 1));
                    slots.GetArrayElementAtIndex(j).objectReferenceValue=p; all.Add(p);
                }
            }
            var spawn = data.FindProperty("spawnPoints"); spawn.arraySize=all.Count;
            for(int i=0;i<all.Count;i++) spawn.GetArrayElementAtIndex(i).objectReferenceValue=all[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Set(SerializedObject data,string field,Object value) => data.FindProperty(field).objectReferenceValue=value;
        private static void Strings(SerializedObject data,string field,params string[] values)
        {
            var items=data.FindProperty(field); items.arraySize=values.Length;
            for(int i=0;i<values.Length;i++) items.GetArrayElementAtIndex(i).stringValue=values[i];
        }
    }
}
