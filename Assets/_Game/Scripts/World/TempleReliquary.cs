using AbyssHunter.Inventory;
using AbyssHunter.UI;
using UnityEngine;

namespace AbyssHunter.World
{
    public sealed class TempleReliquary : MonoBehaviour
    {
        [SerializeField] private Transform door, roof, offering;
        [SerializeField] private GameObject obstruction, inscription, embers;
        private AbyssExpedition mission;
        private LastLight lantern;
        private PlayerInventory inventory;
        private ItemData shard;
        private Vector3 doorClosed, roofClosed;
        private bool releasing, full;
        private float slide;
        private int remaining = 2;

        internal bool Open { get; private set; }
        internal bool Emptied => remaining == 0;
        internal Transform Threshold => obstruction.transform;
        internal Transform Altar => offering;
        private bool AtThreshold
        {
            get
            {
                Vector3 offset = inventory.transform.position - Threshold.position;
                return Mathf.Abs(offset.x) < 1.6f && offset.z >= 0 && offset.z < 2.5f;
            }
        }
        private bool AtOffering
        {
            get
            {
                Vector3 offset = inventory.transform.position - offering.position;
                return offset.x*offset.x + offset.z*offset.z < 3.2f;
            }
        }
        internal string Hint
        {
            get
            {
                if (Open && AtOffering)
                    return Emptied ? "守灯人遗刻 · 愿余火照亮归来的人" :
                        full ? "行囊已满 · 腾出位置再收取供奉" : "E  /  收取守灯人的供奉";
                if (!Open && AtThreshold)
                    return releasing ? "月纹已亮 · 石龛正在开启" :
                        mission.HasCore ? "月纹回应核心 · 按 F 以护焰启龛" : "残缺月纹 · 石上留着核心的凹痕";
                return "";
            }
        }
        internal void Bind(AbyssExpedition expedition, LastLight light, PlayerInventory bag, ItemData reward)
        {
            mission=expedition; lantern=light; inventory=bag; shard=reward;
            doorClosed=door.localPosition; roofClosed=roof.localPosition;
            lantern.WardCast+=OnWard;
        }
        private void OnDestroy()
        {
            if (lantern != null) lantern.WardCast-=OnWard;
        }
        private void OnWard()
        {
            if (mission.HasCore && !Open && !releasing && AtThreshold) releasing=true;
        }
        private void Update()
        {
            if (mission==null || Open || GamePresentation.BlocksGameplay || MatchResult.HasEnded) return;
            if (mission.HasCore && !inscription.activeSelf) inscription.SetActive(true);
            if (!releasing) return;
            slide=Mathf.Min(1,slide+Time.deltaTime);
            float movement=Mathf.SmoothStep(0,1,slide);
            door.localPosition=doorClosed+Vector3.down*(2.9f*movement);
            roof.localPosition=roofClosed+Vector3.down*(3.2f*movement);
            if (slide<1) return;
            obstruction.SetActive(false);
            roof.gameObject.SetActive(false);
            Open=true;
        }
        internal bool TryCollect()
        {
            if (!Open || Emptied || !AtOffering) return false;
            inventory.TryAdd(shard,remaining,out int leftover);
            remaining=leftover;
            full=remaining>0;
            if (Emptied) embers.SetActive(false);
            return true;
        }
    }
}
