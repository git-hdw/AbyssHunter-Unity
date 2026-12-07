using UnityEngine;

namespace AbyssHunter.Enemy
{
    internal static class GuardianWarningMesh
    {
        internal static Mesh Create(float inner)
        {
            const int count=48;
            float[] radii={inner,inner+.035f,.96f,1};
            var vertices=new Vector3[count*4]; var colors=new Color[vertices.Length];
            var triangles=new int[count*18];
            for(int i=0;i<count;i++)
            {
                float a=i*2*Mathf.PI/count; Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                for(int j=0;j<4;j++)
                {
                    int n=i*4+j; vertices[n]=dir*radii[j];
                    colors[n]=new Color(1,1,1,j==3 || (inner>0 && j==0) ? 1 : .28f);
                    if(j==3) continue;
                    int k=(i*3+j)*6, next=((i+1)%count)*4+j;
                    triangles[k]=n; triangles[k+1]=next+1; triangles[k+2]=n+1;
                    triangles[k+3]=n; triangles[k+4]=next; triangles[k+5]=next+1;
                }
            }
            var mesh=new Mesh{name="守卫危险范围",vertices=vertices,colors=colors,triangles=triangles};
            mesh.RecalculateBounds(); return mesh;
        }
    }
}
