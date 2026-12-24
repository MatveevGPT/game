using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public partial class Darkroom {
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
            m.SetColor("_Tint",Col(hex));m.SetFloat("_Kind",kind);materials[key]=m;
        }
        return m;
    }
    Color Col(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    GameObject Group(string name){
        var go=new GameObject(name);parent=go.transform;return go;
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
    void Bottle(float x,float y,float z,string c,float s){
        Box(x,y+.13f*s,z,.13f*s,.13f*s,.13f*s,c,0,false,PrimitiveType.Cylinder);
        Box(x,y+.16f*s,z,.134f*s,.047f*s,.134f*s,ivory,0,false,PrimitiveType.Cylinder);
        Box(x,y+.285f*s,z,.08f*s,.03f*s,.08f*s,coal,0,false,PrimitiveType.Cylinder);
    }
    void BuildRoom(){
        Group("01 • Салон");
        Box(0,-.1f,3,8.2f,.2f,12.4f,"907d68",1,true);
        Box(0,3.2f,3,8.2f,.2f,12.4f,"938d7a",0,true);
        for(int s=-1;s<=1;s+=2){
            Box(s*4.08f,1.55f,3,.16f,3.1f,12.2f,"a48b6b",3,true);
            Box(s*3.98f,.54f,0,.06f,1.08f,6,"30504c",2);
            Box(s*3.94f,1.1f,0,.1f,.075f,6,oak,2);
            for(int j=0;j<20;j++)Box(s*3.93f,.52f,-2.9f+j*.31f,.04f,1.03f,.025f,coal);
        }
        for(int i=0;i<13;i++)Box(0,3.08f,-3+i,8,.035f,.025f,"46443d");
        for(int i=-3;i<=3;i++)Box(i,3.08f,3,.025f,.035f,12,"46443d");
        Box(0,1.55f,-3.12f,8,3.1f,.2f,"122030",5,true);
        var rng=new System.Random(504);
        for(int j=0;j<55;j++){
            float x=(float)rng.NextDouble()*8-4;
            Box(x,.8f+(float)rng.NextDouble()*1.5f,-3.01f,.025f,.035f,.01f,j%4==0?"df7855":"496c82",6);
        }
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
        Box(0,2.755f,3,8,.69f,.2f,"79634e",3,true);
        Box(0,1.5f,6,.16f,3,5.95f,coal,0,true);
        Box(2,1.55f,7,4,3.1f,.15f,"947669",4,true);
        Box(-2,1.55f,9,4,3.1f,.18f,"fff5df",7,true);
        Box(2,1.55f,8,4,3.1f,.15f,coal,0,true);
        Box(1.48f,2.62f,2.86f,1.55f,.29f,.08f,"78100a",6);
        Label("ПРОЯВОЧНАЯ",1.48f,2.62f,2.8f,.132f,"ffe4c1");
        for(int s=-1;s<=1;s+=2)Box(1.48f+s*.74f,1.2f,2.9f,.09f,2.42f,.18f,coal);
        Box(1.47f,2.38f,2.91f,1.55f,.036f,.23f,red,9);
        Box(-1.6f,2.74f,2.885f,3.76f,.57f,.06f,"1e3534");
        Label("Ф О Т О    /    2 4",-1.6f,2.76f,2.84f,.304f,"fff0bd");
        shelf=Group("Стеллаж • настоящее");
        Box(-2,1.2f,2.73f,1.98f,2.4f,.42f,"36241c",2,true);
        for(int j=0;j<5;j++){
            float y=.11f+j*.46f;
            Box(-2,y,2.46f,2.05f,.055f,.32f,oak,2);
            for(int i=0;i<5;i++){
                string c=new[]{"a37a43","8b3928","365350","d0b886","554536"}[(i+j*3)%5];
                float x=-2.76f+i*.38f,h=.22f+(float)rng.NextDouble()*.16f;
                Box(x,y+h/2+.03f,2.43f,.34f,h,.27f,c);
                Box(x,y+h+.025f,2.43f,.35f,.036f,.295f,coal);
                Box(x,y+.15f,2.286f,.16f,.059f,.01f,"cebda4");
            }
        }
        Tag(4,shelf.transform.GetChild(0).gameObject);
        door=Group("Дверь • отпечаток");
        Tag(5,Box(-2,1.2f,2.87f,1.4f,2.4f,.12f,"172827",2,true));
        for(int s=-1;s<=1;s+=2)Box(-2+s*.68f,1.21f,2.78f,.07f,2.45f,.13f,red,7);
        Box(-2,2.4f,2.76f,1.4f,.05f,.1f,red,7);
        Box(-2,.045f,2.78f,1.4f,.07f,.06f,ivory,9);
        Box(-1.52f,1.01f,2.73f,.12f,.12f,.13f,"ecc479",0,false,PrimitiveType.Sphere);
        Label("0 4",-2,1.68f,2.79f,.26f,ivory);
        door.SetActive(false);
        Group("Стойка выдачи");
        Box(-1.65f,.43f,.13f,3.55f,.86f,.86f,"5c3726",2,true);
        Box(-1.65f,.91f,.13f,3.7f,.1f,.98f,"b68d64",2,true);
        for(int j=0;j<30;j++)Box(-3.33f+.115f*j,.45f,-.313f,.045f,.8f,.035f,"855039",2);
        Box(-1.6f,.54f,-.36f,1.44f,.38f,.04f,"1d2626");Label("В Ы Д А Ч А",-1.6f,.54f,-.39f,.15f,ivory);
        Group("Конверт");Tag(1,Box(-.57f,.984f,-.06f,.53f,.044f,.36f,"ffe3a1",5));
        Box(-.57f,1.011f,-.06f,.06f,.012f,.36f,"bf301a");
        Group("Касса");Box(-1.35f,1.055f,.1f,.56f,.2f,.43f,"423d33");
        for(int i=0;i<5;i++)for(int j=0;j<4;j++)Box(-1.52f+i*.079f,1.164f,-.04f+j*.072f,.06f,.028f,.05f,i==4?"c94821":ivory);
        Box(-1.35f,1.26f,.26f,.55f,.24f,.13f,"b5ac8d");Box(-1.35f,1.27f,.185f,.41f,.126f,.03f,"0c2723");
        Label("  04.00",-1.35f,1.27f,.162f,.088f,mint);
        for(int i=0;i<4;i++)Bottle(-2.87f+i*.18f,.96f,.14f,i%2==0?oak:"22403b",1);
        for(int i=0;i<2;i++)Box(-1.5f+i,2.79f,.12f,.013f,.62f,.014f,coal);
        Box(-1,2.46f,.12f,2.4f,.105f,.36f,"44413a");Box(-1,2.399f,.12f,2.3f,.028f,.31f,"fff0bd",8);
        // Framed geometric prints
        for(int j=0;j<3;j++){
            float z=-1.52f+j*1.52f;
            Box(3.92f,1.86f,z,.08f,1.21f,.9f,coal);
            Box(3.87f,1.86f,z,.04f,1.15f,.84f,ivory);
            Box(3.84f,1.91f,z,.025f,.89f,.74f,j==1?"985330":"234347");
            Box(3.818f,2.01f,z,.024f,.5f,.5f,j==1?coal:"d19653",0,false,PrimitiveType.Sphere);
            for(int i=0;i<5;i++)Box(3.79f,1.56f+.06f*i,z,.014f,.037f,.74f,coal);
        }
        Box(3.55f,.28f,-.35f,.75f,.55f,2.95f,"522421",0,true);
        for(int i=0;i<3;i++)Box(3.5f,.566f,-1.31f+i*.96f,.79f,.10f,.92f,"92412c");
        Box(3.83f,.81f,-.35f,.22f,.62f,2.95f,"853528");
        Group("02 • Красная комната");
        Box(2,.45f,6.41f,3.86f,.9f,.93f,"472725",2,true);
        Box(2,.94f,6.41f,3.85f,.09f,1,ivory,4);
        Tag(3,Box(2.23f,1.32f,6.32f,1.32f,.68f,.74f,"978a70",0,true));
        Box(2.23f,1.67f,6.32f,1.37f,.09f,.76f,coal);
        Box(2.23f,1.25f,5.937f,1.11f,.144f,.035f,"130e11");
        Box(2.23f,1.145f,5.77f,1.06f,.04f,.39f,coal);
        sheet=Box(2.22f,1.2f,5.95f,.42f,.02f,.39f,ivory,5).transform;
        Box(2.73f,1.5f,5.92f,.049f,.05f,.04f,mint,7);
        Label("ПЕЧАТЬ    /    04",2.13f,1.49f,5.93f,.085f,ivory);
        for(int j=0;j<5;j++)Bottle(.39f+.205f*j,.99f,6.32f,coal,1.1f+j*.15f);
        strip=Box(2.15f,2.64f,6.81f,2.5f,.12f,.13f,"4e1b14",5).GetComponent<Renderer>();
        Box(2,2.28f,5.95f,3.9f,.008f,.008f,coal);
        for(int i=0;i<9;i++){
            float x=.32f+i*.42f;
            Box(x,2.09f,5.946f,.3f,.39f,.018f,"f0c4ae");
            Box(x,2.12f,5.932f,.257f,.28f,.012f,coal);
            Box(x,2.12f,5.917f,.103f,.15f,.015f,i%3==0?"6e1d18":"995041",0,false,PrimitiveType.Sphere);
            Box(x,2.28f,5.9f,.03f,.095f,.035f,oak);
        }
        Tag(2,Box(.16f,1.41f,4.36f,.15f,.52f,.37f,"8e8573",0,true));
        Box(.257f,1.39f,4.36f,.09f,.23f,.16f,red,7);
        Label("СВЕТ",.25f,1.83f,4.36f,.11f,ivory,-90);
        for(int i=0;i<5;i++){
            float z=3.55f+i*1.14f;
            Box(-2,2.78f,z,3.94f,.038f,.065f,"fee6c2",8);
            for(int s=-1;s<=1;s+=2)Box(-2+s*1.84f,1.4f,z,.15f,2.8f,.14f,coal);
        }
        person=Group("Незнакомец");
        Box(0,.74f,0,.59f,1.48f,.33f,"0c0a10",5);
        Box(0,1.42f,0,.83f,.41f,.39f,"0e0a0b",5,false,PrimitiveType.Sphere);
        for(int s=-1;s<=1;s+=2)Box(.38f*s,.82f,0,.116f,1.4f,.14f,"0c0b10",5).transform.Rotate(0,0,5*s);
        Box(0,1.78f,0,.39f,.56f,.37f,"c6b8a4",5,false,PrimitiveType.Sphere);
        foreach(int s in new[]{-1,1}){
            Box(.078f*s,1.815f,-.162f,.093f,.118f,.045f,coal,5,false,PrimitiveType.Sphere);
            Box(.075f*s,1.818f,-.187f,.016f,.019f,.012f,ivory,6);
        }
        for(int i=-6;i<=6;i++){
            float x=i*.016f;
            Box(x,1.659f+4*x*x,-.165f,.018f,.033f,.027f,"1b0b09",5);
        }
        for(int s=-1;s<=1;s+=2)for(int j=0;j<3;j++)
            Box(s*(.069f+j*.013f),1.746f,-.17f,.006f,.065f+.018f*j,.01f,"402624",5);
        person.transform.rotation=Quaternion.Euler(0,-20,0);
        person.transform.position=new(-2,0,2.1f);person.SetActive(false);
    }
}
