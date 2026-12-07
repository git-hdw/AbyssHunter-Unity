using System.Linq;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using AbyssHunter.UI;
using UnityEngine;
using UnityEngine.AI;

namespace AbyssHunter.World
{
    public sealed class TempleRuneGate : MonoBehaviour
    {
        [SerializeField] private Transform[] inscriptions;
        [SerializeField] private Transform door;
        [SerializeField] private BoxCollider barrier;
        [SerializeField] private LastLight lantern;
        [SerializeField] private EnemyWaveSpawner encounters;
        [SerializeField] private Material dormant, kindled;
        private Renderer[][] strokes;
        private Renderer[] doorStrokes;
        private LineRenderer transfer;
        private Vector3 transferStart, transferEnd;
        private float transferRemaining;
        private Vector3 closedPosition;
        private float opening, mistakeUntil;
        private bool released;
        private const float WarningDuration = 1.25f;
        private const float TrapRadius = 2.4f;
        private const int TrapDamage = 16;
        private const float TransferDuration = .55f;
        private const string WarningHint = "石印反噬 · 离开光圈，或在收束时按 F 护焰";
        private Health hunter;
        private LineRenderer boundary, pulse;
        private Vector3 trapCenter;
        private float warningRemaining;
        internal float WarningRemaining => warningRemaining;
        internal SolarGuardian CreateGuardian(Transform parent, Vector3 position, Health player) =>
            SolarGuardian.Create(parent, position, player, encounters, kindled, dormant);
        public bool Open => !barrier.enabled;
        public bool Pending => !Open && encounters.CompletedEncounters > 0;
        public int Lit { get; private set; }
        public Transform Inscription(int index) => inscriptions[index];
        public Transform Seal => transform;
        private static readonly string[] TraceHints = { "E  /  举灯映照一纹", "E  /  举灯映照二纹", "E  /  举灯映照三纹" };
        private static readonly string[] LitHints = { "一纹已接通", "二纹已接通", "三纹已接通" };
        private static readonly string[] Progress = { "依石柱刻痕，从少到多唤醒三印", "一印已亮 · 寻找二纹石柱", "二印已亮 · 寻找三纹石柱", "三印已接通 · 在门前按 F 释出护焰" };
        public string Instruction => released ? "封门正在沉降" : warningRemaining > 0 ? WarningHint : Time.time < mistakeUntil ? "纹序错位，三印熄灭 · 从一纹重新开始" : Progress[Lit];

        private void Awake()
        {
            closedPosition = door.localPosition;
            hunter = lantern.GetComponentInParent<Health>();
            boundary = CreateWarningRing("反噬边界", .09f);
            pulse = CreateWarningRing("反噬收束", .06f);
            strokes = new Renderer[inscriptions.Length][];
            for (int i = 0; i < inscriptions.Length; i++)
                strokes[i] = inscriptions[i].GetComponentsInChildren<Renderer>();
            doorStrokes = door.GetComponentsInChildren<Renderer>().Where(mark => mark.name == "门印")
                .OrderBy(mark => mark.transform.localPosition.x).ToArray();
            transfer = new GameObject("三印导光").AddComponent<LineRenderer>();
            transfer.transform.SetParent(transform, false);
            transfer.useWorldSpace = true;
            transfer.sharedMaterial = kindled;
            transfer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            transfer.receiveShadows = false;
            transfer.positionCount = 6;
            transfer.startWidth = .024f;
            transfer.endWidth = .085f;
            transfer.enabled = false;
            PaintMarks();
        }
        private void OnEnable() => lantern.WardCast += Release;
        private void OnDisable()
        {
            lantern.WardCast -= Release;
            warningRemaining = 0;
            boundary.enabled = pulse.enabled = false;
            StopTransfer();
        }

