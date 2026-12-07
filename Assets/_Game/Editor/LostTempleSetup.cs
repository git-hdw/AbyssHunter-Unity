using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbyssHunter.Character;
using AbyssHunter.Enemy;
using AbyssHunter.UI;
using AbyssHunter.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace AbyssHunter.EditorTools
{
    public static class LostTempleSetup
    {
        private const string Path = "Assets/Scenes/LostTemple.unity";
        private const string Art = "Assets/_Game/Art/LostTemple";
        private const string Masonry = "Assets/_Game/Art/KayKitAltar/";

        [MenuItem("Tools/深渊猎手/关卡/创建或检查失落圣殿 #&F10")]
        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(Path))
            {
                EditorSceneManager.OpenScene(Path);
                TempleReliquarySetup.EnsurePrefab();
                Verify();
                return;
            }
            if (AssetDatabase.IsValidFolder(Art)) throw new IOException("圣殿资源目录已存在，请检查已有生成结果。");
            if (!AssetDatabase.CopyAsset("Assets/Scenes/FungalForest.unity", Path)) throw new IOException(Path);
            var scene = EditorSceneManager.OpenScene(Path);
            var mission = Object.FindFirstObjectByType<AbyssExpedition>();
            if (mission.gameObject.scene.path != Path) throw new InvalidOperationException(Path);
            var root = mission.transform;
            root.name = "失落圣殿";
            var surface = root.GetComponent<NavMeshSurface>();
            surface.RemoveData();
            surface.navMeshData = null;
            AssetDatabase.CreateFolder("Assets/_Game/Art", "LostTemple");
            var waves = Object.FindFirstObjectByType<EnemyWaveSpawner>();
            var keep = new HashSet<Transform> { mission.Core, mission.Beacon };
            ConfigureEncounters(waves, keep);
            foreach (var child in root.Cast<Transform>().ToArray())
                if (!keep.Contains(child)) Object.DestroyImmediate(child.gameObject);
            var data = new SerializedObject(mission);
            foreach (var field in new[]{"sporeGate","myceliumTrail","guardian"})
                data.FindProperty(field).objectReferenceValue = null;
            mission.Beacon.position = new Vector3(0,.1f,-7);
            mission.Beacon.name = "外庭归途灯";
            mission.Core.position = new Vector3(0,.1f,36);
            mission.Core.name = "日冕圣坛";
            var player = Object.FindFirstObjectByType<PlayerMovement>();
            player.transform.SetPositionAndRotation(new Vector3(0,1,-5), Quaternion.identity);
            var stone = AssetDatabase.LoadAssetAtPath<Material>(Masonry+"圣龛风化冷石.mat");
            var bronze = AssetDatabase.LoadAssetAtPath<Material>(Masonry+"圣龛旧铜浮雕.mat");
            var dark = AssetDatabase.LoadAssetAtPath<Material>(Masonry+"圣龛深层石.mat");
            var gold = Luminous("日轮金", new Color(1,.57f,.12f), 2);
            var blue = Luminous("石印蓝", new Color(.18f,.48f,.67f), .85f);
            TempleShieldbearerSetup.Configure(waves);
            BuildHall(root,stone,bronze,dark,gold);
            var gate = BuildGate(root,player.GetComponentInChildren<LastLight>(),waves,stone,bronze,gold,blue);
            data.FindProperty("templeGate").objectReferenceValue = gate;
            data.FindProperty("requiredShards").intValue = LevelCatalog.Find("lost-temple").Shards;
            data.FindProperty("levelTitle").stringValue = "失落圣殿";
            Strings("objectives","肃清三印外庭","夺回日冕圣坛");
            Strings("clearTitles","外庭守军已肃清","内殿封印已解");
            Strings("clearDetails","石柱刻痕记载了唤醒封门的次序。","取回圣坛核心，携三枚碎片返回外庭。");
            void Strings(string field, params string[] entries)
            {
                var list = data.FindProperty(field);
                list.arraySize = entries.Length;
                for (int i=0;i<entries.Length;i++) list.GetArrayElementAtIndex(i).stringValue = entries[i];
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            AssetDatabase.CreateAsset(surface.navMeshData, Art+"/圣殿导航.asset");
            RenderSettings.fogColor = new Color(.095f,.074f,.15f);
            RenderSettings.fogDensity = .017f;
            Camera.main.backgroundColor = RenderSettings.fogColor;
            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            sun.color = new Color(1,.85f,.68f);
            sun.transform.rotation = Quaternion.Euler(48,-32,0);
            LateExpeditionArt.Install(mission);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(Path);
            if (!EditorBuildSettings.scenes.Any(s => s.path == Path))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Path,true)).ToArray();
            TempleReliquarySetup.EnsurePrefab();
            AssetDatabase.SaveAssets();
            Verify();
        }

        private static void ConfigureEncounters(EnemyWaveSpawner waves, HashSet<Transform> keep)
        {
            var data = new SerializedObject(waves);
            var rusherPool = data.FindProperty("rusherPool");
            var copiedPool = rusherPool.objectReferenceValue as EnemyPool;
            rusherPool.objectReferenceValue = null;
            var areas = data.FindProperty("encounters");
            if (areas.arraySize != 2) throw new InvalidOperationException("场景模板遭遇配置已改变。");
            for (int i=0;i<2;i++)
            {
                var area=areas.GetArrayElementAtIndex(i);
                area.FindPropertyRelative("title").stringValue = i==0 ? "三印外庭 · 执刃侍从" : "日冕内殿 · 仪卫与咒师";
                area.FindPropertyRelative("normalCount").intValue = i == 0 ? 2 : 1;
                area.FindPropertyRelative("rusherCount").intValue = 0;
                Vector3 center = new Vector3(0,0,i==0 ? 2 : 29);
                var approach=(Transform)area.FindPropertyRelative("approach").objectReferenceValue;
                approach.position=center+Vector3.back*1.5f;
                keep.Add(approach);
                var slots=area.FindPropertyRelative("positions");
                for (int j=0;j<slots.arraySize;j++)
                {
                    var p=(Transform)slots.GetArrayElementAtIndex(j).objectReferenceValue;
                    p.position=center+new Vector3(j==0 ? -3 : j==1 ? 3 : 0,.5f,j==2 ? 4 : 1);
                    keep.Add(p);
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            if (copiedPool != null) Object.DestroyImmediate(copiedPool.gameObject);
        }

        private static Transform Node(Transform parent,string name,Vector3 world)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); t.position=world; return t;
        }
        private static BoxCollider Box(Transform parent,string name,Vector3 center,Vector3 size)
        {
            var box=Node(parent,name,center).gameObject.AddComponent<BoxCollider>();
            box.size=size; return box;
        }
        private static Transform Module(Transform root,string name,Vector3 pos,Vector3 size,Material material)
        {
            var model=KayKitEntranceSetup.Place(root,name,pos,size);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial=material;
            return model;
        }
        private static Material Luminous(string name,Color color,float glow)
        {
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor",color); mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor",color*glow);
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(mat,Art+"/"+name+".mat"); return mat;
        }
        private static void Inlay(Transform parent,string name,Vector3 center,Vector3 size,Material mat)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name=name; go.transform.SetParent(parent,false); go.transform.position=center; go.transform.localScale=size;
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
        private static void BuildHall(Transform root,Material stone,Material bronze,Material dark,Material gold)
        {
            // Each room has one continuous physical floor. The separate stone tiles supply the visible relief.
            Court(-9,12,20,4,4);
            Court(12,18,6,1,2);
            Court(18,40,20,4,4);
            void Court(float start,float end,float width,int across,int rows)
            {
                float length=end-start, mid=(end+start)*.5f;
                Box(root,"殿基",new Vector3(0,-.5f,mid),new Vector3(width,1,length));
                for (int row=0;row<rows;row++)
                    for (int col=0;col<across;col++)
                    {
                        var p=new Vector3((col+.5f)*width/across-width/2,-.46f,start+(row+.5f)*length/rows);
                        string tile = (col+row)%3==0 ? "floor_tile_small_decorated" : "floor_tile_small";
                        Module(root,tile,p,new Vector3(width/across,.48f,length/rows),stone);
                    }
                foreach (int sign in new[]{-1,1})
                {
                    float x=sign*(width/2+.1f);
                    Box(root,"石栏边界",new Vector3(x,1.4f,mid),new Vector3(.45f,4,length+.3f));
                    Module(root,"wall_half",new Vector3(x,-.9f,mid),new Vector3(.75f,1.8f,length),dark);
                }
            }
            foreach (int sign in new[]{-1,1})
            {
                for(int row=0;row<5;row++)
                {
                    float z=new[]{-6f,3f,10f,24f,35f}[row];
                    var p=new Vector3(sign*9.7f,0,z);
                    Module(root,"column",p,new Vector3(2, .65f,2),bronze);
                    Module(root,"pillar_decorated",p+Vector3.up*.62f,new Vector3(1.5f,row%2==0 ? 4.8f : 3.4f,1.5f),stone);
                }
                foreach(float z in new[]{12f,18f})
                {
                    var p=new Vector3(sign*6.5f,1.1f,z);
                    Box(root,"侧墙",p,new Vector3(7,4,.55f));
                    Module(root,"wall_half",p-Vector3.up*1.3f,new Vector3(7,2.2f,.8f),bronze);
                }
                for(int i=0;i<6;i++)
                    Inlay(root,"金线",new Vector3(sign*2.1f,.042f,17+i*3.5f),new Vector3(.08f,.035f,2.9f),gold);
            }
            Box(root,"南外墙",new Vector3(0,1,-9),new Vector3(21,4,.5f));
            Box(root,"圣龛背墙",new Vector3(0,1,40),new Vector3(21,4,.5f));
            Module(root,"wall_doorway",new Vector3(0,-.2f,39.5f),new Vector3(13,6.8f,1.5f),bronze);
            Module(root,"column",new Vector3(0,0,36),new Vector3(2.5f,.55f,2.5f),bronze);
        }

        private static TempleRuneGate BuildGate(Transform root,LastLight lamp,EnemyWaveSpawner waves,Material stone,Material bronze,Material gold,Material blue)
        {
            var seal=Node(root,"三印封门",new Vector3(0,1,15));
            var gate=seal.gameObject.AddComponent<TempleRuneGate>();
            var barrier=Box(seal,"封门阻挡",seal.position,new Vector3(6.6f,4.6f,.9f));
            barrier.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
            var slab=Module(root,"wall_half",new Vector3(0,-.2f,15),new Vector3(6,3.25f,.8f),bronze);
            slab.SetParent(seal,true);
            for(int i=0;i<3;i++)
                Inlay(slab,"门印",new Vector3((i-1)*.48f,1.6f,14.55f),new Vector3(.18f,1.05f,.08f),blue);
            foreach(int side in new[]{-1,1})
                Module(root,"pillar_decorated",new Vector3(3.4f*side,-.15f,15),new Vector3(1.6f,4.2f,1.6f),stone);
            var data=new SerializedObject(gate);
            var anchors=data.FindProperty("inscriptions");
            anchors.arraySize=3;
            Vector3[] sites={new(5.6f,0,6),new(-5.6f,0,8),new(0,0,10.4f)};
            for (int i=0;i<sites.Length;i++)
            {
                Vector3 p=sites[i];
                Module(root,"column",p,new Vector3(2.2f,.70f,2.2f),bronze);
                var inscription=Node(root,"第"+(i+1)+"石印",p+Vector3.up*.73f);
                for(int mark=0;mark<=i;mark++)
                    Inlay(inscription,"刻痕",inscription.position+Vector3.right*(mark-i*.5f)*.38f,new Vector3(.17f,.11f,1.05f),blue);
                anchors.GetArrayElementAtIndex(i).objectReferenceValue=inscription;
            }
            data.FindProperty("door").objectReferenceValue=slab;
            data.FindProperty("barrier").objectReferenceValue=barrier;
            data.FindProperty("lantern").objectReferenceValue=lamp;
            data.FindProperty("encounters").objectReferenceValue=waves;
            data.FindProperty("dormant").objectReferenceValue=blue;
            data.FindProperty("kindled").objectReferenceValue=gold;
            data.ApplyModifiedPropertiesWithoutUndo();
            return gate;
        }
        private static void Verify()
        {
            var mission=Object.FindFirstObjectByType<AbyssExpedition>();
            var gate=Object.FindFirstObjectByType<TempleRuneGate>();
            var route=new NavMeshPath();
            if (!gate || !mission || mission.gameObject.scene.path!=Path ||
                !NavMesh.CalculatePath(mission.Beacon.position,mission.Core.position,NavMesh.AllAreas,route) || route.status!=NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("圣殿入口、封门或归途导航不完整。");
            Directory.CreateDirectory("Logs/p4-temple");
            File.WriteAllText("Logs/p4-temple/navigation.txt","PASS | 圣殿三印门、入口与内殿连续导航");
        }
    }
}
