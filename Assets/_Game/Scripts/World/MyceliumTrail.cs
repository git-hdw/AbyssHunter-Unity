using AbyssHunter.Enemy;
using AbyssHunter.UI;
using UnityEngine;

namespace AbyssHunter.World
{
    public sealed class MyceliumTrail : MonoBehaviour
    {
        [SerializeField] private LastLight lantern;
        [SerializeField] private EnemyWaveSpawner encounters;
        [SerializeField] private BoxCollider bank;
        [SerializeField] private Transform camp;
        [SerializeField] private GameObject crossing;
        [SerializeField] private Light guide;
        [SerializeField] private GameObject[] concealingCaps;
        private float exposure;
        public bool Revealed { get; private set; }

        public string Hint
        {
            get
            {
                if (Revealed && (camp.position - lantern.transform.position).sqrMagnitude < 9f)
                    return "旧灯座上刻着：留一瓶药，给下一个走到这里的人。";
                if (!Revealed && exposure > 0) return "菌脉在灯下苏醒……";
                return "";
            }
        }

        private void Update()
        {
            if (Revealed || encounters.CompletedEncounters == 0 || GamePresentation.BlocksGameplay || MatchResult.HasEnded) return;
            bool lit = lantern.Strength > .1f && (transform.position - lantern.transform.position).sqrMagnitude < 9f;
            exposure = Mathf.MoveTowards(exposure, lit ? 1 : 0, Time.deltaTime);
            guide.intensity = .45f + 2f * exposure;
            if (exposure < 1) return;
            crossing.SetActive(true);
            foreach (var cap in concealingCaps) cap.SetActive(false);
            bank.enabled = false;
            Revealed = true;
        }
    }
}
