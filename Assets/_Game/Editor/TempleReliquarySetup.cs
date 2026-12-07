using System.IO;
using AbyssHunter.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace AbyssHunter.EditorTools
{
    public static class TempleReliquarySetup
    {
        private const string Asset = "Assets/_Game/Resources/TempleReliquary.prefab";

        [MenuItem("Tools/深渊猎手/关卡/创建或检查归灯石龛")]
        public static void EnsurePrefab()
        {
            if (File.Exists(Asset))
            {
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(Asset).GetComponent<TempleReliquary>())
                    throw new InvalidDataException(Asset);
                return;
            }
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("归灯石龛");
                SceneManager.MoveGameObjectToScene(root,preview);
                var bronze = Mat("KayKitAltar/圣龛旧铜浮雕");
                var stone = Mat("KayKitAltar/圣龛风化冷石");
                var dark = Mat("KayKitAltar/圣龛深层石");
                var gold = Mat("LostTemple/日轮金");
                var blue = Mat("LostTemple/石印蓝");
                Transform Piece(string id, Vector3 p, Vector3 size, Material surface)
                {
                    var visual=KayKitEntranceSetup.Place(root.transform,id,p,size);
                    foreach (var r in visual.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial=surface;
                    return visual;
                }
                Transform Block(string label, Vector3 p, Vector3 size)
                {
                    var wall=new GameObject(label).transform;
                    wall.SetParent(root.transform,false);
                    wall.localPosition=p+Vector3.up*(size.y*.5f);
                    wall.gameObject.AddComponent<BoxCollider>().size=size;
                    var obstacle=wall.gameObject.AddComponent<NavMeshObstacle>();
                    obstacle.shape=NavMeshObstacleShape.Box; obstacle.size=size;
                    obstacle.carving=true;
                    return wall;
                }
                void Wall(float x,float z,float w,float d)
                {
                    var p=new Vector3(x,0,z);
                    Piece("wall_half",p,new Vector3(w,1.35f,d),bronze);
                    Block("石龛壁",p,new Vector3(w,3,d));
                }
                Wall(-2.6f,0,.42f,5.5f); Wall(2.6f,0,.42f,5.5f);
                Wall(0,-2.57f,5.4f,.42f);
                Wall(-1.96f,2.57f,1.52f,.42f); Wall(1.96f,2.57f,1.52f,.42f);
                var entrance=new Vector3(0,0,2.57f);
                var door=Piece("wall_half",entrance,new Vector3(2.4f,1.78f,.45f),dark);
                var barrier=Block("封石",entrance,new Vector3(2.4f,3,.5f));
                foreach (var x in new[]{-1.42f,1.42f})
                    Piece("pillar_decorated",new Vector3(x,0,2.56f),new Vector3(.64f,2.08f,.76f),stone);
                var roof=Piece("floor_tile_small_broken_A",new Vector3(0,1.51f,0),new Vector3(5.45f,.48f,5.5f),stone);
                var plate=Piece("column",new Vector3(0,1.97f,.35f),new Vector3(2.25f,.13f,2.25f),bronze);
                plate.SetParent(roof,true);
                Transform Moon(string name, Material material, float height,float width)
                {
                    var line=new GameObject(name).AddComponent<LineRenderer>();
                    line.transform.SetParent(plate,false);
                    line.transform.position=new Vector3(0,height,.35f);
                    line.useWorldSpace=false; line.sharedMaterial=material;
                    line.widthMultiplier=width; line.positionCount=33;
                    for (int i=0;i<33;i++)
                    {
                        float a=(35+290*i/32f)*Mathf.Deg2Rad;
                        line.SetPosition(i,new Vector3(Mathf.Cos(a)*.72f,0,Mathf.Sin(a)*.72f));
                    }
                    return line.transform;
                }
                Moon("残月刻痕",blue,2.13f,.08f);
                var sign=Moon("回照月纹",gold,2.16f,.14f);
                sign.gameObject.SetActive(false);
                var offering=Piece("column",new Vector3(0,.04f,-1.25f),new Vector3(1.8f,.62f,1.35f),bronze);
                var embers=new GameObject("守灯人封存的两枚余烬");
                embers.transform.SetParent(offering,false);
                foreach (var x in new[]{-.32f,.32f})
                {
                    var ember=Piece("pillar_decorated",new Vector3(x,.68f,-1.25f),new Vector3(.23f,.52f,.25f),gold);
                    ember.SetParent(embers.transform,true);
                }
                var data=new SerializedObject(root.AddComponent<TempleReliquary>());
                void Link(string field,Object value) => data.FindProperty(field).objectReferenceValue=value;
                Link("door",door); Link("roof",roof); Link("obstruction",barrier.gameObject);
                Link("offering",offering); Link("inscription",sign.gameObject); Link("embers",embers);
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root,Asset,out bool saved);
                if (!saved) throw new IOException(Asset);
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }
        private static Material Mat(string path) =>
            AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/"+path+".mat");
    }
}
