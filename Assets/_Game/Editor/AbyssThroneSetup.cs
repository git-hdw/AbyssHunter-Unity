using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbyssHunter.Character;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using AbyssHunter.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace AbyssHunter.EditorTools
{
    public static class AbyssThroneSetup
    {
        private const string ScenePath="Assets/Scenes/AbyssThrone.unity";
        private const string NavPath="Assets/_Game/Art/王座导航.asset";
        [MenuItem("Tools/深渊猎手/关卡/创建或检查深渊王座")]
        public static void Create()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if(File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); Verify(); return; }
            if(File.Exists(NavPath) || !AssetDatabase.CopyAsset("Assets/Scenes/LostTemple.unity",ScenePath)) throw new IOException(ScenePath);
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var mission=Object.FindFirstObjectByType<AbyssExpedition>();
            var player=Object.FindFirstObjectByType<PlayerMovement>();
            var guards=Object.FindFirstObjectByType<EnemyWaveSpawner>();
            var root=mission.transform;
            if(root.gameObject.scene.path!=ScenePath) throw new IOException(ScenePath);
            var surface=root.GetComponent<NavMeshSurface>();
            surface.RemoveData(); surface.navMeshData=null;
            var keep=new HashSet<Transform>{mission.Beacon,mission.Core};
            var encounterData=new SerializedObject(guards);
            var shieldPool = encounterData.FindProperty("shieldPool");
            var copiedShieldPool = shieldPool.objectReferenceValue as EnemyPool;
            shieldPool.objectReferenceValue = null;
            var encounters=encounterData.FindProperty("encounters");
            for(int i=0;i<2;i++)
            {
                var area=encounters.GetArrayElementAtIndex(i);
                area.FindPropertyRelative("title").stringValue=i==0?"烬卫渡口":"断冠仪仗";
                area.FindPropertyRelative("normalCount").intValue = i == 0 ? 2 : 1;
                area.FindPropertyRelative("shieldCount").intValue = 0;
                var approach=(Transform)area.FindPropertyRelative("approach").objectReferenceValue;
                keep.Add(approach);
                Vector3 center=new Vector3(0,0,i==0?1:26);
                approach.position=center;
                var slots=area.FindPropertyRelative("positions");
                for(int j=0;j<slots.arraySize;j++)
                {
                    var slot=(Transform)slots.GetArrayElementAtIndex(j).objectReferenceValue;
                    keep.Add(slot); slot.position=center+new Vector3(j==0?-2.6f:j==1?2.6f:0,.5f,2+j*.65f);
                }
            }
            encounterData.ApplyModifiedPropertiesWithoutUndo();
            if (copiedShieldPool != null) Object.DestroyImmediate(copiedShieldPool.gameObject);
            ThroneSummonerSetup.Configure(guards);
            foreach(var child in root.Cast<Transform>().ToArray())
                if(!keep.Contains(child)) Object.DestroyImmediate(child.gameObject);
            root.name="深渊王座";
            mission.Beacon.name="初火渡灯"; mission.Beacon.position=new Vector3(0,.1f,-7);
            mission.Core.name="长夜火种"; mission.Core.position=new Vector3(0,.1f,38);
            player.transform.position=new Vector3(0,1,-5);
            var masonry=Mat("Art/KayKitAltar/圣龛深层石");
            var basalt=Mat("Art/KayKitAltar/圣龛风化冷石");
            var ember=Mat("Art/LostTemple/日轮金");
            var violet=Mat("Materials/MAT_RiftCasterCrystal");
            Transform Model(string id,Vector3 p,Vector3 size,Material material)
            {
                var t=KayKitEntranceSetup.Place(root,id,p,size);
                foreach(var r in t.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial=material;
                return t;
            }
            void Solid(string label,Vector3 p,Vector3 size)
            {
                var t=new GameObject(label).transform; t.SetParent(root,false); t.position=p;
                t.gameObject.AddComponent<BoxCollider>().size=size;
            }
            void Island(float x,float near,float far,float width,int across,int along)
            {
                float length=far-near, z=(near+far)*.5f;
                Solid("玄岩台基",new Vector3(x,-.5f,z),new Vector3(width,1,length));
                for(int i=0;i<across;i++) for(int j=0;j<along;j++)
                    Model((i+j)%3==0?"floor_tile_small_decorated":"floor_tile_small",
                        new Vector3(x-width/2+(i+.5f)*width/across,-.57f,near+(j+.5f)*length/along),
                        new Vector3(width/across,.59f,length/along),masonry);
                foreach(int side in new[]{-1,1})
                {
                    float edge=x+side*(width*.5f+.12f);
                    Solid("断崖护缘",new Vector3(edge,1,z),new Vector3(.32f,4,length));
                    Model("wall_half",new Vector3(edge,-2,z),new Vector3(.6f,2.5f,length),basalt);
                }
            }
            Island(0,-9,8,14,3,3); Island(3,8,21,5,1,4); Island(0,21,42,19,4,4);
            void End(float left,float right,float z)
            {
                Solid("断崖石缘",new Vector3((left+right)/2,1,z),new Vector3(right-left,4,.35f));
                Model("wall_half",new Vector3((left+right)/2,-1.2f,z),new Vector3(right-left,1.85f,.55f),basalt);
            }
            End(-7,7,-9); End(-7,.5f,8); End(5.5f,7,8);
            End(-9.5f,.5f,21); End(5.5f,9.5f,21); End(-9.5f,9.5f,42);
            foreach(int side in new[]{-1,1})
            {
                for(int i=0;i<4;i++)
                {
                    float z=23+i*5;
                    Model("pillar_decorated",new Vector3(side*9,-1,z),new Vector3(1.45f,3.5f+i*.45f,1.45f),basalt);
                    Model("column",new Vector3(side*9,2.55f+i*.45f,z),new Vector3(1.12f,.23f,1.12f),violet);
                }
                for(int j=0;j<3;j++)
                {
                    var p=new Vector3(3+side*3,-4,9+j*5);
                    Model("pillar_decorated",p,new Vector3(1.4f,5,1.4f),basalt);
                    Model("column",p+Vector3.up*5,new Vector3(1,.3f,1),ember);
                }
            }
            // Behind the walkable dais, the stepped stone back and its five points frame the silhouette.
            Model("column",new Vector3(0,-.2f,39.5f),new Vector3(5,1.2f,3),basalt);
            for(int i=-2;i<=2;i++)
            {
                float h=8-Mathf.Abs(i)*1.55f;
                var p=new Vector3(i*1.35f,0,40.8f-Mathf.Abs(i)*.35f);
                Model("pillar_decorated",p,new Vector3(1.48f,h,1.45f),basalt);
                Model("column",p+Vector3.up*h,new Vector3(1.15f,.25f,1.15f),ember);
            }
            var bossRoot=new GameObject("无灯之王"); bossRoot.transform.SetParent(root,false);
            bossRoot.transform.position=new Vector3(0,0,34.5f);
            var boss=bossRoot.AddComponent<ThroneSovereign>();
            var hp=new SerializedObject(boss.GetComponent<Health>());
            hp.FindProperty("maximumHealth").intValue=285; hp.ApplyModifiedPropertiesWithoutUndo();
            var collider=boss.GetComponent<CapsuleCollider>();
            collider.height=3.6f; collider.radius=1; collider.center=Vector3.up*1.8f;
            boss.GetComponent<AudioSource>().playOnAwake=false;
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/CinderMageVisual.prefab"),bossRoot.transform);
            visual.transform.localPosition=Vector3.zero; visual.transform.localRotation=Quaternion.Euler(0,180,0); visual.transform.localScale*=1.9f;
            var zone=new GameObject("王印"); zone.transform.SetParent(bossRoot.transform,false);
            var filter=zone.AddComponent<MeshFilter>(); zone.AddComponent<MeshRenderer>().sharedMaterial=Mat("Materials/MAT_HeavyWarning");
            var b=new SerializedObject(boss);
            b.FindProperty("hunter").objectReferenceValue=player.GetComponent<Health>(); b.FindProperty("guards").objectReferenceValue=guards;
            b.FindProperty("figure").objectReferenceValue=visual.GetComponentInChildren<Animator>();
            b.FindProperty("lantern").objectReferenceValue=player.GetComponentInChildren<LastLight>();
            b.FindProperty("warning").objectReferenceValue=filter; b.ApplyModifiedPropertiesWithoutUndo();
            var quest=new SerializedObject(mission);
            quest.FindProperty("guardian").objectReferenceValue=boss;
            quest.FindProperty("templeGate").objectReferenceValue=null;
            quest.FindProperty("levelTitle").stringValue="深渊王座";
            Set("objectives","肃清烬卫渡口","突破断冠仪仗");
            Set("clearTitles","渡口已清","王座正在苏醒");
            Set("clearDetails","余火照亮东侧长桥。","走到断冠之下，夺回最后的火种。");
            void Set(string prop,string a,string c)
            {
                var items=quest.FindProperty(prop);
                items.GetArrayElementAtIndex(0).stringValue=a; items.GetArrayElementAtIndex(1).stringValue=c;
            }
            quest.ApplyModifiedPropertiesWithoutUndo();
            RenderSettings.fogColor=new Color(.095f,.035f,.13f); RenderSettings.fogDensity=.019f;
            Camera.main.backgroundColor=RenderSettings.fogColor;
            Physics.SyncTransforms(); surface.BuildNavMesh(); AssetDatabase.CreateAsset(surface.navMeshData,NavPath);
            LateExpeditionArt.Install(mission);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
            EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath).Append(new EditorBuildSettingsScene(ScenePath,true)).ToArray();
            AssetDatabase.SaveAssets(); Verify();
        }
        private static Material Mat(string path)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/"+path+".mat");
        private static void Verify()
        {
            var mission=Object.FindFirstObjectByType<AbyssExpedition>();
            var path=new NavMeshPath();
            if(!mission || !(mission.Guardian is ThroneSovereign) || Object.FindFirstObjectByType<TempleRuneGate>() ||
                !NavMesh.CalculatePath(mission.Beacon.position,mission.Core.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)
                throw new InvalidDataException("王座主路或最终守卫缺失。");
        }
    }
}
