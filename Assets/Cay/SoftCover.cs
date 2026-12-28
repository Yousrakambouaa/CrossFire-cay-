using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Cay
{
    // Only the intact assembly blocks shots. Section meshes share its UVs and
    // occupy the same space until the binding fails on the last hit.
    sealed class SoftCover
    {
        sealed class Part
        {
            public Transform pivot;
            public Renderer renderer;
            public Vector3 start, end;
            public Quaternion turn;
            public float delay, duration, lift, compression;
            public Vector3[] offsets;
        }
        readonly Barrier block;
        readonly Transform intact, ruins, spill;
        readonly Renderer surface;
        readonly MaterialPropertyBlock marks = new();
        readonly Part[] parts = new Part[9];
        readonly Mesh litter;
        readonly Material tint;
        readonly bool hay;
        readonly float forward;
        int hits;
        float start = -1;
        CombatVfx effects;
        int landed;

        public SoftCover(ArenaSet set, Barrier b, Transform model, Transform parent, Material sand)
        {
            block = b;
            hay = b.kind == Prop.Hay;
            forward = b.home ? 1 : -1;
            intact = model;
            surface = model.GetComponentInChildren<MeshRenderer>();
            b.skin = surface.gameObject.AddComponent<MeshCollider>();
            b.skin.sharedMesh = surface.GetComponent<MeshFilter>().sharedMesh;
            var sections = set.Sections(b);
            if (!hay)
            {
                ruins = set.Remains(b);
                ruins.gameObject.SetActive(false);
            }
            foreach (var r in sections.GetComponentsInChildren<MeshRenderer>())
            {
                var center = r.bounds.center;
                int row = Mathf.Clamp((int)((center.y-b.bottom)*3/b.height),0,2);
                int col = Mathf.Clamp((int)((center.x-b.x)*3/b.width+1.5f),0,2);
                // Pivots rotate in world metres, outside the imported nonuniform scale.
                var pivot = new GameObject("Loose " + r.name).transform;
                pivot.SetParent(parent,false);
                pivot.position = center;
                r.transform.SetParent(pivot,true);
                var offsets=r.GetComponent<MeshFilter>().sharedMesh.vertices;
                for(int j=0;j<offsets.Length;j++) offsets[j]=r.transform.TransformPoint(offsets[j])-center;
                parts[row*3+col] = new Part { pivot=pivot, renderer=r, start=center, offsets=offsets };
                pivot.gameObject.SetActive(false);
            }
            Object.Destroy(sections.gameObject);
            spill = new GameObject(hay ? "Loose straw" : "Spilled sand").transform;
            spill.SetParent(parent,false);
            litter = Scatter(hay,b.width);
            spill.gameObject.AddComponent<MeshFilter>().sharedMesh = litter;
            tint = new Material(sand);
            tint.mainTexture = hay ? Texture2D.whiteTexture : Resources.Load<Texture2D>("Arenas/Dune");
            tint.mainTextureScale=Vector2.one;
            tint.color = hay ? new Color(.98f,.69f,.2f) : new Color(1,.97f,.88f);
            tint.SetFloat("_Ink",.24f);
            tint.SetFloat("_Cull",0);
            var bed = spill.gameObject.AddComponent<MeshRenderer>();
            bed.sharedMaterial=tint;
            bed.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            spill.gameObject.SetActive(false);
        }

        // Rest coordinates keep both faces registered even while a section rolls.
        void Paint(Renderer r)
        {
            var m=r.localToWorldMatrix;
            var x=m.GetRow(0); x.w-=block.x;
            var y=m.GetRow(1); y.w-=block.bottom;
            marks.SetVector("_RestX",x);
            marks.SetVector("_RestY",y);
            r.SetPropertyBlock(marks);
        }

        public void Strike(Vector3 point, CombatVfx vfx)
        {
            var scar = new Vector4(point.x-block.x,point.y-block.bottom,1f-(float)block.hp/block.max,hay?5:4);
            if (hits==0) marks.SetVector("_FirstScar",scar);
            if (hits==1) marks.SetVector("_MiddleScar",scar);
            marks.SetVector("_Fracture",scar);
            marks.SetFloat("_HitTime",Time.time);
            hits++;
            Paint(surface);
            if (block.hp>0) return;
            effects=vfx;
            start=Time.time;
            block.skin.enabled=false;
            intact.gameObject.SetActive(false);
            for (int i=0;i<parts.Length;i++)
            {
                var p=parts[i];
                int row=i/3, col=i%3-1;
                float dx=p.start.x-point.x;
                float side = col==0 ? Mathf.Sign(dx) : col;
                p.delay=.014f*row+.082f*Mathf.Abs(dx);
                p.duration=.27f+.103f*row+.021f*(i%3);
                p.lift=row==0 ? 0 : .013f+.007f*row;
                float spread=col*block.width*(hay ? .302f : .327f);
                float distance=hay ? row*.515f : -.012f+row*.47f;
                if(row==2) spread+=side*(hay ? .056f : .12f);
                if(hay && col==0) spread+=row==1 ? -.12f : .07f;
                p.turn=hay
                    ? Quaternion.Euler(forward*(row*9+col*5),side*(row*12+6)+col*6,-side*(row*8+4))
                    : Quaternion.Euler(forward*row*3*(col==0?-1:1),side*(8+row*11)+col*5,-side*5*(1+row*.24f));
                // Loose stalks bend under the bundle. Use the dense core for support.
                p.compression=hay ? .68f : .978f;
                p.end=new Vector3(block.x+spread,block.bottom,block.Z+forward*(distance+.124f*col));
                p.pivot.gameObject.SetActive(true);
                if (hay) marks.SetFloat("_Ink",.24f);
                Paint(p.renderer);
                // Ground the lowest vertex after rotation, not the FBX origin.
                float low=0;
                foreach(var v in p.offsets) low=Mathf.Min(low,(p.turn*v).y);
                p.end.y-=low*p.compression;
                p.offsets=null;
            }
        }

        public void Tick()
        {
            if (start<0) return;
            float age=Time.time-start;
            if (ruins && age>.09f)
            {
                ruins.gameObject.SetActive(true);
                float settle=Mathf.SmoothStep(0,1,(age-.09f)/.21f);
                ruins.position=new Vector3(block.x,block.bottom-.31f*(1-settle),block.Z);
            }
            foreach(var p in parts)
            {
                float u=Mathf.Clamp01((age-p.delay)/p.duration);
                float slide=Mathf.SmoothStep(0,1,u);
                var pos=Vector3.Lerp(p.start,p.end,slide);
                float bounce=Mathf.Max(0,age-p.delay-p.duration);
                float drop = p.start.y>block.bottom+block.height*.32f ? u*u : slide;
                pos.y=Mathf.Lerp(p.start.y,p.end.y,drop)+4*p.lift*u*(1-u)
                    +.029f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(bounce/.128f));
                p.pivot.SetPositionAndRotation(pos,Quaternion.Slerp(Quaternion.identity,p.turn,Mathf.SmoothStep(0,1,u)));
                if (u>=1 && effects && landed<2 && p==parts[4+landed*3])
                {
                    effects.SettleFill(new Vector3(pos.x,block.bottom+.02f,pos.z),hay);
                    landed++;
                }
            }
            if(age>.14f)
            {
                spill.gameObject.SetActive(true);
                float u=Mathf.SmoothStep(0,1,(age-.14f)/.46f);
                spill.position=new Vector3(block.x,block.bottom-(1-u)*.105f,block.Z+forward*.77f);
            }
            if(age>.81f) { start=-1; effects=null; }
        }

        static Mesh Scatter(bool hay,float width)
        {
            var rng=new System.Random(417);
            float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            var v=new List<Vector3>();
            var t=new List<int>();
            for(int j=0;j<(hay?165:26);j++)
            {
                var o=new Vector3(R(-.57f,.57f)*width,.009f,R(-.68f,.84f));
                int k=v.Count;
                if(hay)
                {
                    var rot=Quaternion.Euler(0,R(0,180),R(-6,6));
                    var d=rot*Vector3.right*R(.043f,.148f);
                    var n=rot*new Vector3(0,.008f,.016f);
                    v.Add(o-d); v.Add(o+n); v.Add(o+d); v.Add(o-n*.31f);
                    t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                }
                else
                {
                    float radius=R(.073f,.27f);
                    v.Add(o+new Vector3(.043f,radius*.33f,-.037f));
                    for(int i=0;i<9;i++)
                    {
                        float a=i*2*Mathf.PI/9;
                        v.Add(o+new Vector3(Mathf.Cos(a)*radius*R(.57f,1.43f),-.014f,Mathf.Sin(a)*radius*R(.39f,.94f)));
                        t.AddRange(new[]{k,k+1+(i+1)%9,k+1+i});
                    }
                }
            }
            var mesh=new Mesh { name="Scattered fill" };
            mesh.SetVertices(v);
            if (!hay) mesh.SetUVs(0,v.ConvertAll(pos=>new Vector2(pos.x,pos.z)*.45f));
            mesh.SetTriangles(t,0);
            mesh.RecalculateNormals();
            return mesh;
        }
        public void Dispose()
        {
            Object.Destroy(litter);
            Object.Destroy(tint);
        }
    }
}
