using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbyssHunter.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AbyssHunter.EditorTools
{
    internal static partial class LateExpeditionArt
    {
        internal const string RootName = "晚期远征 · 环境美术";
        private const string Art = "Assets/_Game/Art/LateExpeditions";
        internal static readonly string[] Scenes = { "FungalForest", "LostTemple", "AbyssThrone" };

        [MenuItem("Tools/深渊猎手/环境/应用后三关美术")]
        internal static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string original = SceneManager.GetActiveScene().path;
            string backup = "Logs/late-art/scene-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Directory.CreateDirectory(backup);
            var report = new List<string>();
            try
            {
                foreach (string name in Scenes)
                {
                    string path = $"Assets/Scenes/{name}.unity";
                    File.Copy(path, Path.Combine(backup, name + ".unity"));
                    var scene = EditorSceneManager.OpenScene(path);
                    var mission = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AbyssExpedition>()).Single();
                    string before = GameplaySnapshot(scene);
                    Install(mission);
                    if (GameplaySnapshot(scene) != before)
                        throw new InvalidOperationException($"{name} 的碰撞、导航或玩法组件发生变化。");
                    var route = new NavMeshPath();
                    if (!NavMesh.CalculatePath(mission.Beacon.position, mission.Core.position, NavMesh.AllAreas, route) ||
                        route.status != NavMeshPathStatus.PathComplete)
                        throw new InvalidOperationException($"{name} 缺少可走的归途。");
                    var renderers = mission.transform.Find(RootName).GetComponentsInChildren<MeshRenderer>();
                    report.Add($"PASS | {name}: {renderers.Length} display renderers; gameplay and NavMesh intact");
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException(path);
                }
                AssetDatabase.SaveAssets();
                File.WriteAllLines("Logs/late-art/structure.txt", report);
            }
            finally
            {
                if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original);
            }
        }

        internal static void Install(AbyssExpedition mission)
        {
            string scene = mission.gameObject.scene.name;
            if (!Scenes.Contains(scene)) throw new ArgumentOutOfRangeException(nameof(mission), scene);
            if (!AssetDatabase.IsValidFolder(Art)) AssetDatabase.CreateFolder("Assets/_Game/Art", "LateExpeditions");
            var parent = mission.transform;
            var previous = parent.Find(RootName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var root = Node(parent, RootName, Vector3.zero);
            switch (scene)
            {
                case "FungalForest": Forest(parent, root); break;
                case "LostTemple": Temple(root); break;
                case "AbyssThrone": Throne(root); break;
            }
            var exclude = root.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
            exclude.ignoreFromBuild = true;
        }

        private static string GameplaySnapshot(Scene scene) => string.Join("\n", scene.GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<Component>(true))
            .Where(c => c != null && (c is Collider || c is MonoBehaviour) &&
                !c.GetComponentsInParent<Transform>(true).Any(t => t.name == RootName))
            .OrderBy(c => c.GetInstanceID())
            .Select(c => $"{c.GetInstanceID()}:{EditorJsonUtility.ToJson(c)}:{EditorJsonUtility.ToJson(c.transform)}"));

        private static Transform Node(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.position = position;
            return node;
        }

        private static T Asset<T>(string name, T asset, string extension) where T : Object
        {
            string path = $"{Art}/{name}.{extension}";
            asset.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            EditorUtility.CopySerialized(asset, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(asset);
            return existing;
        }

        private static Material Paint(string name, Color color, float emission = 0, Texture texture = null)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .21f);
            material.SetTexture("_BaseMap", texture);
            if (emission > 0)
            {
                material.SetColor("_EmissionColor", color * emission);
                material.EnableKeyword("_EMISSION");
            }
            return Asset(name, material, "mat");
        }

        private static void Mood(Transform root, Color fog, Color fill, float density, float strength)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = density;
            foreach (var camera in root.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>()))
                if (camera.CompareTag("MainCamera")) camera.backgroundColor = fog;
            var sun = root.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>())
                .First(l => l.type == LightType.Directional);
            sun.color = fill;
            sun.intensity = strength;
        }

        private static void Lamp(Transform root, string name, Vector3 at, Color color, float intensity, float range)
        {
            var light = Node(root, name, at).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static void Module(Transform root, string id, Vector3 at, Vector3 size, Material material, float yaw = 0, float tilt = 0)
        {
            var module = KayKitEntranceSetup.Place(root, id, at, size);
            if (module.GetComponentInChildren<Collider>(true) != null)
                throw new InvalidOperationException(id + " contains a collider");
            module.rotation = Quaternion.Euler(tilt, yaw, 0);
            foreach (var renderer in module.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(module);
        }

        private sealed class Shape
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<Vector2> uv = new();
            private readonly List<int> indices = new();

            public void Lathe(int sides, Vector2[] profile, Func<Vector3, Vector3> pose, float irregularity = 0, float phase = 0)
            {
                int start = vertices.Count;
                for (int row = 0; row < profile.Length; row++)
                    for (int i = 0; i < sides; i++)
                    {
                        float angle = i * (2 * Mathf.PI / sides);
                        float scallop = Mathf.Sin(angle * 3 + phase) + .46f * Mathf.Cos(angle * 5 - phase);
                        float r = profile[row].x * (1 + irregularity * scallop);
                        float h = profile[row].y + Mathf.Cos(angle * 2 + phase) * irregularity * Mathf.Min(r, .8f);
                        var v = new Vector3(Mathf.Cos(angle) * r, h, Mathf.Sin(angle) * r);
                        vertices.Add(pose(v));
                        uv.Add(new Vector2(.5f + v.x * .45f, .5f + v.z * .45f));
                        if (row == 0) continue;
                        int a = start + (row - 1) * sides + i;
                        int b = start + (row - 1) * sides + (i + 1) % sides;
                        indices.AddRange(new[] { a, a + sides, b, b, a + sides, b + sides });
                    }
            }

            public void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                int first = vertices.Count;
                foreach (var v in new[] { a, b, c })
                {
                    vertices.Add(v);
                    uv.Add(new Vector2(v.x, v.z));
                }
                indices.AddRange(new[] { first, first + 1, first + 2 });
            }

            public void Ribbon(Vector3[] points, float width)
            {
                for (int i = 1; i < points.Length; i++)
                {
                    Vector3 a = points[i - 1], b = points[i];
                    Vector3 offset = Vector3.Cross((b - a).normalized, Vector3.up) * (width * .5f);
                    Triangle(a + offset, b + offset, a - offset);
                    Triangle(a - offset, b + offset, b - offset);
                }
            }

            public void Arc(Vector3 at, Quaternion tilt, float radius, float width, float from, float to, int segments)
            {
                Vector3 Point(float a, float r) => at + tilt * new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                for (int i = 0; i < segments; i++)
                {
                    float a = Mathf.Lerp(from, to, (float)i / segments), b = Mathf.Lerp(from, to, (i + 1f) / segments);
                    Vector3 outer = Point(a, radius), inner = Point(a, radius - width);
                    Vector3 next = Point(b, radius), inside = Point(b, radius - width);
                    Triangle(outer, inner, next); Triangle(inner, inside, next);
                }
            }

            public void Bake(Transform root, string name, Material material)
            {
                if (vertices.Count == 0) return;
                var mesh = new Mesh();
                if (vertices.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                var node = Node(root, name, Vector3.zero);
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = Asset(name, mesh, "asset");
                var renderer = node.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
