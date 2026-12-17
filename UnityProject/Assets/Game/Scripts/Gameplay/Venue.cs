using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace UncleExtraction
{
    // The van, player, door and ragdoll stay live between levels. Each venue owns
    // its geometry, collision, lighting, effects and audio for the duration of the night.
    public sealed class Venue
    {
        public int Index { get; }
        readonly Transform root;
        readonly List<Object> resources = new();
        readonly Dictionary<Material,List<CombineInstance>> batches = new();
        readonly Mesh cube, drum, sphere;
        readonly Material ink, steel, bone, gold, glow, lamp, black, wall, tile;
        readonly TextMesh sign;
        readonly AudioSource ambience;
        Transform moving;
        Transform[] belt;
        Material waves;
        Light spot;
        float lastCue;
        bool open;
        public static bool Away => RoundDirector.Instance && RoundDirector.Instance.Tour?.Index > 0;

        public Venue(Transform parent, int index)
        {
            Index = index;
            var env = GameObject.Find("Environment").transform;
            sign = env.Find("Dressing").GetComponentInChildren<TextMesh>(true);
            foreach (Transform child in env)
            {
                string n = child.name;
                if (n == "Floor" || n.StartsWith("Wall_") || n == "Door_Lintel" || n == "Anchor_Rail")
                {
                    var renderer = child.GetComponent<Renderer>();
                    if (renderer) renderer.enabled = false;
                }
                else if (n == "Dressing")
                {
                    foreach (Transform part in child) if (part.name != "PostFX") part.gameObject.SetActive(false);
                }
                else if (n != "Exit_Door" && n != "Passenger_Van" && n != "Play_Bounds")
                    child.gameObject.SetActive(false);
            }
            var street = GameObject.Find("Route_route_street");
            if (street) street.SetActive(false);
            if (Barman.Instance) Barman.Instance.gameObject.SetActive(false);
            root = new GameObject("Venue_" + index).transform;
            root.SetParent(parent, false);
            cube = Primitive(PrimitiveType.Cube);
            drum = Primitive(PrimitiveType.Cylinder);
            sphere = Primitive(PrimitiveType.Sphere);
            ink = Paint(0x172337); steel = Paint(0x718699, .6f); bone = Paint(0xffeaca);
            gold = Paint(0xca8535, .63f); black = Paint(0x090f1b);
            glow = Paint(0xffffff, .3f, NightRun.Tour[index].neon * 2);
            lamp = Paint(0xffe4b0, .3f, new Color(3,2.1f,1.3f));
            wall = Paint(new[] {0,0x76432e,0x801633,0x465860,0x064f47,0x273257}[index]);
            tile = Paint(new[] {0,0xac7146,0x45162b,0x69757c,0x236455,0x505a80}[index], index == 4 ? .72f : .32f);
            Grain(tile, index == 1);
            Grain(wall, false);
            Shell();
            Apron();
            switch (index)
            {
                case 1: Harbour(); break;
                case 2: Theatre(); break;
                case 3: Factory(); break;
                case 4: Casino(); break;
                case 5: Orbit(); break;
            }
            foreach (var pair in batches)
            {
                var mesh = Own(new Mesh { name = pair.Key.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 });
                mesh.CombineMeshes(pair.Value.ToArray());
                var group = Node("Surface", Vector3.zero);
                group.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                group.gameObject.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
            }
            batches.Clear();
            ambience = root.gameObject.AddComponent<AudioSource>();
            ambience.clip = Sound(index); ambience.loop = true; ambience.volume = 0;
            ambience.Play();
            Reset();
        }

        public void Dispose()
        {
            if (root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            foreach (var item in resources) if (item) Object.Destroy(item);
            resources.Clear();
        }
        T Own<T>(T obj) where T : Object { resources.Add(obj); return obj; }
        Mesh Primitive(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type); go.SetActive(false);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go); return mesh;
        }
        Material Paint(int rgb, float smooth = .28f, Color light = default)
        {
            var color = new Color32((byte)(rgb>>16), (byte)(rgb>>8), (byte)rgb, 255);
            var m = Own(new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color, name = $"Venue_{rgb:X6}" });
            m.SetFloat("_Smoothness",smooth);
            if (light.maxColorComponent > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",light); }
            return m;
        }
        void Grain(Material m, bool wood)
        {
            var tex = Own(new Texture2D(128,128,TextureFormat.RGB24,true));
            var data = new Color[128*128];
            for (int i = 0; i < data.Length; i++)
            {
                float x = i%128, y = i/128;
                float grain = PerlinNoise(x*.09f, y*.09f);
                float v = wood ? .68f+.32f*PerlinNoise(x*.035f, y*.52f+grain*3) : .8f+.15f*grain+.05f*Sin(i*37);
                data[i] = new Color(v,v,v);
            }
            tex.SetPixels(data); tex.Apply(true,true); m.SetTexture("_BaseMap",tex);
        }
        Transform Node(string name, Vector3 position)
        {
            var t = new GameObject(name).transform; t.SetParent(root,false); t.position = position; return t;
        }
        void Shape(Mesh mesh, Material m, Vector3 p, Vector3 size, Quaternion rot)
        {
            if (!batches.TryGetValue(m, out var list)) batches[m] = list = new();
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(p,rot,size) });
        }
        void Box(Material m, float x,float y,float z,float w,float h,float d,bool solid=false, float roll=0)
        {
            var p = new Vector3(x,y,z); var size = new Vector3(w,h,d);
            Shape(cube,m,p,size,Quaternion.Euler(0,0,roll));
            if (solid) Node("Solid",p).gameObject.AddComponent<BoxCollider>().size = size;
        }
        void Tube(Material m,float x,float y,float z,float diameter,float height,float roll=0,float pitch=0)
            => Shape(drum,m,new(x,y,z),new(diameter,height*.5f,diameter),Quaternion.Euler(pitch,0,roll));
        void Ball(Material m,float x,float y,float z,float diameter)
            => Shape(sphere,m,new(x,y,z),Vector3.one*diameter,Quaternion.identity);
        Light LightAt(Color color, float x,float y,float z,float intensity,float range)
        {
            var l = Node("Practical",new(x,y,z)).gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.range = range; l.intensity = intensity;
            return l;
        }
        void Label(string text,float x,float y,float z,float scale,bool reverse=false)
        {
            if (!sign) return;
            var t = Object.Instantiate(sign,root);
            t.transform.SetPositionAndRotation(new(x,y,z),Quaternion.Euler(0,reverse ? 180 : 0,0));
            t.transform.localScale = Vector3.one; t.gameObject.SetActive(true);
            t.text = text; t.color = Color.white; t.characterSize = scale;
            resources.Add(t.GetComponent<MeshRenderer>().material);
        }
        void Shell()
        {
            // Shared loading apron outside the venue, with matching edge lighting.
            Box(Index==1 ? wall : ink,0,-.06f,-11,Index==1 ? 14 : 32,.12f,20);
            for (int i = 0; i < 14; i++)
                foreach (int s in new[]{-1,1}) Box(glow,s*2.5f,.006f,-2.7f-i,.075f,.01f,.64f);
            Box(tile,0,-.05f,4,18,.1f,12);
            float step = Index == 1 ? .375f : 1;
            for (int j = 0; j < 12/step; j++)
                for (int i = 0; i < 6; i++)
                    Box(tile,-7.5f+i*3,-.022f,-2+step*(j+.5f),3,.063f,step);
            if (Index==1)
            {
                for(int i=0;i<32;i++) Box(wall,0,.0105f,-2+i*step,18,.001f,.019f);
            }
            if (Index==4)
            {
                for(int i=-8;i<=8;i++)
                    for(int j=-1;j<=9;j++)
                        Shape(cube,gold,new(i,.0105f,j),new(.085f,.001f,.085f),Quaternion.Euler(0,45,0));
            }
            foreach (int s in new[]{-1,1})
            {
                Box(wall,s*4.875f,1.55f,-2,8.25f,3.1f,.2f);
                Box(steel,s*.81f,1.1f,-2,.1f,2.2f,.32f);
                Box(glow,s*.87f,1.15f,-1.87f,.04f,2.25f,.05f);
                if (Index != 1)
                {
                    Box(wall,s*9.1f,3,4,.2f,6,12);
                    for (int j = 0; j < 6; j++)
                    {
                        Box(ink,s*8.9f,2.8f,-1+j*2,.2f,5.6f,.26f);
                        Box(glow,s*8.78f,2.9f,-1+j*2,.04f,2.6f,.08f);
                    }
                }
            }
            Box(ink,0,2.65f,-2,1.5f,.9f,.2f);
            Box(black,0,2.55f,-1.86f,1.6f,.5f,.12f);
            Label(NightRun.T("SALIDA","EXIT"),0,2.55f,-1.78f,.025f,true);
            if (Index != 1)
            {
                Box(ink,0,4.55f,-2,18,2.9f,.2f);
                Box(black,0,6,4,18,.12f,12);
                if (Index != 5) Box(wall,0,3,10.1f,18,6,.2f);
            }
            if (Index != 2 && Index != 5)
            {
                Tube(steel,4.5f,.95f,8.36f,.07f,4,90);
                foreach (float x in new[]{2.55f,6.45f}) Tube(steel,x,.47f,8.36f,.08f,.94f);
            }
            LightAt(new Color(1,.84f,.69f),2,3.3f,5,7,10);
            LightAt(new Color(.68f,.81f,1),-5,3.2f,5,6,10);
            LightAt(NightRun.Tour[Index].neon,0,2.6f,.6f,3,7);
            LightAt(new Color(.8f,.9f,1),0,3,-6,5,10);
        }
        // Surround the loading area without adding walls across the playable path.
        void Apron()
        {
            if (Index==1)
            {
                for (int j=0;j<10;j++)
                    foreach (int side in new[]{-1,1})
                    {
                        float x=side*6.8f,z=-3-j*1.75f;
                        Tube(wall,x,.49f,z,.29f,1.23f);
                        Tube(lamp,x,1.12f,z,.24f,.11f);
                        Tube(steel,x,.72f,z-.85f,.05f,1.76f,0,90);
                    }
                return;
            }
            Box(black,0,6,-21,40,15,.3f);
            foreach(int s in new[]{-1,1})
            {
                float x=s*10;
                Box(wall,x,4,-11,.36f,9,18);
                for(int i=0;i<7;i++)
                {
                    float z=-3-i*2.7f;
                    Box(ink,x*.97f,3,z,.42f,7,.32f);
                    Box(glow,x*.945f,2.4f,z,.1f,3,.08f);
                    Box(steel,x*.96f,1,z-1.35f,.6f,.15f,2.7f);
                    if (Index==3)
                    {
                        Box(i%2==0 ? tile : ink,x*.86f,1.1f,z,1.85f,2.2f,2.5f);
                        for(int j=0;j<7;j++) Box(steel,x*.765f,1.1f,z-1+j*.33f,.055f,2,.05f);
                    }
                    else if (Index==5)
                    {
                        Box(ink,0,6.3f,z,20,.36f,.55f);
                        Box(glow,0,6.1f,z,8,.1f,.18f);
                    }
                    else
                    {
                        for(int k=0;k<4;k++)
                            Box((i+k)%3==0 ? lamp : black,x*.975f,2.4f+k*1.53f,z-1.34f,.18f,1,1.5f);
                    }
                }
                for(int i=0;i<5;i++)
                {
                    Box(steel,s*(1+2*i),3,-20.7f,.15f,6,.15f);
                    Box(glow,s*(1+2*i),2.1f,-20.58f,.1f,1.4f,.08f);
                }
            }
            Box(ink,0,3,-2.26f,6.2f,1.15f,.3f);
            Label(NightRun.Name(Index).ToUpperInvariant(),0,3,-2.44f,.041f);
            for(int i=-8;i<=8;i++) Ball(lamp,.35f*i,2.48f,-2.46f,.082f);
            LightAt(NightRun.Tour[Index].neon,2,3,-12,5,11);
        }

        void Pattern(Material m, bool clouds)
        {
            var tex = Own(new Texture2D(512,256,TextureFormat.RGB24,true));
            var data = new Color[512*256];
            for (int i=0;i<data.Length;i++)
            {
                float u=(i%512)/512f, v=(i/512)/256f;
                float f=PerlinNoise(10*u,8*v)+.42f*PerlinNoise(36*u,42*v)+.18f*PerlinNoise(90*u,98*v);
                if (clouds)
                {
                    var ocean = Color.Lerp(new Color(.03f,.21f,.56f),new Color(.15f,.58f,.66f),f*.75f);
                    var land = Color.Lerp(ocean,new Color(.35f,.62f,.47f),SmoothStep(0,1,(f-.82f)*10));
                    float cloud=PerlinNoise(21*u,42*v+f*6)+.25f*PerlinNoise(72*u,130*v);
                    data[i]=Color.Lerp(land,new Color(.89f,.94f,1),Clamp01((cloud-.68f)*3));
                }
                else
                {
                    float h=Abs(v-.5f)*2;
                    data[i]=Color.Lerp(new Color(.12f,.15f,.39f),new Color(1,.48f,.24f),SmoothStep(0,1,h+.11f*f));
                }
            }
            tex.SetPixels(data); tex.Apply(true,true);
            m.color=Color.white; m.SetTexture("_BaseMap",tex);
            m.SetTexture("_EmissionMap",tex); m.SetColor("_EmissionColor",Color.white*(clouds ? .48f : .83f));
        }

        void Harbour()
        {
            var sea = Paint(0x175972,.75f,new Color(.035f,.16f,.21f));
            var coral = Paint(0xd8402e);
            var sky = Paint(0x361944,.1f,new Color(.43f,.2f,.27f));
            Pattern(sky,false);
            Grain(sea,true);
            waves=sea;
            waves.SetTextureScale("_BaseMap",new Vector2(7,12));
            Box(sea,0,-.73f,5,120,.15f,96);
            for (int i = 0; i < 28; i++)
            {
                float a = i*PI/14;
                Shape(cube,sky,new(42*Sin(a),13,42*Cos(a)),new(10,34,.2f),Quaternion.Euler(0,a*Rad2Deg,0));
                Box(ink,-28+2*i,.4f,26+Sin(i)*3,2.2f,2.1f+1.6f*Sin(i*1.6f),2);
            }
            Ball(lamp,-7,4.8f,32,5);
            var sails = Paint(0xcdd2ac,.22f,new Color(.18f,.14f,.1f));
            for (int i=0;i<3;i++)
            {
                float x=-10+i*5.6f,z=16+i%2*4;
                Box(coral,x,-.34f,z,3.1f,.58f,1);
                Box(bone,x,-.05f,z,3.23f,.12f,1.08f);
                Tube(ink,x,1.72f,z,.068f,3.6f);
                for (int j=0;j<24;j++)
                {
                    float w=(24-j)*.055f;
                    Box(sails,x-.09f-w*.5f,.36f+j*.123f,z,w,.127f,.045f);
                    Box(i==1 ? coral : sails,x+.1f+w*.38f,.36f+j*.096f,z,w*.76f,.1f,.045f);
                }
                Ball(lamp,x,3.52f,z,.115f);
            }
            for (int i=0;i<60;i++)
            {
                float x=-28+i*.94f;
                Box(lamp,x,.28f,22,.14f,.1f,.06f);
                if(i%3==0) Box(lamp,x,.85f,23,.15f,.13f,.06f);
            }
            for (int j=0;j<80;j++) Box(j%4==0 ? lamp : steel,19*Sin(47*j),-.64f,11+j*.18f,.4f+j%4*.34f,.025f,.035f);
            for (int i=0;i<7;i++)
            {
                Tube(i%2==0 ? bone : coral,13,.36f+i*.83f,19,3.4f-i*.26f,.84f);
            }
            Tube(ink,13,5.85f,19,2.7f,.32f);
            Tube(lamp,13,6.45f,19,1.6f,1.2f); Tube(ink,13,7.15f,19,2,.25f);
            LightAt(new Color(1,.53f,.23f),12,5.65f,16,9,7);
            for (int j=0;j<=12;j++)
            {
                float x=-9+j*1.5f;
                Tube(wall,x,.42f,9.88f,.25f,1.6f);
                Tube(bone,x,1,9.88f,.27f,.11f);
                if (j<12) Tube(steel,x+.75f,.75f,9.88f,.055f,1.5f,90);
            }
            foreach (int s in new[]{-1,1})
            {
                for (int j=0;j<7;j++) Tube(wall,8.9f*s,.5f,-2+j*2,.3f,1.5f);
                Tube(steel,8.9f*s,.9f,4,.08f,12,0,90);
                for (int j=0;j<4;j++)
                {
                    float x=s*(7.7f-j*.65f), z=1.3f+j*.42f;
                    Tube(coral,x,.54f,z,.78f,1.08f);
                    foreach (float y in new[]{.1f,.87f,1.06f}) Tube(steel,x,y,z,.805f,.06f);
                    var hit=Node("Keg",new(x,.54f,z)).gameObject.AddComponent<CapsuleCollider>();
                    hit.radius=.39f; hit.height=1.08f;
                }
            }
            for (int j=0;j<3;j++)
            {
                float x = -5+j*1.55f;
                Box(wall,x,.7f,6.2f,1.48f,1.4f,1.65f,true);
                foreach (float y in new[]{.1f,1.28f}) Box(gold,x,y,6.2f,1.51f,.12f,1.72f);
                Box(gold,x,.7f,5.34f,1.72f,.11f,.06f,false,38);
            }
            for (int j=0;j<2;j++) Tube(wall,2+j*5,2,8.94f,.22f,4);
            Box(ink,4.5f,3.4f,8.94f,5.6f,1,.25f);
            Label("PUERTO   02",4.5f,3.4f,8.78f,.05f);
            for (int j=0;j<13;j++) Ball(lamp,2+j*.41f,2.8f-.4f*Sin(j*PI/12),8.9f,.13f);
            moving = Node("Wind sock",new(2,4,8.94f));
            for(int i=0;i<5;i++)
            {
                var band = Node("Fabric",new(2+.2f*i,4,8.94f));
                band.SetParent(moving,true);
                band.localScale = new(.21f,.32f-.035f*i,.06f);
                band.gameObject.AddComponent<MeshFilter>().sharedMesh=cube;
                band.gameObject.AddComponent<MeshRenderer>().sharedMaterial=i%2==0 ? coral : bone;
            }
        }

        void Theatre()
        {
            var plum = Paint(0x430e35); var velvet = Paint(0xd02149,.4f);
            for (int i = 0; i < 52; i++)
            {
                float x = -8.85f + i*.347f;
                Tube(i%2==0 ? velvet : wall,x,2.9f,9.6f+.12f*Cos(i*PI),.51f,5.8f);
                Ball(plum,x,5.8f-.55f*Abs(Sin(i*PI/17)),9.12f,.91f);
            }
            Box(ink,-4,.16f,8.63f,10,.32f,2.38f,true);
            Box(glow,-4,.25f,7.42f,10,.055f,.04f);
            for (int i=0;i<22;i++) Ball(lamp,-8.7f+i*.45f,.17f,7.4f,.11f);
            // Drum kit on the raised stage.
            Box(plum,-3,.34f,8.4f,3.5f,.035f,1.65f);
            Tube(gold,-3,.79f,8.1f,.9f,.68f,0,90);
            Tube(bone,-3,.79f,7.75f,.84f,.05f,0,90);
            Tube(black,-3,.79f,7.71f,.29f,.04f,0,90);
            foreach (int side in new[]{-1,1})
            {
                float x=-3+side*.87f;
                Tube(steel,x,.84f,8.32f,.04f,1);
                Tube(velvet,x,1.07f,8.32f,.53f,.36f);
                Tube(bone,x,1.26f,8.32f,.55f,.04f);
                Tube(steel,x+side*.38f,1.01f,8.02f,.035f,1.39f);
                Tube(gold,x+side*.38f,1.71f,8.02f,.69f,.04f,side*8);
            }
            LightAt(new Color(1,.32f,.18f),-3,2.56f,8.15f,4,5);
            Box(black,-4,3.66f,9,7.6f,1.2f,.2f);
            Label("TEATRO   LUNA",-4,3.66f,8.85f,.061f);
            for(int j=0;j<3;j++)
            {
                float z=1+j*2.15f;
                for(int i=0;i<5;i++)
                {
                    if (j==1 && i<4) continue; // aisle for the cart
                    float x=3.95f+i*.94f;
                    Box(plum,x,.36f,z,.89f,.55f,.76f,true);
                    Box(velvet,x,.77f,z-.34f,.84f,.63f,.18f,true);
                    Box(gold,x,1.08f,z-.34f,.84f,.045f,.2f);
                }
                for(int i=0;i<2;i++)
                {
                    float x=-8.42f+i*.75f;
                    Box(plum,x,.4f,z-.5f,.8f,.8f,.75f,true);
                    Box(velvet,x,.92f,z-.82f,.8f,.45f,.15f);
                }
            }
            foreach (float x in new[]{-5.75f,-1.55f})
                Box(gold,x,.014f,3,.07f,.006f,9);
            foreach (float x in new[]{-8.25f,.45f})
            {
                Box(black,x,1,8,1,1.55f,.76f,true);
                foreach(float y in new[]{.72f,1.42f})
                {
                    Tube(steel,x,y,7.6f,.58f,.05f,0,90);
                    Tube(ink,x,y,7.56f,.49f,.05f,0,90);
                }
            }
            Tube(steel,0,5,5,.12f,18,90);
            for (int i=-4;i<5;i++) { Tube(black,2*i,4.7f,5,.42f,.56f); Tube(lamp,2*i,4.4f,5,.38f,.05f); }
            spot = LightAt(new Color(1,.65f,.19f),-4,4.4f,5,75,7);
            spot.type=LightType.Spot; spot.spotAngle=33; spot.innerSpotAngle=25;
            spot.transform.rotation=Quaternion.Euler(90,0,0);
        }

        void Factory()
        {
            var rust = Paint(0xd05420);
            for(int j=0;j<5;j++)
            {
                Box(steel,0,5.5f,j*2,18,.22f,.22f);
                Box(lamp,0,5.34f,j*2,3,.065f,.16f);
                Tube(j%2==0 ? rust : gold,0,4.55f+j*.24f,9.48f,.18f,18,90);
            }
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<4;i++)
                {
                    float x=s*(6.3f+i*.77f);
                    Box(rust,x,2.1f,8.97f,.13f,4.2f,.14f);
                    Box(rust,x,2.1f,.35f,.13f,4.2f,.14f);
                }
                foreach(float z in new[]{.35f,8.97f})
                {
                    float x=s*7.47f;
                    Box(ink,x,1.65f,z,2.52f,3.3f,1.25f,true);
                    for(int row=0;row<3;row++)
                    {
                        Box(gold,x,.1f+row*1.12f,z,2.64f,.13f,1.42f);
                        for(int i=0;i<3;i++)
                        {
                            float cx=x+(i-1)*.83f;
                            Box(i==row ? wall : tile,cx,.64f+row*1.12f,z,.77f,.94f,1.36f);
                            Box(bone,cx,.83f+row*1.12f,z-.69f,.32f,.17f,.02f);
                        }
                    }
                }
            }
            for(int j=0;j<18;j++)
            {
                float x=-8.5f+j;
                Box(j%2==0 ? gold : black,x,.014f,3.48f,1,.006f,.15f);
                Box(j%2==0 ? black : gold,x,.014f,4.53f,1,.006f,.15f);
            }
            for(int i=0;i<6;i++)
            {
                float x=-5+i*2;
                Box(ink,x,4.48f,8.75f,1.92f,.55f,.8f);
                Box(gold,x,4.48f,8.32f,1.8f,.32f,.05f);
            }
            Tube(steel,-3,3.53f,8.74f,.05f,1.45f);
            Box(rust,-3,2.72f,8.74f,.64f,.45f,.55f);
            Box(ink,0,3.15f,9.65f,7,1.6f,.3f);
            Label("CARGA   /   04",0,3.15f,9.45f,.061f);
            Box(black,1,.014f,5.85f,9,.006f,1.5f);
            for(int i=0;i<36;i++) Tube(steel,-3.38f+i*.25f,-.08f,5.85f,.214f,1.38f,0,90);
            belt = new Transform[9];
            for(int j=0;j<belt.Length;j++)
            {
                belt[j]=Node("Belt",new(-3+j,.04f,5.85f));
                foreach (int s in new[]{-1,1})
                {
                    var strip=Node("Direction",Vector3.zero);
                    strip.SetParent(belt[j],false);
                    strip.localPosition=new Vector3(0,0,s*.19f);
                    strip.localScale=new Vector3(.08f,.012f,.57f);
                    strip.localRotation=Quaternion.Euler(0,s*42,0);
                    strip.gameObject.AddComponent<MeshFilter>().sharedMesh=cube;
                    strip.gameObject.AddComponent<MeshRenderer>().sharedMaterial=glow;
                }
            }
            foreach (float z in new[]{5.13f,6.57f}) Box(gold,1,.02f,z,9,.01f,.075f);
        }
        void Casino()
        {
            var red = Paint(0xb52241);
            for (int i=0;i<9;i++)
            {
                float x=(i-4)*2;
                Tube(ink,x,2.8f,9.55f,.64f,5.6f);
                foreach(float y in new[]{.3f,4.55f,5.1f}) Tube(gold,x,y,9.55f,.82f,.17f);
                Box(glow,x,2.45f,9.21f,.05f,3.65f,.05f);
            }
            Box(ink,0,3.7f,9.01f,7.5f,1.36f,.2f);
            foreach(float y in new[]{3.07f,4.33f}) Box(gold,0,y,8.89f,7.45f,.07f,.08f);
            Label("GRAN   CASINO",0,3.7f,8.87f,.064f);
            for(int row=0;row<2;row++)
            for(int i=0;i<4;i++)
            {
                float x=row==0 ? -7.75f+i*1.25f : 4.9f+i*1.2f;
                float z=row==0 ? 7.45f : -.45f;
                Box(ink,x,1.15f,z,1.13f,2.3f,.9f,true);
                Box(gold,x,1.53f,z-.46f,1.08f,.78f,.04f);
                Box(bone,x,1.53f,z-.49f,.96f,.61f,.04f);
                for(int j=-1;j<=1;j++) Ball(j==0 ? gold : red,x+j*.31f,1.53f,z-.49f,.23f);
                Box(red,x,2.1f,z-.46f,.98f,.28f,.04f);
                Label("777",x,2.1f,z-.5f,.026f);
                for(int j=-2;j<=2;j++) Ball(lamp,x+j*.22f,2.32f,z,.09f);
            }
            for(int row=0;row<3;row++)
            {
                float r=.7f+row*.38f, y=3.7f+row*.44f;
                Tube(gold,0,y,4,r*2,.1f);
                for(int i=0;i<20;i++)
                {
                    float a=i*PI/10;
                    Tube(lamp,r*Cos(a),y-.18f,4+r*Sin(a),.07f,.45f);
                }
            }
            Tube(gold,0,5.3f,4,.09f,1.4f);
            Tube(glow,-3.7f,.018f,3.12f,1.58f,.012f);
            Tube(ink,-3.7f,.026f,3.12f,1.38f,.012f);
            Tube(gold,-3.7f,.038f,3.12f,.91f,.012f);
            for(int i=0;i<10;i++)
                Tube(bone,-3.7f+.58f*Cos(i*PI/5),.042f,3.12f+.58f*Sin(i*PI/5),.14f,.01f);
            LightAt(new Color(1,.65f,.15f),-3.7f,.52f,3.12f,1.2f,2);
            moving = Node("Shortcut",new(0,.51f,1.04f));
            moving.localScale = new(2,1.02f,.29f);
            moving.gameObject.AddComponent<BoxCollider>();
            moving.gameObject.AddComponent<MeshFilter>().sharedMesh=cube;
            moving.gameObject.AddComponent<MeshRenderer>().sharedMaterial=gold;
        }

        void Orbit()
        {
            var voidSky = Paint(0x030519); var land = Paint(0x3072b7,.28f,new Color(.04f,.14f,.34f));
            var ice = Paint(0x72caff,.4f,new Color(.15f,.6f,.99f));
            Pattern(land,true);
            Box(voidSky,0,4,28,110,45,.5f);
            Ball(ice,5,-2,21,16.2f); Ball(land,5,-2,20.67f,15.94f);
            var rand = new System.Random(775);
            for(int i=0;i<135;i++)
                Ball(i%3==0 ? glow : lamp,rand.Next(-210,210)*.1f,rand.Next(-30,160)*.1f,25,.03f+rand.Next(7)*.012f);
            Box(ink,0,.5f,9.95f,18,1,.2f,true);
            for(int i=-3;i<=3;i++)
            {
                Box(steel,i*3,3,9.8f,.23f,6,.3f);
                Box(ice,i*3,2.65f,9.62f,.06f,2.9f,.04f);
            }
            for(int i=0;i<5;i++)
            {
                float z=-.5f+2.3f*i;
                Box(steel,0,5.48f,z,12,.38f,.32f);
                Box(ice,0,5.26f,z,6,.05f,.26f);
                foreach(int s in new[]{-1,1})
                {
                    Box(steel,s*7.23f,4.12f,z,.37f,4.09f,.32f,false,45*s);
                    Box(ice,s*7.05f,3.92f,z,.07f,3.4f,.31f,false,45*s);
                }
            }
            foreach(var p in new Vector2[]{new(-5,3),new(-1,5.2f),new(4,2),new(6,6)})
            {
                Tube(ink,p.x,1.05f,p.y,1.65f,2.1f);
                Tube(steel,p.x,1.25f,p.y,1.7f,1.1f);
                for(int j=0;j<4;j++) Tube(glow,p.x,.38f+j*.53f,p.y,1.75f,.075f);
                for(int i=0;i<8;i++)
                {
                    float a=i*PI/4;
                    Shape(cube,ink,new(p.x+.86f*Sin(a),1.06f,p.y+.86f*Cos(a)),new(.12f,2.16f,.09f),Quaternion.Euler(0,45*i,0));
                }
                Tube(steel,p.x,2.15f,p.y,1.8f,.15f);
                Tube(ice,p.x,2.24f,p.y,1.3f,.04f);
                LightAt(new Color(.22f,.4f,1),p.x,2.4f,p.y,2.8f,4);
                var hit=Node("Reactor",new(p.x,1.05f,p.y)).gameObject.AddComponent<CapsuleCollider>();
                hit.radius=.86f; hit.height=2.1f;
            }
            foreach(float x in new[]{-2.6f,1.65f})
            {
                float z=x<0 ? 4 : 1.5f;
                Tube(ink,x,.015f,z,2.6f,.009f);
                for(int i=0;i<16;i++)
                    Tube(ice,x+1.18f*Cos(i*PI/8),.023f,z+1.18f*Sin(i*PI/8),.11f,.01f);
            }
            Box(ink,-5,4.35f,9.5f,6.8f,1,.15f);
            Label("ORBITAL   06",-5,4.35f,9.39f,.055f);
        }

        // Twelve seconds of seamless procedural ambience, independent from the bar jukebox.
        AudioClip Sound(int n)
        {
            const int rate=16000;
            var clip=Own(AudioClip.Create("Venue ambience",rate*12,1,rate,false));
            float[] data=new float[clip.samples]; var random=new System.Random(n);
            float low=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate, a=t*2*PI;
                low=Lerp(low,(float)random.NextDouble()-.5f,.055f);
                float hum=Sin(a*(n==3 ? 60 : 88));
                float note=Sin(a*(n==2 ? 220 : 330))+Sin(a*(n==2 ? 330 : 495));
                data[i]=n switch {
                    1 => low*(1+.7f*Sin(a/4))+.016f*Sin(117*a)*(1+Sin(a/6)),
                    2 => .038f*note*(1+Cos(a/3))+.022f*hum,
                    3 => .058f*hum+low*(.7f+.6f*Cos(a*3)),
                    4 => .045f*note*Pow(.5f+.5f*Cos(a*2),8)+low*.36f,
                    _ => .05f*(hum+Sin(89*a))+.024f*Sin(a*132)
                };
            }
            clip.SetData(data,0); return clip;
        }

        public void Reset()
        {
            lastCue=-8; open=false;
            if (Index==4) moving.position=new Vector3(0,.51f,1.04f);
        }
        public static Vector3 Motion(int index,Vector3 pos,Vector3 wish,float time,bool crouching)
        {
            if (pos.z<-.8f || pos.z>8.4f) return wish;
            if (index==1 && !crouching && pos.z<6.4f)
                wish.x+=Sin(time*PI/4)*1.25f;
            if (index==3 && Abs(pos.z-5.85f)<.75f && Abs(pos.x-1)<4.5f)
                wish.x-=1.65f;
            if (index==5)
            {
                float dx=pos.x+2.6f, dz=pos.z-4;
                float ex=pos.x-1.65f, ez=pos.z-1.5f;
                if (Min(dx*dx+dz*dz,ex*ex+ez*ez)<1.69f) wish*=1.55f;
            }
            return wish;
        }
        public void Tick(float t)
        {
            ambience.volume=GameSettings.EffectsVolume*.56f;
            if (Index==1)
            {
                moving.localRotation=Quaternion.Euler(0,90-85*Sin(t*PI/4),0);
                if (!GameSettings.ReduceMotion) waves.SetTextureOffset("_BaseMap",new Vector2(.03f*t,.065f*t));
            }
            if (Index==3 && !GameSettings.ReduceMotion)
                for (int i=0;i<belt.Length;i++)
                    belt[i].position=new Vector3(-3.48f+Repeat(i+.5f-t*1.65f,9),.04f,5.85f);
            if (Index==2)
            {
                var p=new Vector3(-4.5f+3.1f*Cos(t*PI/5),4.4f,5.85f);
                spot.transform.position=p;
                if (NpcBrain.Instance && t-lastCue>8)
                {
                    var d=NpcBrain.Instance.transform.position-p;
                    if (d.x*d.x+d.z*d.z<2.25f && NpcBrain.Instance.DistractBy(p,2.5f,"¡Aplausos!"))
                    {
                        lastCue=t;
                        if(GameAudio.Instance) GameAudio.Instance.Play2D("ping",.55f);
                    }
                }
            }
            if (Index==4 && PlayerControls.Local)
            {
                Vector3 d=PlayerControls.Local.transform.position-new Vector3(-3.7f,0,3.12f);
                if (!open && d.x*d.x+d.z*d.z<.64f)
                {
                    open=true;
                    if(GameAudio.Instance) GameAudio.Instance.Play2D("ping",.65f);
                }
                if (open) moving.position=Vector3.MoveTowards(moving.position,new Vector3(0,-.65f,1.04f),Time.deltaTime*2);
            }
        }
    }
}
