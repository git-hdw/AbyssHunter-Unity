using System;
using System.IO;
using AbyssHunter.Character;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using AbyssHunter.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AbyssHunter.EditorTools
{
    public static class FungalGuardianSetup
    {
        private const string ScenePath="Assets/Scenes/FungalForest.unity";
        private const string Art="Assets/_Game/Art/FungalForest/";
        [MenuItem("Tools/深渊猎手/关卡/接入菌林守卫 #&F9")]
        public static void Add()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var mission=Object.FindFirstObjectByType<AbyssExpedition>();
            if(mission.GetComponentInChildren<FungalGuardian>(true)!=null) return;
            Directory.CreateDirectory("Logs/p2-guardian");
            File.Copy(ScenePath,"Logs/p2-guardian/before-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
            Install(mission);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
        }
        internal static void Install(AbyssExpedition mission)
        {
            if(mission.gameObject.scene.path!=ScenePath) throw new InvalidOperationException(ScenePath);
            var root=Child(mission.transform,"菌林守卫",new Vector3(5,0,30.5f));
            var hp=root.gameObject.AddComponent<Health>();
            var stats=new SerializedObject(hp);
            stats.FindProperty("maximumHealth").intValue=235;
            stats.FindProperty("destroyOnDeath").boolValue=false; stats.ApplyModifiedPropertiesWithoutUndo();
            var hit=root.gameObject.AddComponent<CapsuleCollider>(); hit.radius=1.05f; hit.height=3.3f; hit.center=Vector3.up*1.65f;
            var sound=root.gameObject.AddComponent<AudioSource>(); sound.playOnAwake=false; sound.volume=.43f;
            var crown=Child(root,"裂冠菌体",Vector3.zero);
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"菌冠.asset");
            Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Art+name+".mat");
            var stalk=Mat("纤维菌柄"); var gills=Mat("荧光菌褶"); var purple=Mat("紫孢菌盖"); var teal=Mat("青黛菌盖");
            void Cap(Vector3 pos,Vector3 scale,float lean,Material skin)
            {
                var t=Child(crown,"守卫菌冠",pos); t.localRotation=Quaternion.Euler(0,24,lean); t.localScale=scale;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{stalk,gills,skin};
            }
            Cap(Vector3.zero,new Vector3(1.6f,1.85f,1.35f),-7,purple);
            for(int side=-1;side<=1;side+=2)
            {
                Cap(new Vector3(side*.45f,.05f,0),new Vector3(.82f,1.1f,.86f),-side*34,teal);
                Cap(new Vector3(side*.63f,0,-.25f),new Vector3(.53f,.55f,.58f),-side*48,purple);
                var eye=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(eye.GetComponent<Collider>()); eye.name="琥珀孢眼";
                eye.transform.SetParent(crown,false); eye.transform.localPosition=new Vector3(.22f+side*.20f,1.82f,-.29f);
                eye.transform.localScale=new Vector3(.25f,.18f,.26f); eye.GetComponent<Renderer>().sharedMaterial=Mat("火种琥珀");
            }
            var zone=Child(root,"攻击预警",Vector3.zero);
            var filter=zone.gameObject.AddComponent<MeshFilter>();
            zone.gameObject.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/MAT_HeavyWarning.mat");
            var boss=root.gameObject.AddComponent<FungalGuardian>();
            var data=new SerializedObject(boss);
            data.FindProperty("hunter").objectReferenceValue=Object.FindFirstObjectByType<PlayerMovement>().GetComponent<Health>();
            data.FindProperty("lantern").objectReferenceValue=Object.FindFirstObjectByType<LastLight>();
            data.FindProperty("guards").objectReferenceValue=Object.FindFirstObjectByType<EnemyWaveSpawner>();
            data.FindProperty("crown").objectReferenceValue=crown;
            data.FindProperty("warning").objectReferenceValue=filter; data.ApplyModifiedPropertiesWithoutUndo();
            var quest=new SerializedObject(mission); quest.FindProperty("guardian").objectReferenceValue=boss;
            var titles=quest.FindProperty("clearTitles"); var details=quest.FindProperty("clearDetails");
            titles.GetArrayElementAtIndex(1).stringValue="母床深处传来震动";
            details.GetArrayElementAtIndex(1).stringValue="守军已散，盘踞核心的古菌正在苏醒。";
            quest.ApplyModifiedPropertiesWithoutUndo();
        }
        private static Transform Child(Transform parent,string name,Vector3 local)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false); t.localPosition=local; return t;
        }
    }
}