        private LineRenderer CreateWarningRing(string label, float width)
        {
            var ring = new GameObject(label).AddComponent<LineRenderer>();
            ring.transform.SetParent(transform, false);
            ring.transform.rotation = Quaternion.Euler(90, 0, 0);
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.alignment = LineAlignment.TransformZ;
            ring.sharedMaterial = kindled;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", new Color(1f, .24f, .05f));
            tint.SetColor("_EmissionColor", new Color(2f, .25f, .05f));
            ring.SetPropertyBlock(tint);
            ring.widthMultiplier = width;
            ring.positionCount = 64;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * (2f * Mathf.PI / ring.positionCount);
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * TrapRadius);
            }
            ring.enabled = false;
            return ring;
        }

        private void ArmTrap()
        {
            trapCenter = hunter.transform.position;
            if (NavMesh.SamplePosition(trapCenter, out var floor, 3f, NavMesh.AllAreas))
                trapCenter.y = floor.position.y + .09f;
            boundary.transform.position = trapCenter;
            pulse.transform.position = trapCenter + Vector3.up * .012f;
            pulse.transform.localScale = Vector3.one;
            warningRemaining = WarningDuration;
            boundary.enabled = pulse.enabled = true;
        }

        private void AdvanceTrap()
        {
            warningRemaining = Mathf.Max(0, warningRemaining - Time.deltaTime);
            pulse.transform.localScale = Vector3.one * (warningRemaining / WarningDuration);
            if (warningRemaining > 0) return;
            boundary.enabled = pulse.enabled = false;
            mistakeUntil = Time.time + 1.4f;
            Vector3 offset = hunter.transform.position - trapCenter;
            if (offset.x * offset.x + offset.z * offset.z <= TrapRadius * TrapRadius)
                hunter.TakeDamage(TrapDamage);
            HitImpactVfx.Spawn(trapCenter + Vector3.up * .25f, new Color(1f, .32f, .06f));
        }
        private bool Near(Transform point, float radius)
        {
            Vector3 offset = lantern.transform.position - point.position;
            return offset.sqrMagnitude < radius * radius;
        }
        private int NearbyInscription()
        {
            for (int i = 0; i < inscriptions.Length; i++)
                if (Near(inscriptions[i], 2.8f)) return i;
            return -1;
        }
        public string Hint
        {
            get
            {
                if (Open || released) return "";
                if (warningRemaining > 0) return WarningHint;
                int index = NearbyInscription();
                if (index < 0 && !Near(transform, 3.6f)) return "";
                if (!Pending) return "符纹沉寂 · 先肃清外庭";
                if (index >= 0 && Lit < inscriptions.Length)
                    return index < Lit ? LitHints[index] : TraceHints[index];
                return Lit == inscriptions.Length ? Instruction : "门楣铭文 · 一始，二承，三归火";
            }
        }
        public bool TryTrace()
        {
            if (!Pending || released || Lit == inscriptions.Length) return false;
            int index = NearbyInscription();
            if (index < 0) return false;
            if (warningRemaining > 0) return true;
            if (index < Lit) return true;
            bool correct = index == Lit;
            Lit = correct ? Lit + 1 : 0;
            mistakeUntil = 0;
            if (correct) SendTransfer(index);
            else
            {
                StopTransfer();
                ArmTrap();
            }
            PaintMarks();
            return true;
        }

        private void PaintMarks()
        {
            for (int i = 0; i < strokes.Length; i++)
                foreach (var stroke in strokes[i]) stroke.sharedMaterial = i < Lit ? kindled : dormant;
            for (int i = 0; i < doorStrokes.Length; i++)
                doorStrokes[i].sharedMaterial = i < Lit ? kindled : dormant;
        }

        private void SendTransfer(int index)
        {
            if (index >= doorStrokes.Length) return;
            transferStart = inscriptions[index].position + Vector3.up * .15f;
            transferEnd = doorStrokes[index].transform.position;
            transferRemaining = TransferDuration;
            for (int i = 0; i < transfer.positionCount; i++) transfer.SetPosition(i, transferStart);
            transfer.enabled = true;
        }

        private void AdvanceTransfer()
        {
            transferRemaining -= Time.deltaTime;
            if (transferRemaining <= 0) { StopTransfer(); return; }
            float head = 1 - transferRemaining / TransferDuration;
            for (int i = 0; i < transfer.positionCount; i++)
            {
                float progress = Mathf.Clamp01(head - .18f * (1f - (float)i / (transfer.positionCount - 1)));
                Vector3 point = Vector3.Lerp(transferStart, transferEnd, progress);
                point.y += Mathf.Sin(progress * Mathf.PI) * .85f;
                transfer.SetPosition(i, point);
            }
        }

        private void StopTransfer()
        {
            transferRemaining = 0;
            transfer.enabled = false;
        }
        private void Release()
        {
            if (Pending && Lit == inscriptions.Length && Near(transform, 3.6f)) released = true;
        }
        private void Update()
        {
            if (GamePresentation.BlocksGameplay || MatchResult.HasEnded || hunter.IsDead) return;
            if (warningRemaining > 0) AdvanceTrap();
            if (transferRemaining > 0) AdvanceTransfer();
            if (!released || Open) return;
            opening = Mathf.Min(1f, opening + Time.deltaTime);
            door.localPosition = closedPosition + Vector3.down * (3.8f * Mathf.SmoothStep(0,1,opening));
            if (opening >= 1f) barrier.enabled = false;
        }
    }
}
