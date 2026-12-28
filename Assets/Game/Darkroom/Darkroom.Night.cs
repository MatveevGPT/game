using UnityEngine;
using System.Collections.Generic;

public abstract partial class DarkroomRuntime {
    const string night="Night/";
    Texture2D baked;
    Texture3D contactVolume,indirectVolume;
    readonly Dictionary<string,Texture2D> maps=new();
    Texture2D Map(string key){
        if(!maps.TryGetValue(key,out var tex))maps[key]=tex=Resources.Load<Texture2D>(night+key);
        return tex;
    }
    void LoadBake(){
        var bytes=Resources.Load<TextAsset>(night+"Lighting");
        if(!bytes || bytes.bytes.Length!=1024*512*10*2)return;
        baked=new Texture2D(1024,5120,TextureFormat.RHalf,false,true){filterMode=FilterMode.Point};
        baked.LoadRawTextureData(bytes.bytes);
        baked.Apply(false,true);
        var field=Resources.Load<TextAsset>(night+"Contact");
        if(!field||field.bytes.Length!=128*50*192)return;
        contactVolume=new Texture3D(128,50,192,TextureFormat.R8,false){
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        contactVolume.SetPixelData(field.bytes,0);
        contactVolume.Apply(false,true);
        var bounce=Resources.Load<TextAsset>(night+"Bounce");
        if(!bounce||bounce.bytes.Length!=64*25*96*4)return;
        indirectVolume=new Texture3D(64,25,96,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
            UnityEngine.Experimental.Rendering.TextureCreationFlags.None){
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        indirectVolume.SetPixelData(bounce.bytes,0);
        indirectVolume.Apply(false,true);
    }
    void Bind(Material mat,string key,bool prop=false){
        if(baked){mat.SetTexture("_DepthAtlas",baked);mat.SetFloat("_Shadows",1);}
        if(contactVolume)mat.SetTexture("_ContactVolume",contactVolume);
        if(indirectVolume)mat.SetTexture("_IndirectVolume",indirectVolume);
        if(key==null)return;
        string stem=prop?key:key+"_";
        mat.SetTexture("_Base",Map(stem+(prop?"_diff_1k":"Diffuse")));
        mat.SetTexture("_Relief",Map(stem+(prop?"_nor_gl_1k":"nor_gl")));
        var mask=Map(stem+(prop?"_arm_1k":"arm"));
        if(mask)mat.SetTexture("_Surface",mask);
        mat.SetFloat("_Mapped",prop?2:1);
    }
    void Surface(Material mat,int kind){
        string key=kind switch{
            1=>"herringbone_parquet",4 or 10 or 11 or 12 or 41 or 42 or 44 or 47 or 51 or 52 or 55 or 56 or 57=>"dirty_concrete",2 or 46=>"american_walnut_veneer",
            3=>"decrepit_wallpaper",13=>"grey_plaster_02",45=>"dirty_carpet",48=>"brown_leather",_=>null};
        Bind(mat,key);
        if(kind>=20 && kind<=32)mat.SetTexture("_Base",Map("Archive"));
        if(kind==5)mat.SetTexture("_Base",Map("Street"));
    }
    Transform Model(string key,Vector3 position,float scale,float angle){
        var prefab=Resources.Load<GameObject>(night+key);
        if(!prefab)throw new System.Exception("Missing model: "+key);
        var obj=Instantiate(prefab,parent,false);
        obj.name=key;
        obj.transform.SetLocalPositionAndRotation(position,Quaternion.Euler(0,angle,0));
        obj.transform.localScale=Vector3.one*scale;
        foreach(var r in obj.GetComponentsInChildren<MeshRenderer>()){
            var slots=r.sharedMaterials;
            for(int j=0;j<slots.Length;j++){
                var name=slots[j].name.Split('.')[0];
                if(name.StartsWith("shop_")){
                    slots[j]=name.Substring(5) switch{
                        "Oak"=>Finish("ba8861",46),"Walnut"=>Finish("895038",46),
                        "Edge"=>Finish("c59866",46),"Gold"=>Finish("c29154",47),
                        "Enamel"=>Finish("2e4845",44),"Shade"=>Finish("32211a",46),
                        "Hide"=>Finish("653924",48),"Trim"=>Finish("925b39",48),
                        "Braid"=>Finish("be9d61",49),"Velvet"=>Finish("48665e",49),
                        "Brocade"=>Finish("872e24",50),"Paper"=>Finish("ddc9a1",12),
                        _=>throw new System.Exception("Unknown furniture material "+name)
                    };
                    continue;
                }
                if(name.StartsWith("paint_")){
                    string hex=name.Substring(6);
                    if(key=="Ledger"||key=="Opaline"||key=="Rotor"){
                        slots[j]=Finish(hex,hex=="fff7ec"?43:hex=="a47b4c"||hex=="524033"?10:44);
                        continue;
                    }
                    slots[j]=Finish(hex,hex=="dfffca"||hex=="ffecbf"?58:hex=="100e10"||hex=="151416"?42:41);
                }else{
                    string surface=key;
                    if(key=="Camera_01"){
                        if(name=="Camera_01_lens"){slots[j]=Finish("141b20",11);continue;}
                        surface=name;
                    }
                    if(key=="vintage_suitcase")surface="vintage_suitcase_01";
                    if(key=="potted_plant_02")surface+=j==1?"_leaves":"_pot";
                    if(j==1 && (key=="wall_clock" || key=="portable_cassette_player")){
                        slots[j]=Finish("ffffff",38);
                        continue;
                    }
                    if(j==1 && key=="desk_lamp_arm_01"){
                        slots[j]=Finish("fff1bf",8);
                        continue;
                    }
                    if(key=="industrial_wall_lamp"&&j==1)surface+="_glass";
                    if(!materials.TryGetValue(surface,out var mat)){
                        mat=new Material(Resources.Load<Shader>("Emulsion")){name=surface};
                        Bind(mat,surface,true);
                        mat.SetFloat("_Kind",surface.EndsWith("_glass")?39:40);
                        materials[surface]=mat;
                    }
                    slots[j]=mat;
                }
            }
            r.sharedMaterials=slots;
        }
        if(key=="Archivist")Apron(obj.transform);
        return obj.transform;
    }
    Transform fan;
    void Albums(float x,float y,float z,int seed){
        string[] cloth={"453c31","4c4436","562e1f","3b4943","2b2824","9d8867","393533"};
        for(int i=0;i<7;i++){
            float xx=x-.147f+i*.049f,h=.228f+.119f*Mathf.Abs(Mathf.Sin(i*2.88f+seed));
            float depth=z+.028f*Mathf.Sin(21*i+seed);
            Box(xx,y+h/2,depth,.046f,h,.228f,cloth[(i+seed)%7],12);
            Box(xx,y+h-.014f,depth,.038f,.022f,.211f,"bca886",12);
            Box(xx,y+h-.003f,depth,.046f,.006f,.228f,cloth[(i+seed)%7],12);
            foreach(float offset in new[]{.031f,.041f,h-.029f})
                Box(xx,y+offset,depth-.115f,.045f,.004f,.003f,brass,Metal);
            Box(xx,y+h*.63f,depth-.115f,.029f,.054f,.003f,i%2==0?paper:iron,12);
        }
    }
    void CeilingAndDesk(){
        Group("Лепнина и электрика");
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<6;j++){
                float h=3.08f-j*.032f;
                float d=new[]{.168f,.129f,.115f,.096f,.067f,.077f}[j];
                Box(s*(4-d/2),h,0,d,.034f,6,"b6afa0",13);
                Box(0,h,s*(2.93f-d/2),8,.034f,d,"b6afa0",13);
            }
        }
        Rod(new(-.2f,2.7f,.44f),new(-.2f,3.09f,.44f),.019f,iron);
        Rod(new(-.2f,3.031f,.44f),new(-.2f,3.09f,.44f),.118f,iron);
        Rod(new(-.2f,2.61f,.44f),new(-.2f,2.269f,.44f),.003f,brass);
        Rod(new(-.2f,2.269f,.44f),new(-.2f,2.232f,.44f),.011f,oak);
        for(int i=0;i<2;i++){
            float x=i==0?-1.94f:1.55f,z=i==0?.45f:1.06f;
            Rod(new(x,2.78f,z),new(x,3.09f,z),.009f,iron);
            Rod(new(x,3.05f,z),new(x,3.09f,z),.082f,brass);
        }
        // Wrinkled telephone lead, loose prints and a pen by the till.
        Cord(new(-1.47f,1.02f,.287f),new(-2.01f,.99f,.359f),.019f,.004f);
        Rod(new(-.922f,.969f,.122f),new(-.845f,.969f,-.062f),.007f,coal);
        Rod(new(-.845f,.969f,-.062f),new(-.84f,.969f,-.074f),.004f,brass);
        for(int j=0;j<5;j++){
            float x=-1.945f+j*.059f,y=.963f+j*.003f,z=-.224f+.019f*Mathf.Cos(j);
            float a=13*Mathf.Sin(j*1.41f);
            Box(x,y,z,.123f,.002f,.147f,paper,12).transform.rotation=Quaternion.Euler(0,a,0);
            Box(x,y+.0014f,z,.112f,.118f,.0006f,paper,21+j).transform.rotation=Quaternion.Euler(90,a,0);
        }
        SmallParts();
        Group("Латунь и матовое стекло");
        Model("Ledger",new(-1.345f,.961f,.042f),.95f,174);
        Model("Opaline",new(-1.94f,2.48f,.45f),1,0);
        Model("Opaline",new(1.55f,2.48f,1.06f),1,0);
        fan=Model("Rotor",new(-.2f,2.686f,.44f),1,12);
    }
    void PhotoCorner(){
        Group("Портретная съёмка");
        // Collapsible tripod, locking collars, spirit level, hanging shutter cable.
        const float x=2.19f,z=-1.52f;
        Vector3 post=new(x,1.2f,z);
        for(int i=0;i<3;i++){
            float a=2.0944f*i+.82f;
            Vector3 axis=new(Mathf.Sin(a),0,Mathf.Cos(a));
            Vector3 foot=new Vector3(x,.038f,z)+axis*.44f;
            var top=post+axis*.063f;
            Rod(foot,top,.018f,"a19a86");
            Rod(Vector3.Lerp(foot,top,.47f),top,.029f,iron);
            Rod(Vector3.Lerp(foot,top,.44f),Vector3.Lerp(foot,top,.5f),.035f,brass);
            Rod(Vector3.Lerp(foot,top,.43f),post-Vector3.up*.51f,.009f,iron);
            Rod(foot-Vector3.up*.037f,foot+Vector3.up*.05f,.029f,coal);
        }
        Rod(post-Vector3.up*.53f,post+Vector3.up*.212f,.026f,iron);
        Rod(post+Vector3.up*.098f,post+Vector3.up*.171f,.069f,iron);
        Rod(post,post+Vector3.up*.056f,.092f,brass);
        Rod(post+Vector3.up*.14f,post+new Vector3(.26f,.044f,.017f),.012f,brass);
        Rod(post+new Vector3(.207f,.063f,.014f),post+new Vector3(.33f,.021f,.02f),.024f,iron);
        Box(x,1.389f,z,.214f,.041f,.186f,coal);
        Cord(new(x,1.51f,z),new(x+.25f,1.245f,z+.028f),.433f,.004f);
        Box(x,.68f,z,.67f,.68f,.68f,coal,0,true,PrimitiveType.Cylinder).GetComponent<Renderer>().enabled=false;
        // A textile runner and a low stack of mounted portraits on the waiting-room bench.
        Box(2.64f,.009f,.056f,1.85f,.016f,3.98f,"6a4740",45);
        for(int j=0;j<4;j++){
            float a=-7+j*3;
            Box(3.38f,.491f+j*.018f,.655f,.29f,.015f,.329f,j%2==0?oak:paper,12).transform.Rotate(0,a,0);
        }
        SmallParts();
        Model("vintage_video_camera",new(x,1.409f,z),2.95f,-38);
        // Foliage entering the frame from the window ledge.
        Box(-2.89f,.56f,-1.719f,.426f,1.12f,.426f,coal,0,true).GetComponent<Renderer>().enabled=false;
        Model("FlowerStand",new(-2.89f,0,-1.719f),1,164);
        Model("potted_plant_02",new(-2.89f,1.094f,-1.719f),1.72f,34);
    }
    void NightShop(){
        Group("Ночная смена • техника и мебель");
        PhotoCorner();
        Group("Техника и мебель");
        Model("desk_lamp_arm_01",new(-2.87f,.962f,.07f),.88f,259);
        Model("Camera_01",new(-2.057f,.962f,.092f),1.31f,166);
        Model("filmstrip_projector_8mm",new(-3.233f,.961f,-.076f),1.03f,104);
        Model("binder_notebook",new(-.125f,.961f,.155f),1.49f,166);
        Model("vintage_suitcase",new(-2.546f,0,8.589f),1,-7);
        Model("portable_cassette_player",new(-2.424f,.962f,-.132f),1.25f,167);
        Model("wall_clock",new(0,1.73f,2.822f),1.85f,180);
        Model("security_camera_01",new(2.89f,2.43f,2.615f),.93f,208);
        Model("mid_century_lounge_chair",new(3.43f,.018f,.655f),.872f,-83);
        Model("Settee",new(3.428f,.017f,-.864f),1,-90);
        Model("ThrowPillows",new(3.428f,.017f,-.864f),1,-90);
        foreach(int s in new[]{-1,1}){
            Model("potted_plant_02",new(3.43f*s,0,2.04f*s),1.37f,s*71);
            Box(3.43f*s,.29f,2.04f*s,.49f,.29f,.49f,coal,0,true,PrimitiveType.Cylinder).GetComponent<Renderer>().enabled=false;
            Model("industrial_wall_lamp",new(3.794f,1.62f,s*2.581f),1.28f,-90);
            Model("industrial_wall_lamp",new(3.793f,1.72f,4.87f+s*.92f),1.2f,-90);
        }
        Model("vintage_wooden_drawer_01",new(3.1f,0,2.403f),.807f,180);
        Box(3.1f,.42f,2.403f,1.35f,.83f,.77f,coal,0,true).GetComponent<Renderer>().enabled=false;
        Model("television_02",new(2.93f,.882f,2.352f),1.362f,199);
        Model("vintage_video_camera",new(3.434f,.882f,2.37f),2,208);
        // Framed adverts behind the register and the wet bench.
        Box(3.11f,1.96f,2.879f,1.03f,1.015f,.051f,coal);
        Box(3.11f,1.96f,2.843f,.974f,.96f,.022f,ivory,23);
        Box(3.832f,1.87f,4.84f,.021f,1.07f,.987f,ivory,32);
    }
}
