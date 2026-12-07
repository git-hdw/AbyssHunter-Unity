using System;
using System.Collections.Generic;
using System.IO;
using AbyssHunter.Enemy;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AbyssHunter.EditorTools
{
    public static class TempleShieldbearerSetup
    {
        private const string ScenePath = "Assets/Scenes/LostTemple.unity";
        private const string PrefabPath = "Assets/_Game/Prefabs/TempleShieldbearer.prefab";
        private const string VisualName = "ShieldbearerVisual";
        private const string Art = "Assets/_Game/Art/LostTemple/";

        [MenuItem("Tools/深渊猎手/关卡/接入石印仪卫")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var waves = Object.FindFirstObjectByType<EnemyWaveSpawner>();
            Directory.CreateDirectory("Logs/temple-shield");
            File.Copy(ScenePath, $"Logs/temple-shield/before-{DateTime.Now:yyyyMMdd-HHmmss}.unity");
            Configure(waves);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
        }

        internal static void Configure(EnemyWaveSpawner waves)
        {
            if (waves == null || waves.gameObject.scene.path != ScenePath) throw new InvalidOperationException(ScenePath);
            var data = new SerializedObject(waves);
            var encounters = data.FindProperty("encounters");
            if (encounters.arraySize != 2) throw new InvalidOperationException("石印仪卫需要圣殿的两处遭遇。");
            for (int i = 0; i < encounters.arraySize; i++)
            {
                var encounter = encounters.GetArrayElementAtIndex(i);
                int shieldCount = encounter.FindPropertyRelative("shieldCount").intValue;
                if (shieldCount == 0 && encounter.FindPropertyRelative("normalCount").intValue < 1)
                    throw new InvalidOperationException("找不到可替换的圣殿普通守军。");
            }

            EnsurePrefab();
            string guid = AssetDatabase.AssetPathToGUID(PrefabPath);
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings.FindAssetEntry(guid) == null)
            {
                var entry = settings.CreateOrMoveEntry(guid, settings.DefaultGroup);
                entry.address = "TempleShieldbearer";
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, entry, true);
            }

            var reference = data.FindProperty("shieldPool");
            var pool = reference.objectReferenceValue as EnemyPool;
            if (pool == null)
            {
                pool = new GameObject("石印仪卫池").AddComponent<EnemyPool>();
                pool.transform.SetParent(waves.transform, false);
                reference.objectReferenceValue = pool;
            }
            var poolData = new SerializedObject(pool);
            poolData.FindProperty("enemyPrefabReference.m_AssetGUID").stringValue = guid;
            poolData.FindProperty("initialSize").intValue = 1;
            poolData.ApplyModifiedPropertiesWithoutUndo();

            for (int i = 0; i < encounters.arraySize; i++)
            {
                var encounter = encounters.GetArrayElementAtIndex(i);
                var count = encounter.FindPropertyRelative("shieldCount");
                if (count.intValue > 0) continue;
                encounter.FindPropertyRelative("normalCount").intValue--;
                count.intValue = 1;
                encounter.FindPropertyRelative("title").stringValue = i == 0
                    ? "三印外庭 · 石印仪卫" : "日冕内殿 · 三重守军";
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void EnsurePrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
            const string models = "Assets/KayKit/Characters/Skeletons/";
            string visualPath = $"Assets/_Game/Prefabs/Characters/{VisualName}.prefab";
            var bones = Required<Material>("Assets/_Game/Prefabs/Characters/骷髅.mat");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(visualPath) == null)
                CharacterModelSetup.CreateVisual(VisualName, models + "Skeleton_Warrior.fbx", "EnemyAnimator",
                    bones, 1.08f, models + "Skeleton_Blade.fbx", bones, false);

            var root = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>("Assets/_Game/Prefabs/Enemy.prefab"));
            try
            {
                root.name = "石印仪卫";
                var original = root.GetComponentInChildren<Animator>();
                var model = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>(visualPath), root.transform);
                model.transform.SetLocalPositionAndRotation(original.transform.localPosition, original.transform.localRotation);
                original.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(original.gameObject);
                var animations = new SerializedObject(root.GetComponent<EnemyAnimationController>());
                animations.FindProperty("animator").objectReferenceValue = model.GetComponent<Animator>();
                animations.ApplyModifiedPropertiesWithoutUndo();

                var barrier = new GameObject("石印符盾");
                barrier.transform.SetParent(root.transform, false);
                barrier.transform.localPosition = new Vector3(0, .35f, .73f);
                barrier.AddComponent<MeshFilter>().sharedMesh = ShieldMesh();
                var renderer = barrier.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] { Required<Material>(Art + "石印蓝.mat"), Required<Material>(Art + "日轮金.mat") };
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                barrier.SetActive(false);

                var audio = root.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = .65f;
                audio.minDistance = 7;
                audio.maxDistance = 22;
                audio.dopplerLevel = 0;
                audio.volume = .45f;
                var data = new SerializedObject(root.AddComponent<TempleShieldbearer>());
                data.FindProperty("barrier").objectReferenceValue = barrier;
                data.FindProperty("sound").objectReferenceValue = audio;
                data.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) == null) throw new IOException(PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Mesh ShieldMesh()
        {
            const string path = Art + "石印符盾.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var outline = new Vector2[] { new(-.58f,.47f), new(-.42f,.66f), new(.42f,.66f), new(.58f,.47f),
                new(.49f,-.28f), new(0,-.68f), new(-.49f,-.28f) };
            var vertices = new List<Vector3>();
            var plate = new List<int>();
            var trim = new List<int>();
            for (int side = -1; side <= 1; side += 2)
            {
                int center = vertices.Count;
                vertices.Add(new Vector3(0, 0, .1f * side));
                foreach (var point in outline) vertices.Add(new Vector3(point.x * .88f, point.y * .88f, .064f * side));
                foreach (var point in outline) vertices.Add(new Vector3(point.x, point.y, 0));
                for (int i = 0; i < outline.Length; i++)
                {
                    int a = center + 1 + i;
                    int b = center + 1 + (i + 1) % outline.Length;
                    AddFace(plate, center, a, b, side);
                    AddFace(trim, a, a + outline.Length, b + outline.Length, side);
                    AddFace(trim, a, b + outline.Length, b, side);
                }
                for (int mark = -1; mark <= 1; mark++)
                {
                    float x = .19f * mark;
                    float height = mark == 0 ? .31f : .2f;
                    int a = vertices.Count;
                    vertices.Add(new Vector3(x, height, .11f * side));
                    vertices.Add(new Vector3(x + .05f, 0, .11f * side));
                    vertices.Add(new Vector3(x, -height, .11f * side));
                    vertices.Add(new Vector3(x - .05f, 0, .11f * side));
                    AddFace(trim, a, a + 1, a + 2, side);
                    AddFace(trim, a, a + 2, a + 3, side);
                }
            }
            mesh = new Mesh { name = "石印符盾", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(plate, 0);
            mesh.SetTriangles(trim, 1);
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void AddFace(List<int> indices, int a, int b, int c, int side)
        {
            indices.Add(a);
            indices.Add(side > 0 ? c : b);
            indices.Add(side > 0 ? b : c);
        }

        private static T Required<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new IOException(path);
    }
}
