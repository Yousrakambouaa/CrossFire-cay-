using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Cay
{
    // Coordinates share the duel's floor, origin and 21 metre firing axis.
    sealed class ArenaSet
    {
        readonly Transform root;
        readonly CayBook book;
        readonly Dictionary<string, Material> paints = new();
        readonly Dictionary<string, GameObject> models = new();
        readonly Color haze;
        readonly Color originalFog;
        readonly float originalStart, originalEnd;
        readonly bool originalEnabled;
        readonly FogMode originalMode;

        public ArenaSet(Transform parent, CayBook data, int arena)
        {
            root = parent; book = data;
            originalFog = RenderSettings.fogColor; originalEnabled = RenderSettings.fog;
            originalStart = RenderSettings.fogStartDistance; originalEnd = RenderSettings.fogEndDistance;
            originalMode = RenderSettings.fogMode;
            haze = arena == 1 ? Tint("FFD39B") : arena == 2 ? Tint("EADAB1") : Tint("9FB6C9");
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 23;
            RenderSettings.fogEndDistance = arena >= 3 ? 72 : 59;
            RenderSettings.fogColor = haze;
            if (arena == 1) Outpost();
            else if (arena == 2) Farm();
            else if (arena == 4) Harbour();
            else City();
        }

        static Color Tint(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        Material Paint(string key, Color tint, Texture texture = null, float ink = .48f)
        {
            if (paints.TryGetValue(key, out var paint)) return paint;
            paint = new Material(book.sand) { name = key, color = tint, mainTexture = texture ? texture : Texture2D.whiteTexture };
            paint.mainTextureScale = Vector2.one;
            paint.SetFloat("_Ink", ink);
            paint.SetFloat("_Cull", 0);
            paint.EnableKeyword("CAY_SCENERY");
            paint.enableInstancing = true;
            paints.Add(key, paint);
            return paint;
        }

        static readonly Dictionary<string, string> Enamel = new()
        {
            ["Taxi"]="F7A420", ["Police_car"]="38638D", ["Car_Hatchback"]="A73B2E",
            ["bench"]="9B6039", ["streetlight"]="304153", ["trafficlight_A"]="D68C24",
            ["dumpster"]="427973", ["firehydrant"]="DC4024", ["bush"]="6F953D"
        };

        Transform Place(string id, float x, float z, float height, float yaw = 0, float floor = 0, Vector3? fit = null)
        {
            if (!models.TryGetValue(id, out var source))
                models[id] = source = Resources.Load<GameObject>("Arenas/" + id);
            var pivot = new GameObject(id).transform;
            pivot.SetParent(root, false);
            var model = Object.Instantiate(source, pivot).transform;
            model.localRotation = Quaternion.Euler(0, yaw, 0) * model.localRotation;
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            string atlas = id.EndsWith("Pieces") ? id.Substring(0,id.Length-6) : id;
            bool mapped = atlas is "Tractor" or "Fence" or "Bags" or "Ruptured" or "Tent" or "Jeep" or "Wheat" or "Hay" or "Steel";
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (mapped) mats[i] = Paint(atlas, Color.white, Resources.Load<Texture2D>("Arenas/" + atlas), .68f);
                    else if (r.name.Contains("wheel")) mats[i] = Paint("Rubber", Tint("232637"));
                    else if (Enamel.TryGetValue(id, out var hex))
                    {
                        mats[i] = Paint(id, Tint(hex), null, .82f);
                        if (id is "Taxi" or "Police_car" or "Car_Hatchback")
                            mats[i].SetVector("_Glazing", new Vector4(floor, height, id == "Taxi" ? .78f : .9f, 1));
                    }
                    else
                    {
                        Color c = m ? m.color : Color.white;
                        if (id == "Freight")
                            c = Tint(m.name == "Grey" ? "263B4C" : floor > 2 ? "238690" : z > 31 ? "E79B2E" : "B74026");
                        if (id == "Locker") c = Tint(m.name switch
                        {
                            "Main" => "456789", "Accent" => "FFAD23", "DarkAccent" => "AE4D1D",
                            "DarkGrey" => "263B51", _ => "131D29"
                        });
                        if (id == "Cargo") c = Tint(m.name == "Wood" ? "93451E" : "EDAC54");
                        if (id.StartsWith("house")) c *= Tint("FFC387");
                        if (m && m.name == "LightBlue") c = Tint("557486");
                        if (m && m.name == "BrickRed") c = Tint("B2543B");
                        if (id.StartsWith("rock")) c *= Tint("FFC094");
                        if (m && m.name.Contains("Red")) c.r = Mathf.Min(1, c.r * 1.32f);
                        if (id=="Cargo" || (id=="Freight" && m.name=="Red"))
                        {
                            var colorKey=id+ColorUtility.ToHtmlStringRGB(c);
                            var mat=Paint(colorKey,c,Resources.Load<Texture2D>("Arenas/"+(id=="Cargo"?"Planks":"Cladding")), .72f);
                            // Box projection preserves the authored frame colors without relying on missing UVs.
                            mat.SetFloat("_DockFinish",id=="Cargo"?1:2);
                            mats[i]=mat;
                        }
                        else mats[i] = Paint(ColorUtility.ToHtmlStringRGB(c), c);
                    }
                }
                r.sharedMaterials = mats;
                if (z > 31 || z < -7) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            model.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            var s = bounds.size;
            pivot.localScale = fit.HasValue ? new Vector3(fit.Value.x/s.x, fit.Value.y/s.y, fit.Value.z/s.z) :
                Vector3.one * (height / s.y);
            pivot.position = new Vector3(x, floor, z);
            return pivot;
        }

        // Thin slabs use the same ink shader as the island. Only duel barriers take part in shot queries.
        readonly List<Mesh> dockMeshes = new();
        Dictionary<(string paint,int zone), List<CombineInstance>> sections;
        Transform Slab(string surface, float x, float y, float z, float w, float h, float d, float tile = 0, float roll = 0)
        {
            if (sections != null && tile == 0)
            {
                // Partition the stationary details so the reverse camera can cull the far pier.
                int zone = z < -7 ? 0 : z > 31 ? 1 : x < -6 ? 2 : x > 6 ? 3 : 4;
                if (!sections.TryGetValue((surface,zone),out var parts))
                    sections.Add((surface,zone),parts=new List<CombineInstance>());
                parts.Add(new CombineInstance {
                    mesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx"),
                    transform=Matrix4x4.TRS(new Vector3(x,y-h*.5f,z),Quaternion.Euler(0,0,roll),new Vector3(w,h,d))
                });
                return null;
            }
            var obj = new GameObject(surface, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(root, false);
            obj.transform.position = new Vector3(x, y - h * .5f, z);
            obj.transform.localScale = new Vector3(w, h, d);
            obj.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var r = obj.GetComponent<MeshRenderer>();
            if (tile == 0) r.sharedMaterial = Paint(surface, Tint(surface));
            else
            {
                var mat = Paint(surface + w + "/" + d, Color.white, Resources.Load<Texture2D>("Arenas/" + surface), 0);
                mat.mainTextureScale = surface == "Cladding" ? new Vector2(w/tile,h/tile) : surface == "Brick" ? new Vector2(d/tile,h/tile) : new Vector2(w/tile,d/tile);
                r.sharedMaterial = mat;
            }
            if (h < .1f || h < .4f && w < 1 || z > 31 || z < -7) r.shadowCastingMode = ShadowCastingMode.Off;
            return obj.transform;
        }

        void Harbour()
        {
            sections = new();
            const string steel = "283B50", yellow = "F6AB28", rust = "C54A29";
            Slab("Basin",0,-1.12f,9,160,.25f,170,9).GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Flow",1);
            Slab("Quay",0,0,10,14,1.55f,44,5);
            Slab("Quay",0,0,37,56,1.55f,12,5);
            Slab("Quay",0,0,-17,53,1.55f,12,5);
            Slab("Quay",-13,0,9,12,1.55f,47,5);
            for (int side=-1;side<=1;side+=2)
            {
                Slab(yellow,side*5.63f,.01f,10,.14f,.025f,41);
                Slab(steel,side*5.94f,.008f,10,.08f,.02f,41);
                for(int j=0;j<7;j++)
                {
                    float z=-7+j*5.8f;
                    Slab("FFF0BD",side*4.85f,.009f,z,1.52f,.02f,.09f);
                    Slab(steel,side*6.63f,.18f,z,.68f,.2f,.78f);
                    Slab(yellow,side*6.63f,.63f,z,.27f,.47f,.31f);
                    Slab(steel,side*6.63f,.73f,z,.54f,.1f,.49f);
                }
                Warehouse(side*12,39);
                Warehouse(side*9,-17);
            }
            // Open water on the starboard side. Keep cargo clear of the orbit cameras.
            Place("Freight",-8.6f,8,2.65f,90);
            Place("Freight",-8.6f,8,2.65f,90,2.65f);
            Place("Ducts",-7.9f,16,1.38f);
            Place("Reservoir",-11,22,6.9f);
            Place("Freight",-4.94f,27,2.46f,5);
            Place("Freight",-5.04f,27,2.46f,5,2.46f);
            Place("Freight",9.8f,33,2.5f,180);
            Place("Freight",2,-9,2.52f,177);
            Place("Reservoir",-5,-10,6);
            Place("Freight",18,-15,2.5f,180);
            Place("Freight",18,-15,2.5f,180,2.5f);
            Place("Freight",23.2f,-15,2.5f);
            Place("Reservoir",21,-19,7.2f);
            Place("Ducts",4.5f,26,1.06f,90);
            for(int i=0;i<3;i++) Place("Skid",-3.42f,24.5f,.18f,6*i,.18f*i);
            Place("Skid",4.4f,-6,.2f,23);
            var supply = Object.Instantiate(book.Model("Wooden supply crate"), root).transform;
            supply.localScale = Vector3.one * (1.18f / supply.GetComponentInChildren<Renderer>().bounds.size.y);
            supply.SetPositionAndRotation(new Vector3(4.4f,.2f,-6),Quaternion.Euler(0,23,0));
            Crane(5.6f,33,1);
            Crane(-14,13,-1);
            Crane(-3,-14,1);
            // Loaded freighter beyond the pier, behind the suspended load.
            Slab(steel,18,1.34f,19,7,2.68f,29);
            Slab(rust,18,-.32f,19,7.04f,.77f,29.04f);
            Slab("E2D5BB",18,5.7f,28,5,4.36f,4);
            Slab(steel,18,5.51f,28,5.6f,.82f,4.2f);
            for(int j=0;j<3;j++)
            {
                Place("Freight",16.3f,10+j*5.2f,2.4f,90,1.34f);
                if(j!=1) Place("Freight",16.3f,10+j*5.2f,2.4f,90,3.74f);
            }
            for(int j=-4;j<=4;j++)
            {
                float h=6+(j*j*7)%10;
                Slab("526678",j*6,h,53,5.9f,h,6);
                if(j%2==0) Slab("864735",j*6,h+4,53,1.1f,5,1.1f);
            }
            foreach(var group in sections)
            {
                var mesh = new Mesh { name = "Dock fittings" };
                mesh.CombineMeshes(group.Value.ToArray());
                mesh.UploadMeshData(true);
                dockMeshes.Add(mesh);
                var section = new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                section.transform.SetParent(root,false);
                section.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=section.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=Paint(group.Key.paint,Tint(group.Key.paint));
                renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            sections=null;
        }

        void Warehouse(float x,float z)
        {
            float face=z+(z>0?-3.05f:3.05f);
            Slab("Cladding",x,6.3f,z,12,6.3f,6,4);
            Slab("25384A",x,6.62f,z,12.6f,.34f,6.5f);
            Slab("1D2A38",x,4.34f,face,5,4.34f,.18f);
            Slab("EB8A27",x,4.56f,face,5.55f,.27f,.51f);
            Slab("93C5CE",x,5.99f,face,11,.94f,.16f);
            for(int j=-5;j<=5;j+=2) Slab("273C50",x+j,6.1f,face,.13f,1.16f,.24f);
        }

        void Crane(float x,float z,int side)
        {
            const string beam="F49B22", iron="283849";
            void Bar(string paint,float dx,float y,float w,float h,float depth,float angle=0,float dz=0)
            {
                Slab(paint,x+dx*side,y+h*.5f,z+dz,w,h,depth,roll:side*angle);
            }
            for(int k=-1;k<=1;k+=2)
            {
                Bar(iron,2.25f*k,.42f,1.42f,.84f,3.2f);
                Bar(beam,1.78f*k,3.8f,.52f,6.72f,2.23f,9*k);
                Bar(beam,.85f*k,9.8f,.23f,4.8f,.38f,20*k);
                Bar(iron,4.6f*k,9.74f,.095f,10.3f,.12f,64*k);
            }
            Bar(iron,0,7.18f,5.3f,.58f,3);
            Bar(beam,0,7.89f,19,.78f,1.22f);
            Bar(beam,0,12.06f,1.1f,.42f,.78f);
            Bar("BC4928",2.8f,6.47f,1.55f,1.83f,1.62f,0,-.86f);
            Bar("223E51",2.8f,6.75f,1.37f,.81f,1.68f,0,-.87f);
            Bar(iron,-7,7.4f,2.6f,.55f,1.74f);
            Bar(iron,0,8.37f,19,.17f,1.32f);
            for(int i=-3;i<=3;i++)
                Bar(iron,i*2.75f,7.89f,.21f,.8f,1.26f,-23);
            Bar(beam,8.1f,7.05f,2.4f,.96f,1.64f);
            Bar(iron,8.1f,6.52f,2.5f,.15f,1.7f);
            Bar(beam,0,4.59f,3.25f,.26f,1.45f);
            for(int k=-1;k<=1;k+=2) Bar(iron,-7+k*1.04f,6.2f,.085f,2.25f,.085f);
            Bar(beam,-7,5.1f,3.65f,.32f,1.56f);
            Place("Freight",x-side*7,z,1.78f,0,3.17f);
        }

        void Outpost()
        {
            Slab("Dune",0,0,12,140,.24f,130,6);
            for (int i = -4; i <= 4; i++)
            {
                Place(i%2 == 0 ? "rock_1.001" : "rock_2.007", i*10, 43 + i%3*2, 7 + Mathf.Abs(i%3)*3, i*43);
                Place("rock_2.007", i*9,-19,6+i%3,i*51);
            }
            Place("house1.002",-6,32,6,175);
            Place("house9.002",4.5f,32,4.8f,190);
            Place("house6.002",10,-6,6,30);
            Place("house1.002",-8,-10,4,15);
            Place("Tent",1.6f,-10,2.8f,12);
            Place("Bags",-1,-7,.8f,4);
            Place("Jeep",-4,-8,2,65);
            for(int k=0;k<2;k++)
            {
                float x=k==0?-3.1f:7.1f;
                float z=k==0?31:29;
                Slab("B97139",x,6.2f,z,2.25f,6.2f,2.4f);
                Slab("54382F",x,6.44f,z,2.85f,.24f,2.9f);
                Slab("E5A963",x,7.24f,z,2.58f,.8f,2.6f);
                Slab("403233",x,8.68f,z,2.9f,.2f,2.9f);
                for(int j=-1;j<=1;j+=2) Slab("683F27",x+j*1.14f,8.6f,z-1.19f,.13f,1.5f,.14f);
                Slab("56362C",x,10.3f,z,.08f,2.1f,.08f);
                Slab("BC3526",x+.58f,10.25f,z,1.2f,.68f,.045f);
            }
            Place("Tent",-4.9f,26,2.6f,156);
            Place("Jeep",4.2f,25,1.96f,-52);
            Place("Bags",1.6f,26,.73f,8);
            Place("Bags",-2.4f,26,.67f,165);
            Place("Tent",9,11,3,90);
            Place("Jeep",-8,7,2,29);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side*11;
                Slab("Brick",x,2.7f,13,1,2.7f,24,3);
                Slab("9A542D",x,2.91f,13,1.2f,.23f,24);
                for(int j=0;j<4;j++)
                {
                    float z = 2+j*7;
                    Slab("D2985F",x,3.65f,z,1.6f,3.65f,1.6f);
                    Place("rock_1.001",side*15,z,4+j,40*j);
                    if (j==3) Place("Bags",side*7.2f,z,.84f,side*63);
                }
                Place("house6.002",side*12,27,7,side*80);
                Place("Fence",side*7,17,1.2f,90);
                Place("Bags",side*6.9f,4,1,84);
            }
        }

        void Farm()
        {
            Slab("Meadow",0,-.018f,10,145,.28f,130,6);
            Slab("Trail",0,0,10,12,.16f,58,5);
            Place("BigBarn",-5.6f,32,8.2f,168);
            Place("Silo",-11,30,11);
            Place("OpenBarn",7,32,5.8f,196);
            Place("TowerWindmill",1.4f,38,12,160);
            Place("Tractor",4,25,2.35f,-59);
            Place("SmallBarn",5,-11,6,12);
            Place("Windmill",-5,-14,10,15);
            Place("Hay",.5f,-7,1.03f,17);
            Place("Fence",-2,-8,1.26f,12);
            Place("Tractor",-3,-11,2.1f,140);
            Place("Silo",-.7f,-22,9);
            for(int i=-3;i<=3;i++) Place("Wheat",i*3,-18,1.45f+.12f*(i%3),37*i);
            Place("WaterTower",10,11,8.5f);
            Place("Tractor",-8,15,2.2f,46);
            for (int side=-1;side<=1;side+=2)
            {
                Slab("Field",side*13,-.006f,10,13,.12f,39,4);
                Place("SmallBarn",side*16,13,6.6f,side*92);
                for(int j=0;j<8;j++)
                {
                    float z= j*3.6f-2;
                    Place("Fence",side*6.4f,z,1.08f,90);
                    Place("Wheat",side*7.6f,z+.5f,1.34f,90+j*17);
                    if (j==1 || j==6)
                    {
                        float angle=side*(j==1?14:-9);
                        Place("Hay",side*9.6f,z,1.04f,angle);
                        Place("Hay",side*9.6f,z,.86f,angle+5,1.03f);
                    }
                    else if (j!=4) Place("Wheat",side*(9.2f+.24f*(j%3)),z-.63f,1.1f+.14f*(j%4),side*31*j);
                }
                for(int j=0;j<3;j++)
                    Place("Hay",side*(4.5f+j%2*1.88f),24.7f+j*.62f,.85f,8,j==2?.84f:0);
                Place("Fence",side*2,28,1.24f,5);
                Place("Hay",side*7.1f,6,.94f,34);
                Place("Hay",side*7.4f,18,.98f,15);
            }
        }

        void City()
        {
            Slab("Street",0,0,10,96,.28f,134,6);
            string[] row = { "Building2_Large","Building3_Big","Building4","Building1_Large" };
            for(int side=-1;side<=1;side+=2)
            {
                Slab("Walk",side*8.3f,.15f,10,4.6f,.16f,80,3);
                Slab("E9BF58",side*5.81f,.009f,10,.11f,.02f,79);
                Slab("FAE2AA",side*.14f,.006f,10,.075f,.016f,67);
                for(int i=0;i<6;i++)
                {
                    float z = -12 + i*10;
                    Place(row[(i+(side>0?1:0))%4],side*13,z,9+(i%3)*2,side*90,.15f,new Vector3(6,9+i%3*3,9.94f));
                    if(i%2==0) Place("streetlight",side*6.6f,z+5,5.2f,side*90,.15f);
                    if(i<4) Slab("F8EEC8",side*3, .006f, z+6,.13f,.02f,3.7f);
                }
                Place("trafficlight_A",side*6.6f,24,4.3f,180,.15f);
                Place("firehydrant",side*6.6f,3,.86f,30,.15f);
                Place("dumpster",side*7.6f,19,1.5f,13,.15f);
                Place("Steel",side*7,15,1.1f,5,.15f);
                Place(side>0?"Building3_Big":"Building4",side*11,49,16,180);
                Place("Building2_Large",side*14,60,23,180);
                Slab("283747",side*6.2f,6,23,.13f,6,.13f);
                Slab("283747",side*4.35f,5.9f,23,3.8f,.13f,.13f);
                Slab("222C36",side*2.69f,5.89f,23,.54f,1.47f,.42f);
                for(int lamp=0;lamp<3;lamp++)
                    Slab(lamp==0?"FF3824":lamp==1?"815D2B":"1F6156",side*2.69f,5.8f-lamp*.45f,22.78f,.32f,.32f,.07f);
                for(int j=0;j<3;j++)
                {
                    float z=3+j*10;
                    Slab(side>0?"AE3D2A":"267172",side*9.42f,3.9f,z,1.45f,.43f,5.8f);
                    for(int post=-1;post<=1;post+=2) Slab("303840",side*8.78f,3.6f,z+post*2.71f,.105f,3.46f,.105f);
                    for(int k=-2;k<=2;k++) Slab("FFE1BA",side*9.4f,3.93f,z+k,1.49f,.47f,.32f);
                }
                Place("Building3_Big",side*6,-19,16);
            }
            for(int i=-6;i<=6;i++) Slab("E8E4D7",i*.85f,.009f,25,.45f,.025f,2.8f);
            Place("Taxi",4.2f,29,1.65f,163);
            Place("Police_car",-3.3f,29,1.75f,222);
            Place("Taxi",7.5f,14,1.6f,190,.15f);
            Place("Building2_Large",-3.8f,68,18,180);
            Slab("586978",0,4,74,50,4,1);
            Place("Steel",1.2f,31,1.2f,83);
            Place("Steel",-1.9f,33,1.1f,96);
            Place("Police_car",-2,-10,1.82f,48);
            Place("Taxi",3.6f,-11,1.75f,-31);
        }

        public Transform Cover(Barrier p) => Place(p.kind.ToString(), p.x, p.Z, p.height,
            (p.kind == Prop.Steel ? 90 : 0) + (p.home ? 180 : 0), p.bottom, p.Volume.size);

        public Transform Sections(Barrier p) => Place(p.kind+"Pieces",p.x,p.Z,p.height,
            p.home ? 180 : 0,p.bottom,p.Volume.size);

        // Uniform scale preserves the authored proportions of the collapsed pile.
        public Transform Remains(Barrier p) => Place("Ruptured",p.x,p.Z,p.width*.29f,p.home ? 180 : 0,p.bottom);

        public static void Scar(Transform host, Barrier p, Vector3 point)
        {
            foreach (var r in host.GetComponentsInChildren<MeshRenderer>())
            {
                var properties = new MaterialPropertyBlock();
                r.GetPropertyBlock(properties);
                var local = point - r.transform.position;
                var mark = new Vector4(local.x, local.y, 1f-(float)p.hp/p.max, p.Metal ? 2 : 3);
                if (properties.GetVector("_FirstScar").w == 0) properties.SetVector("_FirstScar",mark);
                else if (properties.GetVector("_MiddleScar").w == 0)
                    properties.SetVector("_MiddleScar", mark);
                properties.SetVector("_Fracture", mark);
                properties.SetFloat("_HitTime", Time.time);
                r.SetPropertyBlock(properties);
            }
        }

        public void Dispose()
        {
            RenderSettings.fog = originalEnabled; RenderSettings.fogMode = originalMode;
            RenderSettings.fogColor = originalFog; RenderSettings.fogStartDistance = originalStart;
            RenderSettings.fogEndDistance = originalEnd;
            foreach (var mesh in dockMeshes) Object.Destroy(mesh);
            foreach (var paint in paints.Values) Object.Destroy(paint);
        }
    }
}
