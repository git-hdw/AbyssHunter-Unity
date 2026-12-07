using UnityEngine;

namespace AbyssHunter.World
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class SporeGate : MonoBehaviour
    {
        [SerializeField] private LastLight lantern;
        [SerializeField] private ParticleSystem mist;
        private BoxCollider barrier;
        public bool Cleared { get; private set; }
        internal Material MistMaterial => mist.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        public bool InReach => !Cleared && lantern != null &&
            (barrier.ClosestPoint(lantern.transform.position) - lantern.transform.position).sqrMagnitude <= 9f;
        public string Hint => !lantern.HasEnergy ? "灯火正在恢复 · 保持距离" :
            lantern.CooldownRemaining > 0 ? "稍候再举灯 · 护焰冷却中" : "F  /  施放护焰，驱散孢雾";

        private void Awake() => barrier = GetComponent<BoxCollider>();
        private void OnEnable() => lantern.WardCast += Dispel;
        private void OnDisable() => lantern.WardCast -= Dispel;

        private void Dispel()
        {
            if (!InReach) return;
            Cleared = true;
            barrier.enabled = false;
            mist.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
