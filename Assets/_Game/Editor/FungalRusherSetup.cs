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
    public static class FungalRusherSetup
    {
        private const string ScenePath = "Assets/Scenes/FungalForest.unity";
        private const string Art = "Assets/_Game/Art/FungalForest/";
        private const string PrefabPath = "Assets/_Game/Prefabs/FungalRusher.prefab";
        private const string Visual = "FungalRusherVisual";

        [MenuItem("Tools/深渊猎手/关卡/接入菌角冲猎者")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory("Logs/forest-rusher");
            File.Copy(ScenePath, $"Logs/forest-rusher/before-{DateTime.Now:yyyyMMdd-HHmmss}.unity");
            Configure(Object.FindFirstObjectByType<EnemyWaveSpawner>());
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
        }

        internal static void Configure(EnemyWaveSpawner waves)
        {
            if (waves == null || waves.gameObject.scene.path != ScenePath) throw new InvalidOperationException(ScenePath);
            var data = new SerializedObject(waves);
            var encounters = data.FindProperty("encounters");
            if (encounters.arraySize != 2) throw new InvalidOperationException("菌角冲猎者需要菌林的两处遭遇。");
            for (int i = 0; i < encounters.arraySize; i++)
            {
                var encounter = encounters.GetArrayElementAtIndex(i);
                if (encounter.FindPropertyRelative("rusherCount").intValue == 0 && encounter.FindPropertyRelative("normalCount").intValue < 1)
                    throw new InvalidOperationException("找不到可替换的菌林普通守军。");
            }

            EnsurePrefab();
            string guid = AssetDatabase.AssetPathToGUID(PrefabPath);
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings.FindAssetEntry(guid) == null)
            {
                var entry = settings.CreateOrMoveEntry(guid, settings.DefaultGroup);
                entry.address = "FungalRusher";
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, entry, true);
            }

            var reference = data.FindProperty("rusherPool");
            var pool = reference.objectReferenceValue as EnemyPool;
            if (pool == null)
            {
                pool = new GameObject("菌角冲猎者池").AddComponent<EnemyPool>();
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
                var count = encounter.FindPropertyRelative("rusherCount");
                if (count.intValue != 0) continue;
                encounter.FindPropertyRelative("normalCount").intValue--;
                count.intValue = 1;
                encounter.FindPropertyRelative("title").stringValue = i == 0 ? "菌冠林缘 · 菌角冲猎者" : "孢子母床 · 三重伏击";
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void EnsurePrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
            string visualPath = $"Assets/_Game/Prefabs/Characters/{Visual}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(visualPath) == null)
            {
                const string materialPath = Art + "菌角苔骨.mat";
                var bone = Required<Material>("Assets/_Game/Prefabs/Characters/骷髅.mat");
                var skin = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (skin == null)
                {
                    skin = new Material(bone);
                    skin.SetColor("_BaseColor", new Color(.56f, .98f, .69f));
                    AssetDatabase.CreateAsset(skin, materialPath);
                }
                const string models = "Assets/KayKit/Characters/Skeletons/";
                CharacterModelSetup.CreateVisual(Visual, models + "Skeleton_Warrior.fbx", "EnemyAnimator",
                    skin, 1.05f, models + "Skeleton_Blade.fbx", bone, false);
            }

            var root = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>("Assets/_Game/Prefabs/Enemy.prefab"));
            try
            {
                root.name = "菌角冲猎者";
                var original = root.GetComponentInChildren<Animator>();
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>(visualPath), root.transform);
                visual.transform.SetLocalPositionAndRotation(original.transform.localPosition, original.transform.localRotation);
                original.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(original.gameObject);
                var animation = new SerializedObject(root.GetComponent<EnemyAnimationController>());
                animation.FindProperty("animator").objectReferenceValue = visual.GetComponent<Animator>();
                animation.ApplyModifiedPropertiesWithoutUndo();

                var warning = new GameObject("菌角冲锋预警");
                warning.transform.SetParent(root.transform, false);
                warning.AddComponent<MeshFilter>().sharedMesh = CorridorMesh();
                var renderer = warning.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Required<Material>("Assets/_Game/Materials/MAT_HeavyWarning.mat");
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.enabled = false;

                var audio = root.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = .68f;
                audio.minDistance = 8f;
                audio.maxDistance = 22f;
                audio.dopplerLevel = 0;
                audio.volume = .45f;
                var data = new SerializedObject(root.AddComponent<FungalRusher>());
                data.FindProperty("corridor").objectReferenceValue = renderer;
                data.FindProperty("figure").objectReferenceValue = visual.transform;
                data.FindProperty("sound").objectReferenceValue = audio;
                data.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) == null) throw new IOException(PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Mesh CorridorMesh()
        {
            const string path = Art + "菌角冲锋预警.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            void Quad(float left, float right, float near, float far, float alpha)
            {
                int start = vertices.Count;
                vertices.Add(new Vector3(left, 0, near)); vertices.Add(new Vector3(left, 0, far));
                vertices.Add(new Vector3(right, 0, far)); vertices.Add(new Vector3(right, 0, near));
                for (int i = 0; i < 4; i++) colors.Add(new Color(1, 1, 1, alpha));
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            Quad(-.92f, .92f, .02f, .98f, .3f);
            Quad(-1, -.92f, 0, 1, 1); Quad(.92f, 1, 0, 1, 1);
            Quad(-.92f, .92f, 0, .02f, .85f); Quad(-.92f, .92f, .98f, 1, .95f);
            foreach (float z in new[] { .33f, .7f })
            {
                int start = vertices.Count;
                vertices.Add(new Vector3(-.52f, .002f, z - .08f));
                vertices.Add(new Vector3(.52f, .002f, z - .08f));
                vertices.Add(new Vector3(0, .002f, z));
                for (int i = 0; i < 3; i++) colors.Add(new Color(1, 1, .72f, .94f));
                triangles.AddRange(new[] { start, start + 1, start + 2 });
            }
            mesh = new Mesh { name = "菌角冲锋预警" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static T Required<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new IOException(path);
    }
}
