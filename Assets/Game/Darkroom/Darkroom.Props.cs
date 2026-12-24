using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public abstract partial class DarkroomRuntime {
    const string brass="bd884b", iron="393936", enamel="346453", paper="d7c6a2";
    const int Metal=10, Glass=11, Vinyl=12;
    readonly List<Mesh> customMeshes=new();

    // Profiles consist of radius/height pairs, starting at the base.
    Transform Turn(Vector3 origin,string tint,int finish,params float[] profile){
        const int steps=32;
        var vertices=new List<Vector3>();var indices=new List<int>();
        for(int i=0;i<profile.Length;i+=2){
            for(int j=0;j<steps;j++){
                float a=j*Mathf.PI*2/steps;
                int v=vertices.Count, w=j==steps-1?v-steps+1:v+1;
                vertices.Add(new(profile[i]*Mathf.Cos(a),profile[i+1],profile[i]*Mathf.Sin(a)));
                if(i>0)indices.AddRange(new[]{v-steps,v,w,w,w-steps,v-steps});
            }
        }
        var mesh=new Mesh{name="Профиль"};customMeshes.Add(mesh);
        mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        var go=new GameObject("Точёная деталь",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);go.transform.localPosition=origin;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=Finish(tint,finish);
        return go.transform;
    }
    Transform Rod(Vector3 a,Vector3 b,float radius,string color,int kind=Metal){
        var m=(a+b)*.5f;
        var tr=Box(m.x,m.y,m.z,2*radius,(a-b).magnitude*.5f,2*radius,color,kind,false,PrimitiveType.Cylinder).transform;
        tr.up=(b-a).normalized;return tr;
    }
    void Cord(Vector3 a,Vector3 b,float sag,float radius=.006f){
        var last=a;
        for(int j=1;j<=12;j++){
            float t=j/12f;var p=Vector3.Lerp(a,b,t)-Vector3.up*(sag*4*t*(1-t));
            Rod(last,p,radius,"231f1e",0);last=p;
        }
    }
    void SmallParts(){
        // Combine only the stationary additions, never gameplay objects.
        var parts=parent.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh!=null && !f.GetComponent<TextMesh>() && !(f.TryGetComponent<Collider>(out var collider) && collider.enabled)
            && f.GetComponent<MeshRenderer>().sharedMaterial.GetFloat("_Kind")<20)
            .GroupBy(f=>f.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
        foreach(var batch in parts){
            var list=new List<CombineInstance>();int count=0;
            void Bake(){
                var mesh=new Mesh{name=batch.Key.name};customMeshes.Add(mesh);
                mesh.CombineMeshes(list.ToArray(),true,true);
                var obj=new GameObject("Фурнитура • "+mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(parent,false);
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                obj.GetComponent<MeshRenderer>().sharedMaterial=batch.Key;
                list.Clear();count=0;
            }
            foreach(var f in batch){
                if(count+f.sharedMesh.vertexCount>60000)Bake();
                list.Add(new CombineInstance{mesh=f.sharedMesh,transform=f.transform.localToWorldMatrix});
                count+=f.sharedMesh.vertexCount;
                f.gameObject.SetActive(false);
                if(Application.isPlaying)Destroy(f.gameObject);
                else DestroyImmediate(f.gameObject);
            }
            if(count>0)Bake();
        }
    }
    void Bottle(float x,float y,float z,string c,float s){
        Turn(new(x,y,z),c,Glass,0,0,.052f,0,.064f,.012f,.064f,.195f,.061f,.218f,.049f,.234f,.028f,.249f,.028f,.28f,0,.28f).localScale=Vector3.one*s;
        Rod(new(x,y+.265f*s,z),new(x,y+.303f*s,z),.033f*s,iron);
        Rod(new(x,y+.075f*s,z),new(x,y+.19f*s,z),.065f*s,paper,0);
        Rod(new(x,y+.16f*s,z),new(x,y+.178f*s,z),.066f*s,"902d20",0);
        Label("Д–76",x,y+.124f*s,z-.066f*s,.033f*s,coal);
    }
    void Fittings(){
        Group("Салон • фототехника");
        for(int i=0;i<3;i++){
            float x=-3.26f+i*.135f;
            Rod(new(x,.962f,-.14f),new(x,1.12f,-.14f),.052f,"e49224",0);
            Rod(new(x,1.108f,-.14f),new(x,1.125f,-.14f),.055f,iron);
            Label("400",x,1.036f,-.195f,.035f,coal);
        }
        // Receipt reel, metal till trim, keys and a cooling grille.
        Rod(new(-1.68f,1.27f,.26f),new(-1.61f,1.27f,.26f),.066f,ivory,0);
        Box(-1.645f,1.213f,.136f,.065f,.004f,.2f,paper).transform.Rotate(27,0,0);
        for(int i=0;i<9;i++)Box(-1.32f+i*.028f,1.091f,-.117f,.011f,.057f,.004f,coal);
        for(int i=0;i<2;i++){
            Rod(new(-3.49f,.877f+i*.071f,-.365f),new(.195f,.877f+i*.071f,-.365f),.01f,brass);
            Box(-1.65f,.076f+i*.704f,-.344f,3.54f,.045f,.025f,iron,Metal);
        }
        for(int i=0;i<6;i++)Box(-.13f,.964f+.006f*i,.18f,.32f,.005f,.39f,i%2==0?paper:"866448").transform.Rotate(0,7*i-18,0);
        Label("24 ч",-.145f,.64f,-.369f,.074f,ivory);
        SmallParts();
        Group("Мокрый стол • увеличитель и кювета");
        Box(3.43f,1.01f,6.34f,.72f,.045f,.58f,iron,Metal);
        Rod(new(3.61f,1,6.54f),new(3.61f,2.01f,6.54f),.026f,"c5b799");
        Rod(new(3.61f,1.75f,6.54f),new(3.4f,1.75f,6.33f),.04f,iron);
        Turn(new(3.4f,1.72f,6.33f),iron,Metal,0,-.23f,.059f,-.23f,.059f,-.16f,.14f,-.15f,.14f,.02f,.127f,.1f,.076f,.15f,.05f,.17f,0,.17f);
        for(int i=0;i<5;i++)Rod(new(3.4f,1.5f+i*.018f,6.33f),new(3.4f,1.51f+i*.018f,6.33f),.062f,"998974");
        Cord(new(3.4f,1.89f,6.33f),new(3.97f,1.69f,6.5f),.41f);
        Box(3.41f,1.04f,6.32f,.43f,.01f,.32f,paper).transform.Rotate(0,14,0);
        for(int i=0;i<4;i++)Box(2.23f,1.743f+i*.013f,6.28f,1.03f,.016f,.53f,i%2==0?coal:iron,Metal);
        for(int i=0;i<15;i++)Box(1.71f+.012f*i,1.48f,5.947f,.006f,.13f,.018f,coal);
        for(int i=0;i<3;i++)Rod(new(2.49f+.057f*i,1.49f,5.954f),new(2.49f+.057f*i,1.49f,5.92f),.021f,i==2?"b73921":iron);
        for(int i=0;i<4;i++){
            float x=.57f+i*.95f;
            Box(x,.5f,5.934f,.924f,.785f,.045f,"573830",2);
            Rod(new(x-.14f,.788f,5.87f),new(x+.14f,.788f,5.87f),.016f,brass);
            for(int j=-1;j<=1;j+=2)Rod(new(x+j*.13f,.788f,5.87f),new(x+j*.13f,.788f,5.93f),.012f,brass);
        }
        for(int i=0;i<2;i++){
            float x=.61f+i*.6f;
            Box(x,1.003f,6.065f,.55f,.015f,.277f,"562c22",Glass);
            for(int j=-1;j<=1;j+=2){
                Box(x,1.026f,6.065f+j*.14f,.56f,.071f,.015f,ivory);
                Box(x+.27f*j,1.026f,6.065f,.017f,.071f,.28f,ivory);
            }
        }
        for(int i=0;i<3;i++)Rod(new(.12f,2.83f+i*.074f,3.19f),new(.12f,2.83f+i*.074f,6.9f),.027f,brass);
        SmallParts();
        WaitingRoom();
    }

    void WaitingRoom(){
        Group("Зал ожидания • гарнитур");
        Box(-3.937f,1.94f,.65f,.095f,1.32f,2.13f,"4e3827",2);
        Box(-3.88f,1.94f,.65f,.03f,1.239f,2.052f,"876146",12);
        for(int i=0;i<8;i++){
            float z=-.093f+i*.21f;
            float y=2.2f-.081f*Mathf.Sin(i*.73f);
            Box(-3.842f,y,z,.012f,.28f,.202f,paper).transform.Rotate(6*Mathf.Cos(i*4),0,0);
            Box(-3.832f,y+.014f,z,.009f,.196f,.177f,ivory,20+i);
            Rod(new(-3.81f,y+.12f,z),new(-3.85f,y+.12f,z),.013f,"a03318");
        }
        Label("НЕВОСТРЕБОВАННЫЕ    /    1994",-3.82f,1.815f,.65f,.081f,ivory,-90);
        for(int i=0;i<5;i++){
            float z=.05f+i*.324f;
            Box(-3.835f,1.535f,z,.019f,.244f,.302f,paper);
            Label("№ 0"+(i+1),-3.815f,1.547f,z,.061f,coal,-90);
        }
        for(int i=0;i<3;i++)for(int j=0;j<6;j++){
            float x=-.553f+i*.527f,y=.17f+j*.212f;
            Box(x,y,2.852f,.51f,.201f,.13f,(i+j)%3==0?"46524a":"38433e",Metal);
            Box(x,y,2.776f,.211f,.078f,.025f,brass,Metal);
            Box(x,y,2.76f,.183f,.055f,.012f,ivory);
            Label((110+i+j*3).ToString(),x,y,2.752f,.048f,coal);
        }
        // Skirting, ventilator and exposed conduit.
        for(int s=-1;s<=1;s+=2){
            Box(s*3.89f,.092f,0,.079f,.184f,6,oak,2);
            Box(s*3.923f,2.965f,0,.15f,.118f,6,"534335",2);
            Box(s*3.94f,1.93f,5,.075f,1.47f,3.8f,"afa28b",4);
        }
        for(int i=0;i<7;i++)Box(2.93f,2.57f+.052f*i,2.896f,1.11f,.039f,.069f,iron,Metal).transform.Rotate(-31,0,0);
        Cord(new(-3.96f,2.83f,2.52f),new(-2,3.044f,.19f),.348f);
        Cord(new(3.91f,2.785f,2.732f),new(1.47f,2.84f,2.86f),.18f);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<4;j++)Rod(new(-2+s*1.72f,.32f+j*.093f,3.1f),new(-2+s*1.72f,.32f+j*.093f,8.85f),.034f,"60503e");
            if(s==1)for(int j=0;j<5;j++)Cord(new(-3.79f,2.96f,3.32f+j*1.19f),new(-.24f,2.96f,3.63f+j*1.19f),.23f+j*.046f,.013f);
            for(int j=0;j<2;j++)Rod(new(s*.61f,.76f+j*1.14f,-2.858f),new(s*3.93f,.76f+j*1.14f,-2.858f),.022f,iron);
        }
        SmallParts();
        NightShop();
    }
}
