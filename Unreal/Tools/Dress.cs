#if UNITY_EDITOR
using System.Linq;
using UnityEngine;

// Runs only on the disposable export scene. Lengths are in metres.
public abstract partial class DarkroomRuntime {
    Transform lever,shutter,jamb,cords;
    void DressSalon(){
        foreach(var f in GetComponentsInChildren<MeshFilter>()){
            var t=f.transform;
            if(NearPoint(t,Mathf.Sign(t.position.x)*.27f,1.99f,-2.85f) ||
               (t.position.x>3.83f && t.position.x<3.93f && t.position.y>1.85f && t.position.y<1.92f && Mathf.Abs(t.position.z)<1.53f && t.localScale.y>.85f))
                f.GetComponent<MeshRenderer>().enabled=false;
            if(t.name=="portable_cassette_player") LayTape(f);
            if(t.name=="potted_plant_02" && t.position.y>1){
                var mesh=f.sharedMesh;
                var verts=mesh.vertices;
                var bottom=mesh.GetTriangles(0).Select(i=>t.TransformPoint(verts[i])).ToArray();
                var min=bottom.Min(v=>v.y);
                var b=new Bounds(bottom.First(v=>v.y<min+.01f),Vector3.zero);
                foreach(var v in bottom)if(v.y<min+.01f)b.Encapsulate(v);
                t.position+=new Vector3(-2.89f,1.108f,-1.719f)-new Vector3(b.center.x,min,b.center.z);
            }
            // Keep the storefront collider. Remove only the photographic backdrop.
            if(NearPoint(t,.46f,1,-2.83f) || t==targets[2][0] || NearPoint(t,0,1.55f,-3.12f) || NearPoint(t,.257f,1.39f,4.36f)
                || NearPoint(t,1.47f,2.38f,2.91f) || NearPoint(t,1.48f,2.62f,2.86f) || t.name=="Opaline")
                f.GetComponent<MeshRenderer>().enabled=false;
        }
        // Thin photo stock, with its leading edge just above the delivery ribs.
        sheet.localScale=new(.42f,.002f,.39f);
        sheet.position=new(2.22f,1.204f,5.95f);
        foreach(var label in GetComponentsInChildren<TextMesh>()){
            if(label.text=="Свет")label.transform.position=new(.120f,1.455f,4.36f);
            if(label.text=="Открыто")label.transform.position=new(0,1.6f,-2.535f);
            if(label.text.StartsWith("Октябрь"))label.transform.position=new(3.835f,1.258f,label.transform.position.z);
            if(label.text=="Невостребованные, 1994")label.transform.position=new(-3.817f,1.815f,.65f);
            if(label.text.StartsWith("№ 0"))label.transform.position+=Vector3.left*.009f;
        }
        Group("Brass and porcelain");
        Turn(new(-2.89f,1.094f,-1.719f),"753e27",44,0,0,.24f,0,.264f,.032f,.266f,.046f,.254f,.046f,.238f,.014f,0,.014f);
        foreach(var p in new[]{new Vector3(-1.94f,2.48f,.45f),new Vector3(1.55f,2.48f,1.06f)}) Pendant(p);
        targets[0][0].position=new(0,1.6f,-2.55f);
        Rod(new(0,2.415f,-2.93f),new(0,2.415f,-2.55f),.015f,iron);
        Rod(new(0,2.349f,-2.55f),new(0,2.415f,-2.55f),.012f,brass);
        cords=Group("Hanging sign bridle").transform;
        for(int s=-1;s<=1;s+=2){
            Rod(new(0,2.36f,-2.55f),new(s*.302f,1.747f,-2.55f),.005f,"bfaa85",57);
            Rod(new(s*.302f,1.734f,-2.55f),new(s*.302f,1.762f,-2.55f),.012f,brass);
        }
        GalleryPrints();
        SwitchGear();
        DarkDoor();
        jamb=Group("Archive casing").transform;
        foreach(Transform t in door.transform.Cast<Transform>().ToArray()){
            var p=t.position;
            if(Mathf.Abs(p.x+2)>.60f || p.y>2.36f || p.y<.03f)t.SetParent(jamb,true);
        }
        Group("Visitors");
        stork=Model("Archivist",Vector3.zero,1,180);
        doll=Model("Oracle",Vector3.zero,1,180);
        Yard();
    }
    static bool NearPoint(Transform t,float x,float y,float z)=>(t.position-new Vector3(x,y,z)).sqrMagnitude<.000001f;

