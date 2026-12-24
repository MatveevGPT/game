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
    void Lamp(float x,float y,float z){
        var p=new Vector3(x,y,z);
        Turn(p,enamel,Metal,0,0,.15f,0,.155f,.018f,.14f,.038f,.06f,.06f,0,.062f);
        var elbow=p+new Vector3(-.2f,.45f,.04f);
        var top=p+new Vector3(.16f,.74f,0);
        for(int i=-1;i<=1;i+=2){
            var off=Vector3.forward*.025f*i;
            Rod(p+off,elbow+off,.01f,brass);Rod(elbow+off,top+off,.01f,brass);
        }
        Rod(elbow-Vector3.forward*.055f,elbow+Vector3.forward*.055f,.036f,enamel);
        Cord(elbow,top,.09f);
        Turn(top,enamel,Metal,.167f,-.163f,.174f,-.16f,.174f,-.147f,.105f,-.055f,.084f,-.016f,.05f,0,.046f,.06f,0,.06f).Rotate(0,0,26);
        Turn(top,"ffca73",8,0,-.158f,.169f,-.158f,.17f,-.151f,0,-.15f).Rotate(0,0,26);
        Box(top.x+.069f,top.y-.15f,z,.105f,.126f,.105f,"ffe4ac",9,false,PrimitiveType.Sphere);
    }
    void CameraProp(float x,float y,float z){
        Box(x,y+.105f,z,.347f,.19f,.15f,iron,Vinyl);
        for(int i=0;i<2;i++)Box(x,y+.018f+i*.183f,z,.35f,.036f,.16f,"bab6a3",Metal);
        Box(x,y+.226f,z,.14f,.067f,.149f,iron,Metal);
        Label("СМЕНА",x,y+.226f,z-.076f,.029f,ivory);
        for(int i=-1;i<=1;i+=2)Rod(new(x+i*.126f,y+.21f,z),new(x+i*.126f,y+.244f,z),.032f,iron);
        Turn(new(x,y+.11f,z-.075f),iron,Metal,.10f,0,.1f,.03f,.085f,.035f,.09f,.074f,.085f,.126f,.067f,.129f,.06f,.11f,0,.11f).Rotate(-90,0,0);
        for(int i=0;i<4;i++)Rod(new(x,y+.11f,z-.12f-i*.013f),new(x,y+.11f,z-.123f-i*.013f),.091f,i==0?brass:coal);
        Box(x,y+.11f,z-.186f,.122f,.122f,.023f,"273d49",Glass,false,PrimitiveType.Sphere);
        Box(x-.121f,y+.143f,z-.081f,.024f,.024f,.02f,"bd3527",Metal,false,PrimitiveType.Sphere);
    }
    void Fittings(){
        Group("Салон • фототехника");
        Lamp(-2.87f,.962f,.17f);
        CameraProp(-2.14f,.963f,.02f);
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
        // Upholstered bench, stitched rolls and brass feet.
        Box(3.54f,.25f,-.35f,.7f,.18f,2.95f,iron,Metal);
        for(int i=0;i<3;i++){
            float z=-1.31f+i*.96f;
            Box(3.52f,.42f,z,.78f,.164f,.93f,"874735",Vinyl);
            Rod(new(3.146f,.422f,z-.46f),new(3.146f,.422f,z+.46f),.081f,"874735",Vinyl);
            Box(3.804f,.776f,z,.17f,.58f,.928f,"713829",Vinyl).transform.Rotate(0,0,-8);
            Rod(new(3.848f,1.052f,z-.464f),new(3.848f,1.052f,z+.464f),.079f,"713829",Vinyl);
            for(int j=-1;j<=1;j++){
                Box(3.716f,.775f,z+.26f*j,.03f,.043f,.043f,"462016",Metal,false,PrimitiveType.Sphere);
            }
            Rod(new(3.083f,.49f,z-.46f),new(3.083f,.49f,z+.46f),.004f,"c89468");
        }
        for(int i=0;i<4;i++){
            float z=-1.78f+i*.956f;
            Rod(new(3.22f,0,z),new(3.29f,.33f,z),.027f,brass);
            Rod(new(3.73f,0,z),new(3.75f,.33f,z),.027f,brass);
            Rod(new(3.14f,.34f,z),new(3.14f,.667f,z),.022f,brass);
            Rod(new(3.14f,.667f,z),new(3.746f,.667f,z),.026f,brass);
        }
        for(int s=-1;s<=1;s+=2){
            Rod(new(3.55f,1.462f,2.71f*s),new(3.55f,2.27f,2.71f*s),.026f,iron);
            Rod(new(3.55f,2.24f,2.71f*s),new(3.99f,2.24f,2.71f*s),.026f,iron);
            Turn(new(3.55f,1.87f,2.71f*s),"ffbc73",6,0,-.17f,.12f,-.17f,.076f,.19f,0,.19f);
        }
        // Wall clock and a bank of numbered order drawers.
        Rod(new(.003f,2.017f,2.916f),new(.003f,2.017f,2.825f),.312f,iron);
        Rod(new(.003f,2.017f,2.825f),new(.003f,2.017f,2.816f),.275f,ivory,0);
        for(int i=0;i<12;i++){
            float a=i*Mathf.PI/6;var dir=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
            var c=new Vector3(.003f,2.017f,2.808f);
            Rod(c+dir*.214f,c+dir*.253f,.008f,iron);
        }
        Rod(new(.003f,2.017f,2.796f),new(-.061f,2.163f,2.796f),.012f,coal);
        Rod(new(.003f,2.017f,2.79f),new(-.193f,2.069f,2.79f),.008f,"a31919");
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
        Group("Витрина • аспидистра");
        var rng=new System.Random(33);
        foreach(var p in new[]{new Vector3(3.52f,0,1.99f),new Vector3(-3.48f,0,-2.23f)}){
            Box(p.x,.265f,p.z,.47f,.265f,.47f,coal,0,true,PrimitiveType.Cylinder).GetComponent<Renderer>().enabled=false;
            Turn(p,"a05132",0,0,0,.186f,0,.26f,.472f,.282f,.475f,.282f,.555f,.245f,.555f,.239f,.521f,0,.52f);
            for(int j=0;j<26;j++){
                float a=j*2.39f, h=.32f+(float)rng.NextDouble()*.76f;
                Vector3 dir=new(Mathf.Sin(a),0,Mathf.Cos(a));
                var mid=p+Vector3.up*(.52f+h*.62f)+dir*.152f;
                Rod(p+Vector3.up*.51f,mid,.006f,"47522a",0);
                var axis=dir*(1.22f-h)+Vector3.up*(h-.52f);
                var leaf=mid+axis.normalized*.155f;
                Box(leaf.x,leaf.y,leaf.z,.119f,.024f,.493f,j%2==0?"486335":"263e29",Vinyl,false,PrimitiveType.Sphere).transform.rotation=Quaternion.LookRotation(axis);
            }
        }
        SmallParts();
    }
    void Stranger(){
        // A coat suspended too high above the floor, asymmetric sleeves and fingers.
        Turn(Vector3.zero,"16151c",5,0,.39f,.35f,.392f,.336f,.54f,.25f,1.13f,
            .304f,1.39f,.357f,1.474f,.286f,1.533f,.105f,1.598f,.089f,1.72f,0,1.72f).localScale=new(1,1,.62f);
        for(int s=-1;s<=1;s+=2){
            var shoulder=new Vector3(s*.272f,1.425f,0);
            var elbow=new Vector3(s*.365f,1.015f,.04f);
            var hand=new Vector3(s*.381f,.506f+s*.057f,-.106f);
            Rod(shoulder,elbow,.088f,"121117",5);
            Box(shoulder.x,1.425f,0,.19f,.196f,.18f,"131218",5,false,PrimitiveType.Sphere);
            Rod(elbow,hand,.062f,"0f0d14",5);
            Box(hand.x,hand.y-.066f,hand.z,.072f,.192f,.091f,"443735",5,false,PrimitiveType.Sphere);
            for(int j=0;j<4;j++){
                var p=hand+new Vector3(0,-.116f,j*.018f-.027f);
                Rod(p,p+new Vector3(-s*.026f,-.129f+j*.012f,-.037f),.007f,"675046",5);
            }
            Rod(new(s*.119f,.04f,0),new(s*.112f,.62f,0),.087f,"0d0a11",5);
            Box(s*.12f,.064f,-.051f,.183f,.135f,.32f,coal,5,false,PrimitiveType.Sphere);
            Box(s*.111f,1.443f,-.166f,.094f,.346f,.028f,"262129",5,false,PrimitiveType.Sphere).transform.Rotate(0,0,-s*27);
        }
        var face=Box(.045f,1.788f,-.099f,.324f,.475f,.314f,"cabba3",15,false,PrimitiveType.Sphere);
        face.transform.localRotation=Quaternion.Euler(7,0,-13);
    }
}
