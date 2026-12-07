using System.Collections.Generic;
using UnityEngine;

namespace AbyssHunter.Enemy
{
    // A segmented diadem follows the animated skull; the dark gaps widen at half health.
    public sealed class SovereignCrown : MonoBehaviour
    {
        private readonly Transform[] points=new Transform[7];
        private Mesh metal;
        private Material bronze, ember;
        private bool broken;

        internal static SovereignCrown Fit(Animator animator)
        {
            var skull=animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (skull==null)
                foreach (var bone in animator.GetComponentsInChildren<Transform>())
                    if (bone.name=="head") { skull=bone; break; }
            var renderers=animator.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
                if (r.name=="Skeleton_Mage_Hat") r.enabled=false;
            var crown=new GameObject("七棘断冠").AddComponent<SovereignCrown>();
            // The crown stays upright as the neck tilts. Scale uses world units like the boss collider.
            crown.transform.SetParent(animator.transform.parent,false);
            crown.anchor=skull!=null ? skull : animator.transform;
            crown.offset=skull!=null ? .62f : 3.15f;
            crown.Build();
            crown.LateUpdate();
            return crown;
        }
        private Transform anchor;
        private float offset;
        private void Build()
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            bronze=new Material(shader){name="断冠乌金"};
            bronze.SetColor("_BaseColor",new Color(.64f,.32f,.12f));
            bronze.SetFloat("_Metallic",.45f);
            ember=new Material(shader){name="断冠余火"};
            ember.EnableKeyword("_EMISSION");
            ember.SetColor("_BaseColor",new Color(1,.57f,.13f));
            ember.SetColor("_EmissionColor",new Color(1.7f,.62f,.08f));
            // One faceted spike, with a broad band at the base and bevelled luminous faces.
            const float w=.28f;
            Vector3[] shape={
                new(-w,0,-.08f),new(w,0,-.08f),new(w,0,.1f),new(-w,0,.1f),
                new(-w,.22f,-.06f),new(w,.22f,-.06f),new(w,.22f,.16f),new(-w,.22f,.16f),
                new(0,.88f,.36f)
            };
            var vertices=new List<Vector3>();
            var baseFaces=new List<int>(); var brightFaces=new List<int>();
            void Face(int a,int b,int c,List<int> indices)
            {
                int i=vertices.Count;
                vertices.Add(shape[a]); vertices.Add(shape[b]); vertices.Add(shape[c]);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            }
            for(int i=0;i<4;i++)
            {
                int j=(i+1)%4;
                Face(i,i+4,j+4,baseFaces); Face(i,j+4,j,baseFaces);
                Face(i+4,8,j+4,i==2 ? brightFaces : baseFaces);
            }
            metal=new Mesh{name="断冠棘瓣",subMeshCount=2};
            metal.SetVertices(vertices); metal.SetTriangles(baseFaces,0); metal.SetTriangles(brightFaces,1);
            metal.RecalculateNormals(); metal.RecalculateBounds();
            for(int i=0;i<points.Length;i++)
            {
                var t=new GameObject("冠棘").transform;
                t.SetParent(transform,false); t.localRotation=Quaternion.Euler(0,i*360f/points.Length,0);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=metal;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{bronze,ember};
                points[i]=t;
            }
            SetBroken(false);
        }
        internal void SetBroken(bool value)
        {
            broken=value;
            for(int i=0;i<points.Length;i++)
            {
                var t=points[i];
                float lift=value && i%2==0 ? .22f : 0;
                t.localPosition=t.localRotation*Vector3.forward*(value ? .84f : .65f)+Vector3.up*lift;
                t.localScale=new Vector3(1,i%2==0 ? 1.18f : .72f,1);
            }
            ember.SetColor("_EmissionColor",value ? new Color(2,.15f,1.25f) : new Color(1.7f,.62f,.08f));
        }
        private void LateUpdate()
        {
            transform.position=anchor.position+Vector3.up*offset;
            transform.Rotate(0,(broken ? 39f : 12f)*Time.deltaTime,0,Space.World);
        }
        private void OnDestroy()
        {
            Destroy(metal); Destroy(bronze); Destroy(ember);
        }
    }
}
