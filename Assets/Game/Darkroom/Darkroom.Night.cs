using UnityEngine;
using System.Collections.Generic;

public abstract partial class DarkroomRuntime {
    const string night="Night/";
    Texture2D baked;
    readonly Dictionary<string,Texture2D> maps=new();
    Texture2D Map(string key){
        if(!maps.TryGetValue(key,out var tex))maps[key]=tex=Resources.Load<Texture2D>(night+key);
        return tex;
    }
    void LoadBake(){
        var bytes=Resources.Load<TextAsset>(night+"Lighting");
        if(!bytes || bytes.bytes.Length!=512*256*8*2)return;
        baked=new Texture2D(512,2048,TextureFormat.RHalf,false,true){filterMode=FilterMode.Point};
        baked.LoadRawTextureData(bytes.bytes);
        baked.Apply(false,true);
    }
    void Bind(Material mat,string key,bool prop=false){
        if(baked){mat.SetTexture("_DepthAtlas",baked);mat.SetFloat("_Shadows",1);}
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
            1=>"old_linoleum_flooring_01",2=>"american_walnut_veneer",
            3=>"decrepit_wallpaper",13=>"grey_plaster_02",_=>null};
        Bind(mat,key);
        if(kind>=20 && kind<=32)mat.SetTexture("_Base",Map("Archive"));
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
                if(name.StartsWith("paint_")){
                    string hex=name.Substring(6);
                    slots[j]=Finish(hex,hex=="dfffca"||hex=="ffecbf"?9:hex=="100e10"||hex=="151416"?42:41);
                }else{
                    string surface=key;
                    // The clock's second submesh is the clear cover, not another dial.
                    if(key=="wall_clock" && j==1){
                        if(!materials.TryGetValue("ClockCover",out var glass)){
                            glass=new Material(Resources.Load<Shader>("ClockCover"));
                            materials["ClockCover"]=glass;
                        }
                        slots[j]=glass;
                        continue;
                    }
                    bool plant=key=="potted_plant_02";
                    if(plant)surface+=j==0?"_pot":"_leaves";
                    if(key=="industrial_wall_lamp"&&j==1)surface+="_glass";
                    if(!materials.TryGetValue(surface,out var mat)){
                        mat=new Material(Resources.Load<Shader>("Emulsion")){name=surface};
                        Bind(mat,surface,true);
                        mat.SetFloat("_Kind",plant ? (j==0 ? 44 : 45) : surface.EndsWith("_glass") ? 39 : 40);
                        if(plant)mat.SetTexture("_Surface",Map(surface+"_rough_1k"));
                        materials[surface]=mat;
                    }
                    slots[j]=mat;
                }
            }
            r.sharedMaterials=slots;
        }
        return obj.transform;
    }
    void NightShop(){
        Group("Ночная смена • техника и мебель");
        Model("desk_lamp_arm_01",new(-2.87f,.962f,.07f),.88f,79);
        Model("vintage_video_camera",new(-1.983f,.962f,.005f),2.28f,160);
        Model("portable_cassette_player",new(-2.424f,.962f,-.132f),1.25f,167);
        Model("wall_clock",new(0,1.73f,2.822f),1.85f,180);
        Model("security_camera_01",new(2.89f,2.43f,2.615f),.93f,208);
        for(int i=0;i<3;i++)
            Model("mid_century_lounge_chair",new(3.43f,.01f,-1.34f+i*.993f),.872f,-90+(i-1)*3);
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
        Box(3.11f,1.96f,2.843f,.974f,.96f,.022f,ivory,31);
        Box(3.832f,1.87f,4.84f,.021f,1.07f,.987f,ivory,32);
    }
}
