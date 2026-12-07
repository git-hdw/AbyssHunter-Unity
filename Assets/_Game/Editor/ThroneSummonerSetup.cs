using System;
using System.IO;
using System.Linq;
using AbyssHunter.Combat;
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
    public static class ThroneSummonerSetup
    {
        private const string ScenePath = "Assets/Scenes/AbyssThrone.unity";
        private const string PrefabPath = "Assets/_Game/Prefabs/GraveSummoner.prefab";

        [MenuItem("Tools/深渊猎手/关卡/接入断冠召祭者")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory("Logs/throne-summoner");
            File.Copy(ScenePath, $"Logs/throne-summoner/before-{DateTime.Now:yyyyMMdd-HHmmss}.unity");
            Configure(Object.FindFirstObjectByType<EnemyWaveSpawner>());
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
        }

        internal static void Configure(EnemyWaveSpawner waves)
        {
            if (waves == null || waves.gameObject.scene.path != ScenePath) throw new InvalidOperationException(ScenePath);
            var data = new SerializedObject(waves);
            var encounters = data.FindProperty("encounters");
            var pool = data.FindProperty("casterPool").objectReferenceValue as EnemyPool;
            if (encounters.arraySize != 2 || pool == null ||
                encounters.GetArrayElementAtIndex(1).FindPropertyRelative("casterCount").intValue != 1)
                throw new InvalidOperationException("断冠台需要恰好一名法师供召祭者替换。");

            EnsureSummoner();
            string guid = AssetDatabase.AssetPathToGUID(PrefabPath);
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings.FindAssetEntry(guid) == null)
            {
                var entry = settings.CreateOrMoveEntry(guid, settings.DefaultGroup);
                entry.address = "GraveSummoner";
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, entry, true);
            }

            var poolData = new SerializedObject(pool);
            poolData.FindProperty("enemyPrefabReference.m_AssetGUID").stringValue = guid;
            poolData.ApplyModifiedPropertiesWithoutUndo();
            encounters.GetArrayElementAtIndex(1).FindPropertyRelative("title").stringValue = "断冠台 · 召祭仪仗";
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void EnsureSummoner()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
            var shade = EnsureShade();
            var root = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>("Assets/_Game/Prefabs/RiftCaster.prefab"));
            try
            {
                root.name = "断冠召祭者";
                var mage = root.transform.Find("CinderMageVisual").GetComponent<Animator>();
                var hood = mage.GetComponentsInChildren<Renderer>().Single(r => r.name == "Skeleton_Mage_Hat");
                hood.sharedMaterials = hood.sharedMaterials.Select(_ => Required<Material>("Assets/_Game/Materials/MAT_RiftCasterCrystal.mat")).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(hood);

                var circle = new GameObject("残影召祭环");
                circle.transform.SetParent(root.transform, false);
                var seal = circle.AddComponent<MeshFilter>();
                var renderer = circle.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Required<Material>("Assets/_Game/Materials/MAT_HeavyWarning.mat");
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.enabled = false;

                var sound = root.AddComponent<AudioSource>();
                sound.playOnAwake = false;
                sound.spatialBlend = .65f;
                sound.minDistance = 8;
                sound.maxDistance = 22;
                sound.dopplerLevel = 0;
                sound.volume = .45f;
                var data = new SerializedObject(root.AddComponent<GraveSummoner>());
                data.FindProperty("shadePrefab").objectReferenceValue = shade;
                data.FindProperty("seal").objectReferenceValue = seal;
                data.FindProperty("figure").objectReferenceValue = mage;
                data.FindProperty("sound").objectReferenceValue = sound;
                data.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) == null) throw new IOException(PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static PooledEnemy EnsureShade()
        {
            const string path = "Assets/_Game/Prefabs/GraveShade.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<PooledEnemy>();
            const string skinPath = "Assets/_Game/Materials/MAT_GraveShade.mat";
            var skin = AssetDatabase.LoadAssetAtPath<Material>(skinPath);
            if (skin == null)
            {
                skin = new Material(Required<Material>("Assets/_Game/Prefabs/Characters/骷髅.mat"));
                skin.SetColor("_BaseColor", new Color(.55f, .48f, 1f));
                skin.EnableKeyword("_EMISSION");
                skin.SetColor("_EmissionColor", new Color(.18f, .075f, .45f));
                AssetDatabase.CreateAsset(skin, skinPath);
            }
            var root = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>("Assets/_Game/Prefabs/Enemy.prefab"));
            try
            {
                root.name = "断冠残影";
                foreach (var drop in root.GetComponents<EnemyItemDrop>())
                {
                    drop.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(drop);
                }
                foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => skin).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                var life = new SerializedObject(root.GetComponent<Health>());
                life.FindProperty("maximumHealth").intValue = 40;
                life.ApplyModifiedPropertiesWithoutUndo();
                var ai = new SerializedObject(root.GetComponent<EnemyController>());
                ai.FindProperty("damage").intValue = 8;
                ai.ApplyModifiedPropertiesWithoutUndo();
                root.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (saved == null) throw new IOException(path);
                return saved.GetComponent<PooledEnemy>();
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static T Required<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new IOException(path);
    }
}