    // The scan includes a detached cassette beyond a gap in its local X axis.
    void LayTape(MeshFilter f){
        var m=Instantiate(f.sharedMesh);
        var v=m.vertices;var n=m.normals;
        var q=Quaternion.Euler(90,0,0);
        bool Tape(int i)=>v[i].x<-.017f;
        for(int j=0;j<m.subMeshCount;j++){
            var tri=m.GetTriangles(j);
            for(int i=0;i<tri.Length;i+=3)
                if(Tape(tri[i])!=Tape(tri[i+1])||Tape(tri[i])!=Tape(tri[i+2]))throw new System.Exception("Player mesh changed");
        }
        var indices=Enumerable.Range(0,v.Length).Where(Tape).ToArray();
        var box=new Bounds(q*v[indices[0]],Vector3.zero);
        foreach(int i in indices)box.Encapsulate(q*v[i]);
        Vector3 dst=f.transform.InverseTransformPoint(new(-2.33f,.961f,-.21f));
        foreach(int i in indices){
            v[i]=dst+q*v[i]-new Vector3(box.center.x,box.min.y,box.center.z);
            n[i]=q*n[i];
        }
        m.vertices=v;m.normals=n;m.RecalculateBounds();f.sharedMesh=m;
    }

    void Pendant(Vector3 p){
        // Folded green enamel reflector, rolled edge, ceramic holder and ribbed diffuser.
        Turn(p,"25413b",44,.284f,-.043f,.282f,-.016f,.255f,.003f,.149f,.077f,.121f,.126f,.098f,.14f,0,.14f);
        Turn(p,"d9c6a4",43,0,.129f,.095f,.129f,.115f,.118f,.14f,.069f,.248f,-.004f,.277f,-.021f,.279f,-.043f);
        Turn(p,brass,Metal,.278f,-.044f,.282f,-.052f,.289f,-.047f,.288f,-.035f,.281f,-.032f,
            .28f,-.038f,.278f,-.044f);
        Turn(p,"554131",Metal,0,.135f,.108f,.135f,.105f,.151f,.068f,.171f,.062f,.215f,.042f,.236f,.039f,.32f,0,.32f);
        for(int i=0;i<5;i++)Rod(p+Vector3.up*(.24f+.013f*i),p+Vector3.up*(.246f+.013f*i),.046f,brass);
        Turn(p,"ffdda2",43,0,-.099f,.061f,-.09f,.118f,-.061f,.147f,-.018f,.149f,.03f,.114f,.057f,0,.057f);
        for(int j=0;j<8;j++){
            float a=j*Mathf.PI/4;
            Vector3 axis=new(Mathf.Sin(a),0,Mathf.Cos(a));
            var last=p+axis*.15f+Vector3.up*.024f;
            foreach(var pair in new[]{(.154f,-.021f),(.121f,-.066f),(.064f,-.097f),(.014f,-.106f)}){
                var tip=p+axis*pair.Item1+Vector3.up*pair.Item2;
                Rod(last,tip,.004f,iron);
                last=tip;
            }
        }
        Rod(p-Vector3.up*.119f,p-Vector3.up*.098f,.026f,brass);
    }

