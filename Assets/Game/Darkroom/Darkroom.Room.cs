using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public abstract partial class DarkroomRuntime {
    const string coal="201e21", ivory="edd7ad", oak="935841", mint="62e4ce", red="ff301b";
    readonly Dictionary<string,Material> materials=new();
    readonly Dictionary<int,List<Transform>> targets=new();
    Font font;
    Material letters;
    Renderer strip;
    Transform parent;
    GameObject shelf,door,person,sign;
    Transform sheet;
    Material Finish(string hex,int kind){
        var key=hex+kind;
        if(!materials.TryGetValue(key,out var m)){
            m=new Material(Resources.Load<Shader>("Emulsion")){name=key};
            m.SetColor("_Tint",Col(hex));m.SetFloat("_Kind",kind);Surface(m,kind);materials[key]=m;
        }
        return m;
    }
    Color Col(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    GameObject Group(string name){
        var go=new GameObject(name);
        parent=go.transform;
#if UNITY_EDITOR
        if(!Application.isPlaying)parent.SetParent(transform,false);
#endif
        return go;
    }
    GameObject Box(float x,float y,float z,float w,float h,float d,string color,int kind=0,bool solid=false,PrimitiveType shape=PrimitiveType.Cube){
        var go=GameObject.CreatePrimitive(shape);
        go.transform.SetParent(parent,false);go.transform.localPosition=new(x,y,z);
        go.transform.localScale=new(w,h,d);go.GetComponent<Renderer>().sharedMaterial=Finish(color,kind);
        if(!solid)go.GetComponent<Collider>().enabled=false;
        return go;
    }
    void Tag(int i,GameObject g){
        if(!targets.ContainsKey(i))targets[i]=new();
        targets[i].Add(g.transform);
    }
    void Label(string str,float x,float y,float z,float size,string color,float yaw=0){
        var go=new GameObject(str);go.transform.SetParent(parent,false);
        go.transform.localPosition=new(x,y,z);go.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var tm=go.AddComponent<TextMesh>();tm.font=font;tm.fontSize=72;tm.characterSize=size/7;
        tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=Col(color);
        tm.text=str;go.GetComponent<Renderer>().sharedMaterial=letters;
    }
    // A single printed surface avoids depth fighting or text floating off the paper.
    void Ticket(int code,float x,float y,float front){
        Box(x,y,front-.005f,.178f,.072f,.01f,"e5cfa5");
        Label(code.ToString(),x,y,front-.011f,.034f,coal);
    }
    void BuildRoom(){
        Group("01 • Салон");
        Box(0,-.1f,3,8.2f,.2f,12.4f,"907d68",1,true);
        Box(0,3.2f,3,8.2f,.2f,12.4f,"938d7a",13,true);
        for(int s=-1;s<=1;s+=2){
            Box(s*4.08f,1.55f,3,.16f,3.1f,12.2f,"a48b6b",3,true);
            Box(s*3.98f,.54f,0,.06f,1.08f,6,"30504c",2);
            Box(s*3.94f,1.1f,0,.1f,.075f,6,oak,2);
            for(int j=0;j<20;j++)Box(s*3.93f,.52f,-2.9f+j*.31f,.04f,1.03f,.025f,coal);
        }
        Box(0,1.55f,-3.12f,8,3.1f,.2f,"122030",5,true);
        var rng=new System.Random(504);
        for(int s=-1;s<=1;s+=2){
            Box(2.31f*s,.36f,-2.96f,3.33f,.72f,.1f,"283934");
            for(int j=0;j<15;j++)Box(s*2.32f,2.88f-.065f*j,-2.91f,3.31f,.034f,.07f,"736957").transform.Rotate(22,0,0);
            for(int j=0;j<3;j++)Box(s*(1.15f+1.12f*j),1.85f,-2.87f,.027f,2.28f,.04f,coal);
            Box(s*.64f,1.5f,-2.89f,.085f,3,.1f,"91654a",2);
        }
        Box(0,.27f,-2.9f,1.25f,.54f,.08f,"4e3124",2);
        Box(.46f,1,-2.83f,.05f,.39f,.08f,"dfbb78");
        for(int s=-1;s<=1;s+=2)Box(.27f*s,1.99f,-2.85f,.008f,.71f,.01f,ivory);
        Tag(0,Box(0,1.6f,-2.79f,.95f,.33f,.045f,"993323",5));
        sign=Group("Открыто");Label("ОТКРЫТО",0,1.6f,-2.75f,.146f,ivory,180);
        Group("Перегородки");
        foreach(var p in new[]{(-3.35f,1.3f),(-.28f,2.06f),(3.1f,1.8f)}){
            Box(p.Item1,1.55f,3,p.Item2,3.1f,.16f,"967860",3,true);
            Box(p.Item1,.52f,2.89f,p.Item2,1.04f,.07f,"34433a",2);
        }
        Box(0,2.755f,3,8,.69f,.14f,"79634e",3,true);
        Box(0,1.5f,6,.16f,3,5.95f,coal,0,true);
        Box(2,1.55f,7,4,3.1f,.15f,"947669",4,true);
        Box(-2,1.55f,9,4,3.1f,.18f,"fff5df",7,true);
        Box(2,1.55f,8,4,3.1f,.15f,coal,0,true);
        Box(1.48f,2.62f,2.86f,1.55f,.29f,.08f,"561c16",12);
        Label("ПРОЯВОЧНАЯ",1.48f,2.62f,2.8f,.102f,"cba88a");
        for(int s=-1;s<=1;s+=2)Box(1.48f+s*.74f,1.2f,2.9f,.09f,2.42f,.18f,coal);
        Box(1.47f,2.38f,2.91f,1.55f,.036f,.23f,red,9);
        Box(-1.6f,2.74f,2.885f,3.76f,.57f,.06f,"24302e",2);
        Label("Ф О Т О А Т Е Л Ь Е",-1.79f,2.741f,2.84f,.158f,"b9ab8e");
        for(int s=-1;s<=1;s+=2)Box(-1.6f,2.745f+s*.215f,2.847f,3.55f,.009f,.009f,brass,Metal);
        shelf=Group("Стеллаж • настоящее");
        Box(-2,1.2f,2.71f,1.98f,2.4f,.17f,"36241c",2,true);
        Model("ArchiveCase",new(-2,0,2.52f),1,180);
        for(int j=0;j<5;j++){
            float y=.11f+j*.46f;
            for(int i=0;i<5;i++){
                string c=new[]{"a37a43","8b3928","365350","d0b886","554536"}[(i+j*3)%5];
                float x=-2.76f+i*.38f,h=.177f+(float)rng.NextDouble()*.193f;
                if((j==3&&i==2)||(j==1&&i==0)||(j==4&&i==4)){
                    Albums(x,y+.028f,2.43f,j);
                    continue;
                }
                Box(x,y+h/2+.03f,2.43f,.34f,h,.27f,c,12);
                Box(x,y+.084f,2.292f,.34f,.023f,.013f,j%2==0?brass:ivory);
                Ticket(101+j*5+i,x,y+.15f,2.293f);
                Box(x,y+h+.025f,2.43f,.35f,.036f,.295f,coal);

            }
        }
        Tag(4,shelf.transform.GetChild(0).gameObject);
        door=Group("Дверь • отпечаток");
        Tag(5,Box(-2,1.2f,2.87f,1.4f,2.4f,.12f,"172827",2,true));
        // Worn padded archive door, brass number plate, angled lever and keyhole.
        for(int s=-1;s<=1;s+=2){
            Box(-2+s*.68f,1.21f,2.78f,.094f,2.45f,.13f,"4e3221",2);
            Box(-2+s*.621f,1.18f,2.73f,.011f,2.36f,.02f,"a02315",6);
            Box(-2+s*.53f,1.19f,2.8f,.031f,2.18f,.04f,"856044",Metal);
        }
        foreach(float y in new[]{.114f,1.24f,2.27f})
            Box(-2,y,2.8f,1.06f,.031f,.04f,"856044",Metal);
        Box(-2,2.4f,2.76f,1.46f,.11f,.1f,oak,2);
        Box(-2,.021f,2.78f,1.28f,.028f,.06f,"da8550",6);
        Box(-2,1.7f,2.77f,.468f,.318f,.072f,brass,Metal);
        Box(-2,1.7f,2.727f,.432f,.284f,.018f,"43211b",Vinyl);
        Label("0 4",-2,1.7f,2.712f,.189f,ivory);
        for(int s=-1;s<=1;s+=2)
            Rod(new(-2+s*.184f,1.7f,2.72f),new(-2+s*.184f,1.7f,2.709f),.011f,brass);
        Box(-1.54f,1,2.764f,.092f,.26f,.09f,brass,Metal);
        Rod(new(-1.54f,.95f,2.726f),new(-1.54f,.95f,2.713f),.017f,coal);
        Rod(new(-1.54f,1.07f,2.735f),new(-1.54f,1.07f,2.63f),.028f,brass);
        Rod(new(-1.54f,1.07f,2.63f),new(-1.72f,1.06f,2.63f),.024f,brass);
        for(int i=0;i<3;i++)
            Rod(new(-2.61f,.22f+i*.91f,2.72f),new(-2.61f,.36f+i*.91f,2.72f),.026f,brass);
        door.SetActive(false);
        Group("Стойка выдачи");
        // Keep the playable footprint separate from the carved trim.
        Box(-1.65f,.48f,.13f,3.7f,.96f,.98f,oak,2,true).GetComponent<Renderer>().enabled=false;
        Model("Counter",new(-1.65f,0,.13f),1,180);
        Label("В Ы Д А Ч А",-1.65f,.49f,-.339f,.061f,"c2a778");
        Group("Конверт");Tag(1,Box(-.57f,.972f,-.06f,.46f,.022f,.317f,"eedfbe",12));
        Box(-.57f,.984f,-.06f,.038f,.003f,.319f,"ac281b",12);
        Box(-.57f,.985f,-.06f,.464f,.002f,.021f,"8b1810",12);
        Rod(new(-.57f,.986f,-.06f),new(-.57f,.997f,-.06f),.032f,"7a1913",Glass);
        for(int s=-1;s<=1;s+=2)Rod(new(-.57f+s*.228f,.983f,.098f),new(-.57f,.983f,-.094f),.0014f,"69533a",12);
        CeilingAndDesk();
        // Archival prints
        for(int j=0;j<3;j++){
            float z=-1.52f+j*1.52f;
            Box(3.92f,1.86f,z,.08f,1.21f,.9f,coal);
            Box(3.87f,1.86f,z,.04f,1.15f,.84f,ivory);
            Box(3.84f,1.91f,z,.025f,.89f,.74f,ivory,30+j);
            Label("ОКТЯБРЬ    /    198"+(j+4),3.835f,1.381f,z,.053f,coal,90);
        }
        Box(3.476f,.418f,-.35f,.91f,.82f,2.95f,"522421",0,true).GetComponent<Renderer>().enabled=false;
        Group("02 • Красная комната");
        Box(2,.45f,6.41f,3.86f,.9f,.93f,"472725",2,true);
        Box(2,.94f,6.41f,3.85f,.09f,1,ivory,4);
        Tag(3,Box(2.23f,1.32f,6.32f,1.32f,.68f,.74f,"4e605d",44,true));
        Box(2.23f,1.67f,6.32f,1.36f,.063f,.76f,iron,Metal);
        Box(2.23f,1.25f,5.937f,1.11f,.144f,.035f,"130e11");
        Box(2.23f,1.145f,5.77f,1.06f,.04f,.39f,coal);
        sheet=Box(2.22f,1.2f,5.95f,.42f,.02f,.39f,ivory,5).transform;
        Box(2.722f,1.505f,5.894f,.024f,.024f,.014f,mint,7);
        Label("ФОТОПРЕСС   04",2.16f,1.49f,5.897f,.040f,"cfbfa2");
        for(int j=0;j<5;j++)Bottle(.394f+.201f*j,.99f,6.39f+.072f*Mathf.Cos(j*5),coal,1.36f+.2f*Mathf.Cos(j*2.31f));
        strip=Box(2.15f,2.64f,6.81f,2.5f,.12f,.13f,"4e1b14",5).GetComponent<Renderer>();
        Box(2,2.28f,5.95f,3.9f,.008f,.008f,coal);
        for(int i=0;i<9;i++){
            float x=.32f+i*.42f;
            float angle=6*Mathf.Sin(2.61f*i+.5f);
            float offset=.01f*Mathf.Sin(i);
            Box(x,2.09f+offset,5.946f,.3f,.39f,.01f,"f0c4ae").transform.Rotate(0,0,angle);
            Box(x,2.12f+offset,5.938f,.257f,.28f,.008f,ivory,20+i).transform.Rotate(0,0,angle);
            Box(x,2.28f,5.931f,.029f,.092f,.029f,oak,2).transform.Rotate(0,0,angle*.5f);
        }
        Tag(2,Box(.16f,1.41f,4.36f,.15f,.52f,.37f,"8e8573",0,true));
        Box(.257f,1.39f,4.36f,.09f,.23f,.16f,red,7);
        Label("СВЕТ",.25f,1.83f,4.36f,.11f,ivory,-90);
        for(int i=0;i<5;i++){
            float z=3.55f+i*1.14f;
            Box(-2,2.78f,z,3.94f,.038f,.065f,"fee6c2",8);
            for(int s=-1;s<=1;s+=2)Box(-2+s*1.84f,1.4f,z,.15f,2.8f,.14f,coal);
        }
        // The last bay masks the visitor's exit from the corridor.
        Box(-.69f,1.48f,7.36f,1.36f,2.96f,.15f,"382c29",2,true);
        Fittings();
        person=Group("Незнакомец");
        visitorModel=Model("Archivist",Vector3.zero,1,180);
        person.transform.rotation=Quaternion.Euler(0,-28,0);
        person.transform.position=new(-2,0,2.1f);person.SetActive(false);
    }
}
