using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public abstract partial class DarkroomRuntime {
    const string brass="bd884b", iron="393936", enamel="346453", paper="d7c6a2";
    const int Metal=10, Glass=11, Vinyl=12;
    readonly List<Mesh> customMeshes=new();
    readonly Dictionary<Vector3,Mesh> bevels=new();

    // Keep the unit box and its collider dimensions. The inner grid marks
    // the tangent points of a quarter round on each of the twelve edges.
    GameObject Bevel(GameObject obj){
        var size=obj.transform.localScale;
        if(!bevels.TryGetValue(size,out var mesh)){
            float radius=Mathf.Min(.026f,.23f*Mathf.Min(size.x,size.y,size.z));
            Vector3 core=size*.5f-Vector3.one*radius;
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var indices=new List<int>();
            for(int axis=0;axis<3;axis++)for(int s=-1;s<=1;s+=2){
                int a=(axis+1)%3,b=(axis+2)%3;
                float Grid(int j,int dim)=>j<3?-core[dim]-radius*(1-j*.5f):core[dim]+radius*(j-3)*.5f;
                for(int y=0;y<6;y++)for(int x=0;x<6;x++){
                    Vector3 p=Vector3.zero;
                    p[axis]=s*size[axis]*.5f;p[a]=s*Grid(x,a);p[b]=Grid(y,b);
                    Vector3 centre=Vector3.Min(core,Vector3.Max(-core,p));
                    Vector3 normal=(p-centre).normalized;
                    p=centre+normal*radius;
                    int v=vertices.Count;
                    vertices.Add(new(p.x/size.x,p.y/size.y,p.z/size.z));
                    normals.Add(Vector3.Scale(normal,size).normalized);
                    if(x>0 && y>0)indices.AddRange(new[]{v-7,v-6,v,v,v-1,v-7});
                }
            }
            mesh=new Mesh{name="Скруглённые кромки"};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTriangles(indices,0);
            customMeshes.Add(mesh);bevels.Add(size,mesh);
        }
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        return obj;
    }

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
            && f.GetComponent<MeshRenderer>().sharedMaterial.GetFloat("_Kind") is <20 or 57)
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
        Group("Мокрый стол • увеличитель и кювета");
        Box(3.43f,1.01f,6.34f,.72f,.045f,.58f,iron,Metal);
        Rod(new(3.61f,1,6.54f),new(3.61f,2.01f,6.54f),.026f,"c5b799");
        Rod(new(3.61f,1.75f,6.54f),new(3.4f,1.75f,6.33f),.04f,iron);
        Turn(new(3.4f,1.72f,6.33f),iron,Metal,0,-.23f,.059f,-.23f,.059f,-.16f,.14f,-.15f,.14f,.02f,.127f,.1f,.076f,.15f,.05f,.17f,0,.17f);
        for(int i=0;i<5;i++)Rod(new(3.4f,1.5f+i*.018f,6.33f),new(3.4f,1.51f+i*.018f,6.33f),.062f,"998974");
        Cord(new(3.4f,1.89f,6.33f),new(3.97f,1.69f,6.5f),.41f);
        Box(3.41f,1.04f,6.32f,.43f,.01f,.32f,paper).transform.Rotate(0,14,0);
        for(int i=0;i<4;i++)Box(2.23f,1.743f+i*.013f,6.28f,1.03f,.016f,.53f,i%2==0?coal:iron,Metal);
        // Bakelite side panels, a brass feed drum, pressure gauge and milled knobs.
        Bevel(Box(2.23f,1.493f,5.929f,1.236f,.187f,.042f,"b2a689",44));
        Box(2.16f,1.49f,5.905f,.387f,.086f,.009f,iron,Metal);
        for(int i=0;i<12;i++)
            Box(1.68f+.017f*i,1.49f,5.905f,.008f,.107f,.01f,coal);
        for(int s=-1;s<=1;s+=2){
            float x=2.23f+.614f*s;
            Bevel(Box(x,1.286f,5.953f,.072f,.536f,.133f,"42271c",2));
            Rod(new(x,1.071f,5.871f),new(x,1.591f,5.871f),.017f,brass);
            Box(2.23f+.505f*s,1.157f,5.765f,.026f,.044f,.39f,iron,Metal);
            foreach(float y in new[]{1.432f,1.556f}){
                Rod(new(x-s*.052f,y,5.905f),new(x-s*.052f,y,5.898f),.009f,iron);
                Box(x-s*.052f,y,5.893f,.013f,.003f,.002f,coal);
            }
        }
        foreach(float y in new[]{1.205f,1.292f}){
            Rod(new(1.698f,y,5.919f),new(2.762f,y,5.919f),.028f,iron);
            for(int j=0;j<8;j++){
                float xx=1.745f+j*.135f;
                Rod(new(xx,y,5.919f),new(xx+.042f,y,5.919f),.035f,j%3==0?brass:coal);
            }
        }
        for(int j=0;j<8;j++)
            Box(1.857f+j*.107f,1.168f,5.765f,.009f,.01f,.316f,"77664d",Metal);
        foreach(var k in new[]{(5.916f,.083f,iron),(5.892f,.071f,brass),(5.882f,.062f,paper)})
            Rod(new(2.484f,1.498f,k.Item1),new(2.484f,1.498f,k.Item1-.014f),k.Item2,k.Item3);
        for(int j=0;j<=12;j++){
            float a=(j-6)*.226f;
            Vector3 axis=new(Mathf.Sin(a),Mathf.Cos(a),0),pivot=new(2.484f,1.49f,5.866f);
            Rod(pivot+axis*.045f,pivot+axis*.054f,.0018f,iron);
        }
        Rod(new(2.484f,1.481f,5.862f),new(2.453f,1.524f,5.862f),.003f,red);
        for(int i=0;i<2;i++){
            float x=2.605f+i*.059f;
            Rod(new(x,1.484f,5.921f),new(x,1.484f,5.869f),.026f,iron);
            Rod(new(x,1.484f,5.874f),new(x,1.484f,5.866f),.021f,coal);
            Box(x,1.495f,5.862f,.003f,.016f,.003f,paper);
        }
        for(int i=0;i<4;i++){
            float x=.57f+i*.95f;
            Bevel(Box(x,.5f,5.934f,.924f,.785f,.045f,"573830",2));
            Rod(new(x-.14f,.788f,5.87f),new(x+.14f,.788f,5.87f),.016f,brass);
            for(int j=-1;j<=1;j+=2)Rod(new(x+j*.13f,.788f,5.87f),new(x+j*.13f,.788f,5.93f),.012f,brass);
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
        Label("Невостребованные, 1994",-3.82f,1.815f,.65f,.081f,ivory,-90);
        for(int i=0;i<5;i++){
            float z=.05f+i*.324f;
            Box(-3.835f,1.535f,z,.019f,.244f,.302f,paper);
            Label("№ 0"+(i+1),-3.815f,1.547f,z,.061f,coal,-90);
        }
        for(int i=0;i<3;i++)for(int j=0;j<6;j++){
            float x=-.553f+i*.527f,y=.17f+j*.212f;
            float slide=i==2&&j==4?.129f:i==0&&j==2?.048f:.006f*Mathf.Abs(Mathf.Cos(13*i+j));
            int first=parent.childCount;
            Bevel(Box(x,y,2.852f,.51f,.201f,.13f,(i+j)%3==0?"46524a":"38433e",44));
            Bevel(Box(x,y,2.776f,.211f,.078f,.025f,brass,Metal));
            Ticket(110+i+j*3,x,y,2.763f);
            for(int side=-1;side<=1;side+=2){
                float end=x+side*.158f;
                Rod(new(end,y,2.788f),new(end,y,2.75f),.018f,brass);
                Rod(new(end,y,2.751f),new(end,y-.047f,2.721f),.009f,brass);
            }
            Rod(new(x-.16f,y-.047f,2.721f),new(x+.16f,y-.047f,2.721f),.012f,brass);
            if(slide>.02f){
                Box(x,y-.07f,2.92f,.468f,.01f,.26f,oak,2);
                for(int s=-1;s<=1;s+=2)Box(x+s*.233f,y,2.92f,.012f,.177f,.26f,oak,2);
                for(int k=0;k<8;k++)Box(x,y,2.84f+.012f*k,.404f,.165f+.02f*Mathf.Sin(k),.01f,k%2==0?paper:"857563",57);
            }
            for(int part=first;part<parent.childCount;part++)parent.GetChild(part).position-=Vector3.forward*slide;
        }
        // Skirting, ventilator and exposed conduit.
        for(int s=-1;s<=1;s+=2){
            Box(s*3.89f,.092f,0,.079f,.184f,6,oak,2);
            Box(s*3.923f,2.965f,0,.15f,.118f,6,"534335",2);
            if(s>0)Box(s*3.94f,1.93f,5,.075f,1.47f,3.8f,"afa28b",4);
        }
        for(int i=0;i<7;i++)Box(2.93f,2.57f+.052f*i,2.896f,1.11f,.039f,.069f,iron,Metal).transform.Rotate(-31,0,0);
        Cord(new(-3.96f,2.83f,2.52f),new(-2,3.044f,.19f),.348f);
        Cord(new(3.91f,2.785f,2.732f),new(1.47f,2.84f,2.86f),.18f);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<2;j++)Rod(new(s*.61f,.76f+j*1.14f,-2.858f),new(s*3.93f,.76f+j*1.14f,-2.858f),.022f,iron);
        }
        SmallParts();
        NightShop();
    }
}