    void SwitchGear(){
        Group("Safety isolator");
        Box(.083f,1.536f,4.992f,.011f,3.072f,3.81f,"8b8977",13);
        for(int i=0;i<18;i++)for(int j=0;j<5;j++)
            Bevel(Box(.092f,.107f+.213f*j,3.203f+.212f*i,.014f,.21f,.209f,(i+2*j)%5==0?"546860":"5a716a",44));
        Bevel(Box(.099f,1.073f,4.99f,.035f,.032f,3.81f,iron,Metal));
        Bevel(Box(.166f,1.83f,4.36f,.094f,.165f,.41f,brass,Metal));
        Bevel(Box(.21f,1.83f,4.36f,.021f,.139f,.384f,"232e2e",44));
        for(int s=-1;s<=1;s+=2)
            Rod(new(.216f,1.83f,4.36f+s*.173f),new(.225f,1.83f,4.36f+s*.173f),.009f,brass);
        targets[2][0].position=new(.108f,1.41f,4.36f);
        targets[2][0].localScale=new(.025f,.134f,.176f);
        const string bakelite="c9c4ac";
        Bevel(Box(.101f,1.41f,4.36f,.019f,.144f,.186f,"887f70"));
        for(int s=-1;s<=1;s+=2){
            float z=4.36f+s*.0455f;
            Bevel(Box(.109f,1.41f,z,.019f,.139f,.089f,bakelite));
            Bevel(Box(.118f,1.41f,z,.006f,.042f,.025f,"867e71"));
            Bevel(Box(.121f,1.41f,z,.006f,.036f,.019f,"332e26"));
            foreach(float y in new[]{1.358f,1.462f}){
                Rod(new(.118f,y,z),new(.12f,y,z),.0042f,"867563",Metal);
                Box(.1204f,y,z,.001f,.001f,.006f,coal).transform.Rotate(25*s,0,0);
            }
        }
        lever=Group("Wall switch").transform;
        foreach(float z in new[]{4.3145f,4.4055f})
            Bevel(Box(.131f,1.402f,z,.032f,.012f,.014f,"ded5be")).transform.Rotate(0,0,-34);
    }

