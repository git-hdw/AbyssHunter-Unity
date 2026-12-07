using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbyssHunter.Enemy;
using AbyssHunter.Inventory;
using AbyssHunter.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AbyssHunter.EditorTools
{
    public static class FungalTrailSetup
    {
        private const string Forest = "Assets/Scenes/FungalForest.unity";
        private const string Art = "Assets/_Game/Art/FungalForest/";
        // X, southern edge, northern edge. The trail bends north and opens into a shelf.
        private static readonly Vector3[] Sections = {
            new(-8.75f,-2.8f,.8f), new(-10.5f,-2.6f,.6f), new(-12.4f,-2.2f,.45f),
            new(-14.2f,-1.45f,1.2f), new(-15.7f,-1.2f,2.7f), new(-17.9f,-1.6f,4f),
            new(-20f,-1.1f,3.8f), new(-21f,.2f,2.7f)
        };

        [MenuItem("Tools/深渊猎手/关卡/接入菌林采药人支路 #&F8")]
        public static void AddToForest()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(Forest);
            var mission = Object.FindFirstObjectByType<AbyssExpedition>();
            var trail = mission.GetComponentInChildren<MyceliumTrail>(true);
            if (trail != null && trail.transform.Find("隐生栈菌与采药营地/菌丝脉络") != null) return;
            Directory.CreateDirectory("Logs/p2-trail");
            File.Copy(Forest, "Logs/p2-trail/forest-before-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity");
            if (trail == null) Install(mission);
            else FinishArt(trail);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(Forest);
            AssetDatabase.SaveAssets();
        }

        internal static void Install(AbyssExpedition mission)
        {
            if (mission.gameObject.scene.path != Forest) throw new InvalidOperationException("需要腐化菌林场景");
            var root = mission.transform;
            var bank = root.GetComponentsInChildren<BoxCollider>().Single(c =>
                c.name == "菌根边界" && (c.transform.position - new Vector3(-9,1,-1)).sqrMagnitude < .001f);
            var anchor = Node(root,"采药人的菌脉",new Vector3(-8.5f,.65f,-1));
            var guide = anchor.gameObject.AddComponent<Light>();
            guide.color = new Color(.43f,.94f,.65f); guide.range = 3; guide.intensity = .45f;
            var crossing = Node(anchor,"隐生栈菌与采药营地",Vector3.zero);
            var underside = Material("腐殖断层"); var top = Material("青黛菌盖"); var rim = Material("荧光菌褶");
            var mesh = ShelfMesh();
            crossing.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            crossing.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[]{top,rim,underside};
            crossing.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            // The existing bank remains solid until the lantern reveals the crossing.
            Rail(crossing,new Vector3(-9,0,-5),new Vector3(-9,0,-2.8f));
            Rail(crossing,new Vector3(-9,0,.8f),new Vector3(-9,0,3));
            for(int i=1;i<Sections.Length;i++)
            {
                Rail(crossing,Edge(i-1,false),Edge(i,false));
                Rail(crossing,Edge(i-1,true),Edge(i,true));
            }
            Rail(crossing,Edge(Sections.Length-1,false),Edge(Sections.Length-1,true));

            var mushroom = AssetDatabase.LoadAssetAtPath<Mesh>(Art+"菌冠.asset");
            var stem = Material("纤维菌柄");
            void Cluster(Transform parent,Vector3 center,float size)
            {
                for (int i=0;i<3;i++)
                {
                    var t=Node(parent,"灯蕈",center+new Vector3(i*.27f,0,Mathf.Sin(i*2)*.26f));
                    t.localScale=Vector3.one*(size*(1-i*.18f));
                    t.rotation=Quaternion.Euler(0,37*i,i*9);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mushroom;
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{stem,rim,top};
                }
            }
            Cluster(anchor,new Vector3(-8.5f,0,-2.5f),.52f);
            Cluster(anchor,new Vector3(-8.5f,0,.5f),.34f);
            Cluster(crossing,new Vector3(-12.5f,0,-2.1f),.42f);
            Cluster(crossing,new Vector3(-16.4f,0,2.55f),.6f);
            Cluster(crossing,new Vector3(-20f,0,2.1f),.88f);
            var camp=Node(crossing,"采药人遗灯",new Vector3(-18.3f,.65f,1.2f));
            var ember=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(ember.GetComponent<Collider>());
            ember.name="旧灯余烬"; ember.transform.SetParent(camp,false);
            ember.transform.localScale=new Vector3(.24f,.43f,.24f);
            ember.GetComponent<Renderer>().sharedMaterial=Material("火种琥珀");
            var warmth=camp.gameObject.AddComponent<Light>();
            warmth.color=new Color(1,.56f,.17f); warmth.intensity=2.2f; warmth.range=4;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pickup_HealthPotion.prefab");
            var potion=(GameObject)PrefabUtility.InstantiatePrefab(prefab,crossing);
            potion.name="采药人的生命药水"; potion.transform.position=camp.position+Vector3.right*.75f;
            var pickup=new SerializedObject(potion.GetComponent<PickupItem>());
            pickup.FindProperty("item").objectReferenceValue=AssetDatabase.LoadAssetAtPath<HealingItemData>("Assets/_Game/Items/HealthPotion.asset");
            pickup.ApplyModifiedPropertiesWithoutUndo();
            crossing.gameObject.SetActive(false);

            var trail=anchor.gameObject.AddComponent<MyceliumTrail>();
            var data=new SerializedObject(trail);
            data.FindProperty("lantern").objectReferenceValue=Object.FindFirstObjectByType<LastLight>();
            data.FindProperty("encounters").objectReferenceValue=Object.FindFirstObjectByType<EnemyWaveSpawner>();
            data.FindProperty("bank").objectReferenceValue=bank;
            data.FindProperty("camp").objectReferenceValue=camp;
            data.FindProperty("crossing").objectReferenceValue=crossing.gameObject;
            data.FindProperty("guide").objectReferenceValue=guide;
            data.ApplyModifiedPropertiesWithoutUndo();
            var quest=new SerializedObject(mission);
            quest.FindProperty("myceliumTrail").objectReferenceValue=trail;
            quest.ApplyModifiedPropertiesWithoutUndo();
            FinishArt(trail);
        }

        private static void FinishArt(MyceliumTrail trail)
        {
            var data=new SerializedObject(trail);
            var crossing=((GameObject)data.FindProperty("crossing").objectReferenceValue).transform;
            var camp=(Transform)data.FindProperty("camp").objectReferenceValue;
            var lantern=(LastLight)data.FindProperty("lantern").objectReferenceValue;
            var caps=trail.transform.parent.Cast<Transform>().Where(t=>t.name=="菌冠" && t.position.x < -7 &&
                t.position.x > -12 && t.position.z > -6.3f && t.position.z < 1.4f).ToArray();
            var list=data.FindProperty("concealingCaps"); list.arraySize=caps.Length;
            for(int i=0;i<caps.Length;i++) list.GetArrayElementAtIndex(i).objectReferenceValue=caps[i].gameObject;
            data.ApplyModifiedPropertiesWithoutUndo();

            var frame=Node(camp,"旧灯铁架",camp.position);
            foreach(Transform part in lantern.transform)
            {
                if(!part.TryGetComponent<MeshFilter>(out var filter) || part.name=="微光火苗") continue;
                var metal=Node(frame,part.name,frame.position);
                metal.localPosition=part.localPosition; metal.localRotation=part.localRotation; metal.localScale=part.localScale;
                metal.gameObject.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                metal.gameObject.AddComponent<MeshRenderer>().sharedMaterials=part.GetComponent<MeshRenderer>().sharedMaterials;
            }
            frame.localScale=Vector3.one*2.15f; frame.localRotation=Quaternion.Euler(-6,19,7);
            var veins=Node(crossing,"菌丝脉络",Vector3.zero);
            const string path=Art+"菌丝脉络.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh==null)
            {
                var verts=new List<Vector3>(); var indices=new List<int>();
                void Ribbon(Vector3 a,Vector3 b,float width,float tip)
                {
                    var lateral=Vector3.Cross(Vector3.up,(b-a).normalized); int n=verts.Count;
                    verts.AddRange(new[]{a-lateral*width,a+lateral*width,b+lateral*tip,b-lateral*tip});
                    indices.AddRange(new[]{n,n+2,n+1,n,n+3,n+2});
                }
                for(int i=1;i<Sections.Length;i++)
                {
                    Vector3 Spine(int k)=>Vector3.Lerp(Edge(k,false),Edge(k,true),.47f+.09f*Mathf.Sin(k*2))+Vector3.up*.012f;
                    var a=Spine(i-1); var b=Spine(i);
                    Ribbon(a,b,.044f,.044f);
                    foreach(bool north in new[]{false,true})
                    {
                        var branch=Vector3.Lerp(a,b,north?.42f:.18f);
                        var nearEdge=Vector3.Lerp(b,Edge(i,north)+Vector3.up*.012f,.83f);
                        Ribbon(branch,nearEdge,.032f,.008f);
                    }
                }
                mesh=new Mesh{name="菌丝脉络"}; mesh.SetVertices(verts); mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals(); AssetDatabase.CreateAsset(mesh,path);
            }
            veins.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            veins.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Material("荧光菌褶");
        }

        private static Vector3 Edge(int i,bool north)
        {
            var s=Sections[i]; return new Vector3(s.x,.035f,north ? s.z : s.y);
        }

        private static Mesh ShelfMesh()
        {
            const string path=Art+"层生栈菌.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing!=null) return existing;
            var vertices=new List<Vector3>();
            var groups=new[]{new List<int>(),new List<int>(),new List<int>()};
            void Quad(int group,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int n=vertices.Count; vertices.AddRange(new[]{a,b,c,d});
                groups[group].AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            for(int i=1;i<Sections.Length;i++)
            {
                var a=Edge(i-1,false); var b=Edge(i,false); var c=Edge(i,true); var d=Edge(i-1,true);
                Quad(0,a,b,c,d);
                foreach(var (from,to) in new[]{(b,a),(d,c)})
                {
                    var low=Vector3.down*.12f;
                    Quad(1,from,to,to+low,from+low);
                    float dz=from.z+to.z < b.z+c.z ? .4f : -.4f;
                    var taper=new Vector3(0,-.85f,dz);
                    Quad(2,from+low,to+low,to+taper,from+taper);
                }
            }
            var end=Sections.Length-1;
            var south=Edge(end,false); var north=Edge(end,true);
            Quad(2,north,south,south+Vector3.down*.85f,north+Vector3.down*.85f);
            var mesh=new Mesh{name="层生栈菌"}; mesh.SetVertices(vertices); mesh.subMeshCount=3;
            for(int i=0;i<3;i++) mesh.SetTriangles(groups[i],i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh,path);
            return mesh;
        }
        private static Transform Node(Transform parent,string name,Vector3 position)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false); t.position=position; return t;
        }
        private static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>(Art+name+".mat");
        private static void Rail(Transform parent,Vector3 a,Vector3 b)
        {
            var t=Node(parent,"栈菌边沿",(a+b)*.5f+Vector3.up*.85f);
            t.rotation=Quaternion.LookRotation(b-a);
            t.gameObject.AddComponent<BoxCollider>().size=new Vector3(.18f,2,Vector3.Distance(a,b)+.12f);
        }
    }
}