    // UVs in print coordinates. Raised ridges and a bowed paper edge catch side light.
    void PrintSurface(Vector3 center,float width,float height,int index,bool poster){
        var mesh=new Mesh();
        int nx=poster?32:10,ny=poster?48:1;
        var vertices=new Vector3[(nx+1)*(ny+1)];
        var uv=new Vector2[vertices.Length];
        var tri=new int[nx*ny*6];
        int k=0;
        for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){
            float u=(float)x/nx,v=(float)y/ny;
            int id=y*(nx+1)+x;
            float a=(u-.5f)*width,b=(.5f-v)*height;
            float fold=.002f*Mathf.Sin(21*u+index)*Mathf.Cos(v*33)+.004f*Mathf.Exp(-90*Mathf.Abs(v-.5f));
            vertices[id]=poster?new(-fold,b,-a):new(a,b,-.006f*Mathf.Sin(u*Mathf.PI));
            uv[id]=poster?new((index*512+6+500*u)/2048,1-(7+1010*v)/1024):new((index*128+9+110*u)/2048,1-(35+954*v)/1024);
            if(x<nx&&y<ny){
                int j=id+nx+1;
                tri[k++]=id;tri[k++]=id+1;tri[k++]=j;
                tri[k++]=j;tri[k++]=id+1;tri[k++]=j+1;
            }
        }
        mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();
        var go=new GameObject("Offset print",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);go.transform.position=center;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=Finish("ffffff",poster?60:61);
    }
    void GalleryPrints(){
        Group("Exhibition");
        for(int j=0;j<3;j++){
            float z=(j-1)*1.52f;
            Bevel(Box(3.936f,1.86f,z,.105f,1.37f,.774f,"3c291f",2));
            Bevel(Box(3.884f,1.86f,z,.023f,1.32f,.724f,"baa883",57));
            PrintSurface(new(3.86f,1.895f,z),.632f,1.183f,j,true);
            for(int s=-1;s<=1;s+=2){
                Bevel(Box(3.863f,1.86f,z+s*.362f,.056f,1.35f,.036f,"433526",2));
                Bevel(Box(3.863f,1.86f+s*.661f,z,.056f,.036f,.69f,"433526",2));
            }
            Bevel(Box(3.855f,1.258f,z,.039f,.048f,.237f,brass,Metal));
        }
    }
    void BindBooks(float x,float y,float z,int seed){
        string[] cloth={"35413a","852d21","ad935c","2d3634","704139","ccbc92","45312a","394752"};
        for(int i=0;i<7;i++){
            int index=(i+seed*4)%16;
            float xx=x-.147f+i*.049f,h=.228f+.119f*Mathf.Abs(Mathf.Sin(i*2.88f+seed));
            float depth=z+.028f*Mathf.Sin(21*i+seed);
            Bevel(Box(xx,y+h/2,depth,.046f,h,.228f,cloth[index%8],12));
            Bevel(Box(xx,y+h-.001f,depth+.005f,.036f,.005f,.207f,"bca886",12));
            PrintSurface(new(xx,y+h/2,depth-.115f),.045f,h,index,false);
        }
    }
    void DarkDoor(){
        Group("Light trap");
        Bevel(Box(1.48f,2.62f,2.87f,1.67f,.33f,.106f,"4e3221",2));
        Bevel(Box(1.48f,2.62f,2.825f,1.60f,.285f,.04f,brass,Metal));
        Bevel(Box(1.48f,2.62f,2.817f,1.576f,.263f,.029f,"52201b",44));
        for(int s=-1;s<=1;s+=2){
            float x=1.48f+s*.772f;
            Bevel(Box(x+s*.032f,1.18f,2.825f,.127f,2.36f,.097f,"694531",2));
            Bevel(Box(x,1.18f,2.771f,.065f,2.36f,.047f,"835a3f",2));
            Bevel(Box(x, .155f,2.805f,.186f,.31f,.164f,"533925",2));
            Rod(new(x,2.62f,2.807f),new(x,2.62f,2.791f),.012f,brass);
        }
        Bevel(Box(1.48f,2.395f,2.811f,1.79f,.108f,.172f,"4c3522",2));
        Bevel(Box(1.48f,2.375f,2.716f,.78f,.065f,.058f,iron,Metal));
        Rod(new(1.117f,2.37f,2.679f),new(1.843f,2.37f,2.679f),.021f,"b22513",9);
        for(int j=0;j<=8;j++){
            float x=1.12f+.09f*j;
            Rod(new(x,2.37f,2.677f),new(x+.009f,2.37f,2.677f),.026f,iron);
        }
        // Rail on the lab side. The panel parks behind the partition.
        Bevel(Box(2.24f,2.446f,3.185f,3.17f,.103f,.134f,iron,Metal));
        Rod(new(.645f,2.432f,3.258f),new(3.802f,2.432f,3.258f),.017f,brass);
        shutter=Group("Sliding door").transform;
        Bevel(Box(1.48f,1.20f,3.147f,1.57f,2.398f,.105f,"33443c",2,true));
        for(int s=-1;s<=1;s+=2){
            float z=3.147f+s*.055f;
            foreach(var section in new[]{(.56f,.778f),(1.673f,1.018f)}){
                float y=section.Item1,h=section.Item2;
                Bevel(Box(1.48f,y,z,1.232f,h,.023f,"536254",2));
                for(int j=-1;j<=1;j+=2){
                    Bevel(Box(1.48f+j*.62f,y,z,.044f,h+.035f,.055f,"745934",2));
                    Bevel(Box(1.48f,y+j*h/2,z,1.216f,.042f,.053f,"745934",2));
                    Bevel(Box(1.48f+j*.577f,y,z,.013f,h-.071f,.034f,"b78844",Metal));
                    Bevel(Box(1.48f,y+j*(h/2-.039f),z,1.161f,.013f,.034f,"b78844",Metal));
                }
            }
            Bevel(Box(1.48f,.083f,z,1.378f,.13f,.019f,"806039",Metal));
            Bevel(Box(.928f,1.08f,z+s*.027f,.112f,.414f,.024f,iron,Metal));
            for(int j=-1;j<=1;j+=2){
                float y=1.08f+j*.149f;
                Rod(new(.928f,y,z+s*.028f),new(.928f,y,z+s*.119f),.019f,brass);
                Rod(new(.928f,y,z+s*.03f),new(.928f,y,z+s*.057f),.039f,brass);
            }
            Rod(new(.928f,.914f,z+s*.119f),new(.928f,1.246f,z+s*.119f),.022f,brass);
            float x=1.48f+s*.522f;
            Bevel(Box(x,2.34f,3.223f,.071f,.22f,.041f,iron,Metal));
            Rod(new(x,2.433f,3.236f),new(x,2.433f,3.276f),.055f,coal);
        }
    }

    void Yard(){
        Group("Courtyard");
        Bevel(Box(.46f,1,-2.875f,.083f,.49f,.048f,"40342b",44));
        foreach(int s in new[]{-1,1}){
            float y=1+s*.163f;
            Rod(new(.46f,y,-2.875f),new(.46f,y,-2.836f),.035f,brass);
            Rod(new(.46f,y,-2.836f),new(.46f,y,-2.77f),.017f,brass);
            Rod(new(.46f,y-.017f,-2.77f),new(.46f,y+.017f,-2.77f),.026f,brass);
        }
        Rod(new(.46f,.837f,-2.77f),new(.46f,1.163f,-2.77f),.021f,"654929",2);
        var rng=new System.Random(1984);
        float Rand()=> (float)rng.NextDouble();
        // Window sill, weather seals, exterior apron, wet road and pavement.
        for(int s=-1;s<=1;s+=2){
            Bevel(Box(2.31f*s,.732f,-2.945f,3.32f,.064f,.31f,"6f5842",2));
            Bevel(Box(2.31f*s,1.951f,-2.914f,3.32f,.036f,.055f,iron,Metal));
            Bevel(Box(2.31f*s,.351f,-2.902f,3.28f,.665f,.023f,"3a4b41",2));
            Box(4.09f*s,1.41f,-3.3f,.21f,3.58f,.8f,"716758",13);
        }
        Box(0,-.303f,-10,48,.15f,16,"5b6568",51);
        for(int k=0;k<2;k++){
            float z=k==0?-4.294f:-11.82f;
            for(int j=-18;j<18;j++){
                Box(j+.5f,-.163f,z,.99f,.13f,2.55f,"958d7e",4);
                Box(j+.5f,-.135f,z+(k==0?-1.31f:1.31f),.992f,.185f,.145f,"756f63",4);
            }
        }
        for(int j=-8;j<=8;j++)Box(2.12f*j,-.224f,-8,1.15f,.006f,.128f,"c2b9a2",57);
        // Recessed windows, sills, mullions and heating pipes on the opposite block.
        Box(0,8,-14.62f,44,17,2,"686560",13);
        for(int k=0;k<4;k++){
            float y=1.56f+3.1f*k;
            Box(0,y-1.42f,-13.546f,44,.093f,.181f,"988875",4);
            for(int j=-7;j<=7;j++){
                float x=j*2.83f;
                Box(x,y,-13.545f,1.71f,1.988f,.18f,"312f2d",2);
                bool lit=Rand()<.21f;
                Box(x,y,-13.436f,1.532f,1.815f,.063f,lit?(Rand()>.5f?"a27247":"577879"):"182637",lit?9:11);
                Box(x,y-.976f,-13.36f,1.87f,.11f,.402f,"857d70",4);
                Box(x,y,-13.374f,.061f,1.837f,.088f,"453f38",2);
                Box(x,y+.427f,-13.372f,1.62f,.063f,.09f,"453f38",2);
                if(lit)for(int i=0;i<8;i++)Box(x,y+.821f-.096f*i,-13.398f,1.535f,.052f,.015f,"684638",2);
            }
        }
        for(int j=-3;j<=3;j++){
            float x=j*5.66f+1.414f;
            Rod(new(x,-.1f,-13.3f),new(x,13,-13.3f),.073f,iron);
            for(int i=0;i<5;i++)Rod(new(x,2.6f*i,-13.3f),new(x,2.6f*i+.05f,-13.3f),.095f,brass);
        }
        // Street-level entrance, canopy supports and rainwater downspout.
        Bevel(Box(-4.22f,1.075f,-13.251f,1.992f,2.4f,.263f,"263c39",2));
        for(int s=-1;s<=1;s+=2){
            float x=-4.22f+s*.434f;
            Bevel(Box(x,1.057f,-13.106f,.84f,2.24f,.08f,"4e5e56",2));
            Bevel(Box(x,1.526f,-13.056f,.628f,.961f,.044f,"4e5551",11));
            Rod(new(-4.22f+s*.112f,.868f,-12.982f),new(-4.22f+s*.112f,1.183f,-12.982f),.021f,brass);
            Rod(new(-4.22f+s*1.061f,2.315f,-12.195f),new(-4.22f+s*1.061f,2.922f,-13.47f),.023f,iron);
        }
        Bevel(Box(-4.22f,2.32f,-12.775f,2.62f,.121f,1.416f,"44413b",4));
        Bevel(Box(-4.22f,2.23f,-12.961f,.823f,.086f,.177f,"917a49",9));
        for(int j=-2;j<=2;j++){
            float x=j*7.5f+2.55f;
            Turn(new(x,-.1f,-5.22f),"2a3535",Metal,0,0,.18f,0,.169f,.192f,.109f,.27f,.088f,.58f,.057f,.603f,.042f,3.26f,0,3.28f);
            Rod(new(x,3.201f,-5.22f),new(x,3.201f,-5.96f),.045f,iron);
            Rod(new(x,2.69f,-5.22f),new(x,3.2f,-5.74f),.022f,iron);
            Turn(new(x,3.201f,-5.96f),iron,Metal,.305f,-.206f,.124f,-.041f,.058f,.057f,0,.057f);
            Rod(new(x,2.936f,-5.96f),new(x,3.008f,-5.96f),.18f,"ffbf7e",43);
            Cord(new(x,3.141f,-5.22f),new(x+7.5f,3.141f,-5.22f),.42f,.011f);
        }
        // Slatted bench with cast supports and a litter bin.
        for(int j=0;j<7;j++){
            Bevel(Box(.48f,.336f,-11.83f+j*.067f,2.1f,.039f,.059f,"6c4731",2));
            Bevel(Box(.48f,.414f+j*.068f,-11.888f-j*.012f,2.1f,.057f,.033f,"60412d",2));
        }
        foreach(float x in new[]{-.314f,1.274f}){
            Rod(new(x,-.1f,-11.83f),new(x,.884f,-11.99f),.034f,iron);
            Rod(new(x,-.1f,-11.456f),new(x,.328f,-11.456f),.036f,iron);
            Rod(new(x,.295f,-11.407f),new(x,.295f,-11.938f),.036f,iron);
        }
        Turn(new(2.17f,-.1f,-11.63f),"34544a",44,0,0,.165f,0,.193f,.65f,.208f,.69f,.208f,.729f,.169f,.729f,.15f,.621f,0,.621f);
        for(int j=-22;j<=22;j++){
            float x=j*.391f;
            Rod(new(x,-.09f,-10.984f),new(x,1.025f,-10.984f),.021f,iron);
        }
        foreach(float y in new[]{.22f,.92f})Rod(new(-8.7f,y,-10.984f),new(8.7f,y,-10.984f),.023f,iron);
        // Irregular bare branches cross several depth planes in front of the windows.
        void Limb(Vector3 a,Vector3 dir,float r,int depth){
            Vector3 next=a;
            for(int i=1;i<=5;i++){
                var off=new Vector3(Rand()-.5f,0,Rand()-.5f)*dir.magnitude*.06f;
                var b=a+dir*(i*.2f)+off;
                float width=r*(1-.056f*i);
                Rod(next-dir.normalized*(.4f*width),b+dir.normalized*(.45f*width),width,"432d1d",2);
                next=b;
            }
            if(depth<=0)return;
            var side=new Vector3(Rand()-.5f,.14f,Rand()-.5f).normalized;
            Limb(next,dir*(.55f+Rand()*.26f)+side*dir.magnitude*.32f,r*.67f,depth-1);
            Limb(next,dir*.44f-side*(.39f+.19f*Rand())*dir.magnitude+Vector3.up*.29f,r*.55f,depth-1);
            if(depth>2)Limb(a+dir*.63f,new Vector3(Rand()-.5f,.12f+Rand()*.28f,Rand()-.5f)*dir.magnitude,r*.36f,depth-2);
        }
        foreach(float x in new[]{-6.46f,-1.92f,4.35f,8.35f})
            Limb(new(x,-.12f,-11.65f),new(.24f-Rand()*.48f,1.42f+Rand(),0),.112f,4);
    }
}
#endif
