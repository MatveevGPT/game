using System.Collections.Generic;
using UnityEngine;

public abstract partial class DarkroomRuntime {
    const string plaster="dfcfae", paint="c2b9a2";
    const int Porcelain=51, Nickel=52, Opal=53, Frost=54, Lacquer=55;

    // Mouldings run along the walls. Each section is given from bottom to top,
    // with relief measured inward from the plaster face.
    void Cornice(float x,int side,float from,float to,float height,params Vector2[] section){
        var points=new List<Vector3>();
        var triangles=new List<int>();
        foreach(var q in section){
            int i=points.Count;
            points.Add(new(x-side*q.x,height+q.y,from));
            points.Add(new(x-side*q.x,height+q.y,to));
            if(i<2)continue;
            if(side>0)triangles.AddRange(new[]{i-2,i-1,i,i,i-1,i+1});
            else triangles.AddRange(new[]{i-2,i,i-1,i,i+1,i-1});
        }
        Detail("Калёвка",points,triangles,paint,Lacquer);
    }

    Mesh Detail(string name,List<Vector3> points,List<int> indices,string color,int kind){
        var mesh=new Mesh{name=name};
        mesh.SetVertices(points);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        customMeshes.Add(mesh);
        var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(parent,false);
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterial=Finish(color,kind);
        return mesh;
    }

    // Deep rebate, stepped gilt slip, discoloured mat and a narrow shadow gap.
    void Frame(float wall,int side,float y,float z,float w,float h,int photo){
        float X(float depth)=>wall-side*depth;
        Box(X(.024f),y,z,.046f,h,w,"33221a",2);
        Box(X(.049f),y,z,.008f,h-.073f,w-.073f,"beae8e",12);
        Box(X(.055f),y+.009f,z,.004f,h-.155f,w-.146f,paper,photo);
        foreach(int s in new[]{-1,1}){
            void Rail(float inset,float depth,float width,string color,int kind){
                Box(X(depth),y+s*(h*.5f-inset),z,.016f,width,w-2*inset+width,color,kind);
                Box(X(depth),y,z+s*(w*.5f-inset),.016f,h-2*inset,width,color,kind);
            }
            Rail(.015f,.052f,.03f,"6a4330",2);
            Rail(.028f,.065f,.007f,brass,Metal);
            Rail(.039f,.059f,.014f,"422819",2);
            Rail(.048f,.055f,.005f,"c69e61",Metal);
        }
    }

    void Passage(){
        Group("Архив • гипс и дерево");
        // The last return ends at the original blind corner. Keep the route behind it open.
        foreach(int side in new[]{-1,1}){
            float x=-2+side*1.03f, end=side<0?8.91f:7.43f;
            float z=(3.08f+end)*.5f, span=end-3.08f;
            Box(x+side*.06f,1.55f,z,.12f,3.1f,span,plaster,13,true);
            Cornice(x,side,3.08f,end,0,new(.05f,0),new(.05f,.022f),new(.042f,.035f),
                new(.036f,.039f),new(.036f,.116f),new(.043f,.124f),new(.043f,.135f),
                new(.028f,.142f),new(.021f,.164f),new(.021f,.176f),new(0,.179f));
            Cornice(x,side,3.08f,end,2.77f,new(0,0),new(.031f,.005f),new(.037f,.014f),
                new(.037f,.029f),new(.025f,.034f),new(.042f,.066f),new(.058f,.082f),
                new(.086f,.09f),new(.086f,.108f),new(.115f,.114f),new(.119f,.13f),
                new(.119f,.146f),new(0,.152f));
            Box(x-side*.03f,1.4f,5.84f,.077f,2.8f,.126f,paint,Lacquer);
            Box(x-side*.052f,2.64f,5.84f,.136f,.15f,.205f,paint,Lacquer);
            Box(x-side*.049f,.12f,5.84f,.107f,.24f,.183f,paint,Lacquer);
            Box(-2+side*.703f,1.2f,3.059f,.097f,2.4f,.125f,paint,Lacquer);
            Box(-2+side*.651f,1.2f,3.117f,.018f,2.39f,.033f,"897453",Metal);
        }
        Box(-2,3,5.99f,2.06f,.18f,5.82f,"ab9e85",13);
        Box(-2,2.79f,5.84f,2.06f,.269f,.168f,paint,Lacquer);
        Box(-2,2.654f,5.84f,1.96f,.028f,.209f,paint,Lacquer);
        Box(-2,2.398f,3.057f,1.51f,.111f,.125f,paint,Lacquer);
        Box(-2,2.33f,3.117f,1.32f,.016f,.033f,"897453",Metal);
        Frame(-3.03f,-1,1.59f,3.88f,.51f,.64f,24);
        Frame(-3.03f,-1,1.56f,5.34f,.39f,.49f,27);
        Frame(-.97f,1,1.63f,4.52f,.68f,.84f,20);
        Frame(-.97f,1,1.51f,6.53f,.47f,.61f,22);
        // Recessed panel door on the left, with rounded brass knob.
        Box(-3.011f,1.13f,7.14f,.061f,2.26f,1.03f,"493328",2);
        foreach(int s in new[]{-1,1}){
            Box(-2.973f,1.155f,7.14f+s*.525f,.129f,2.31f,.092f,paint,Lacquer);
            Box(-2.915f,1.16f,7.14f+s*.49f,.029f,2.32f,.018f,paint,Lacquer);
            foreach(float y in new[]{.56f,1.65f}){
                Box(-2.972f,y,7.14f+s*.21f,.027f,.91f,.342f,"745136",2);
                Box(-2.951f,y,7.14f+s*.21f,.019f,.855f,.294f,"493328",2);
            }
        }
        Box(-2.97f,2.297f,7.14f,.14f,.105f,1.17f,paint,Lacquer);
        Box(-2.946f,1.01f,6.747f,.037f,.175f,.062f,brass,Metal);
        Rod(new(-2.934f,1.05f,6.747f),new(-2.865f,1.05f,6.747f),.017f,brass);
        Box(-2.851f,1.05f,6.747f,.075f,.079f,.079f,brass,Metal,false,PrimitiveType.Sphere);
        // Sconce and a caged pendant. The glass is excluded from the shadow bake.
        Rod(new(-3.024f,1.91f,4.66f),new(-2.974f,1.91f,4.66f),.104f,iron);
        Rod(new(-2.98f,1.91f,4.66f),new(-2.83f,1.91f,4.66f),.021f,brass);
        Turn(new(-2.83f,1.9f,4.66f),brass,Metal,0,0,.048f,0,.051f,.023f,.033f,.056f,.092f,.083f,.093f,.104f,0,.104f);
        Turn(new(-2.83f,2,4.66f),ivory,Opal,0,0,.067f,0,.086f,.038f,.088f,.211f,.073f,.253f,0,.26f);
        Rod(new(-1.78f,2.51f,7.91f),new(-1.78f,2.91f,7.91f),.009f,iron);
        Rod(new(-1.78f,2.867f,7.91f),new(-1.78f,2.909f,7.91f),.079f,brass);
        Turn(new(-1.78f,2.49f,7.91f),iron,Metal,0,-.076f,.144f,-.076f,.144f,-.058f,.041f,.017f,.039f,.078f,0,.078f);
        Turn(new(-1.78f,2.21f,7.91f),ivory,Opal,0,0,.035f,.023f,.051f,.06f,.045f,.187f,0,.22f);
        Rod(new(-1.78f,2.18f,7.91f),new(-1.78f,2.2f,7.91f),.11f,iron);
        for(int i=0;i<6;i++){
            Vector3 offset=new Vector3(Mathf.Sin(i*Mathf.PI/3),0,Mathf.Cos(i*Mathf.PI/3));
            Rod(new Vector3(-1.78f,2.19f,7.91f)+offset*.091f,new Vector3(-1.78f,2.42f,7.91f)+offset*.129f,.006f,brass);
            Rod(new Vector3(-2.83f,1.99f,4.66f)+offset*.09f,new Vector3(-2.83f,2.265f,4.66f)+offset*.09f,.005f,brass);
        }
        Rod(new(-2.83f,2.253f,4.66f),new(-2.83f,2.272f,4.66f),.098f,brass);
        // The sill is behind the visitor's path.
        Box(-2,1.57f,8.885f,.936f,1.8f,.042f,"627780",Frost);
        for(int j=-1;j<=1;j++){
            Box(-2+j*.469f,1.57f,8.83f,j==0?.034f:.099f,1.887f,.113f,"796854",2);
        }
        for(int j=0;j<=5;j++)
            Box(-2,.67f+j*.36f,8.834f,.97f,j==0||j==5?.084f:.027f,.082f,"716453",2);
        Box(-2,.61f,8.805f,1.143f,.084f,.206f,paint,Lacquer);
        Bottle(-2.83f,0,8.42f,"3c432c",1.17f);
        Bottle(-2.67f,0,8.55f,"432817",.91f);
        Bottle(-2.71f,0,8.27f,"362215",.68f);
        SmallParts();
    }

    // The lip, rolled edge and sloping bowl share a continuous rounded rectangular mesh.
    void Washbasin(){
        Group("Промывка • фарфор и никель");
        const float x=.794f,z=6.255f;
        var points=new List<Vector3>();var indices=new List<int>();
        const int steps=12, count=4*steps;
        void Loop(float w,float d,float radius,float y){
            int start=points.Count;
            for(int j=0;j<count;j++){
                int corner=j/steps;
                float a=(corner+(j%steps)/(steps-1f))*Mathf.PI*.5f;
                float dx=(corner==0||corner==3?1:-1)*(w-radius);
                float dz=(corner<2?1:-1)*(d-radius);
                points.Add(new(x+dx+radius*Mathf.Cos(a),y,z+dz+radius*Mathf.Sin(a)));
                if(start==0)continue;
                int v=start+j,k=start+(j+1)%count;
                indices.AddRange(new[]{v-count,v,k,k,k-count,v-count});
            }
        }
        Loop(.573f,.323f,.079f,.976f);
        Loop(.586f,.336f,.084f,1.016f);
        Loop(.586f,.336f,.084f,1.137f);
        Loop(.582f,.332f,.083f,1.154f);
        Loop(.57f,.32f,.082f,1.161f);
        Loop(.523f,.272f,.091f,1.161f);
        Loop(.51f,.259f,.09f,1.154f);
        Loop(.503f,.252f,.087f,1.139f);
        Loop(.485f,.234f,.09f,1.059f);
        Loop(.467f,.216f,.093f,1.039f);
        Loop(.441f,.19f,.095f,1.029f);
        Loop(.061f,.061f,.061f,1.016f);
        Detail("Раковина",points,indices,"f4e9cd",Porcelain);
        Rod(new(x,1.004f,z),new(x,1.019f,z),.063f,"9c947e",Nickel);
        Rod(new(x,1.019f,z),new(x,1.021f,z),.045f,iron);
        for(int i=0;i<7;i++){
            float a=i*Mathf.PI*2/7;
            var at=new Vector3(x+.03f*Mathf.Cos(a),1.021f,z+.03f*Mathf.Sin(a));
            Rod(at,at+Vector3.up*.001f,.008f,coal,0);
        }
        const string silver="bcb7a3";
        Rod(new(.59f,1.225f,6.52f),new(.998f,1.225f,6.52f),.024f,silver,Nickel);
        foreach(int s in new[]{-1,1}){
            float xx=x+s*.178f;
            Turn(new(xx,1.16f,6.52f),silver,Nickel,0,0,.05f,0,.051f,.012f,.032f,.024f,
                .029f,.087f,.035f,.09f,.033f,.105f,.017f,.119f,.016f,.153f,0,.153f);
            Rod(new(xx,1.303f,6.52f),new(xx+s*.129f,1.303f,6.52f),.018f,silver,Nickel);
            Rod(new(xx+s*.043f,1.303f,6.52f),new(xx+s*.133f,1.303f,6.52f),.025f,ivory,Porcelain);
            Rod(new(xx,1.286f,6.52f),new(xx,1.329f,6.52f),.033f,silver,Nickel);
            Rod(new(xx,1.329f,6.52f),new(xx,1.332f,6.52f),.019f,s<0?"9a3821":"325167",0);
        }
        Turn(new(x,1.16f,6.52f),silver,Nickel,0,0,.045f,0,.04f,.019f,.029f,.032f,.04f,.085f,.024f,.121f,0,.121f);
        points.Clear();indices.Clear();
        for(int i=-1;i<=36;i++){
            float a=Mathf.PI*Mathf.Max(i,0)/36;
            Vector3 p=new(x,(i<0?1.255f:1.293f)+.125f*Mathf.Sin(a),6.395f+.125f*Mathf.Cos(a));
            Vector3 normal=new(0,Mathf.Sin(a),Mathf.Cos(a));
            for(int j=0;j<24;j++){
                float b=Mathf.PI*j/12;
                int v=points.Count,k=j==23?v-23:v+1;
                points.Add(p+.021f*(Vector3.right*Mathf.Cos(b)+normal*Mathf.Sin(b)));
                if(i>=0)indices.AddRange(new[]{v-24,v,k,k,k-24,v-24});
            }
        }
        Detail("Излив",points,indices,silver,Nickel);
        Vector3 last=new(x,1.293f,6.27f);
        Rod(last,last-Vector3.up*.046f,.024f,silver,Nickel);
        Rod(last-Vector3.up*.046f,last-Vector3.up*.049f,.019f,iron);
        for(int i=0;i<3;i++)
            Rod(last-Vector3.up*(.024f+i*.007f),last-Vector3.up*(.027f+i*.007f),.025f,silver,Nickel);
        SmallParts();
    }

    // Skin the apron over the existing articulated coat. Leave the sides of
    // the bib open so the mechanical elbows can swing clear of its straps.
    void Apron(Transform model){
        var saved=parent;
        parent=model;
        var vertices=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
        const int rows=76,cols=80;
        for(int i=0;i<=rows;i++){
            float t=i/(float)rows;
            float width=Mathf.Lerp(.302f,.232f,Mathf.Clamp01(t*1.72f));
            float depth=Mathf.Lerp(.287f,.213f,Mathf.Clamp01(t*1.72f));
            float bib=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.615f)*9));
            for(int j=0;j<=cols;j++){
                float u=2*j/(float)cols-1;
                float a=u*Mathf.Lerp(2.42f,.73f,bib);
                float hem=Mathf.Pow(1-t,4);
                float fold=Mathf.Sin(a*13+t*3+.4f*Mathf.Sin(a*6+t*7));
                float crease=Mathf.Cos(a*23-t*3+Mathf.Sin(t*13));
                float drape=(.008f+.023f*hem)*(fold+.49f*crease);
                float y=.295f+t*1.137f+hem*(.068f*u+.022f*crease+.032f*Mathf.Sin(a*5));
                float strap=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.87f)*8));
                float x=(width+drape)*Mathf.Sin(a);
                float z=(depth+drape)*Mathf.Cos(a)+bib*.036f-strap*.019f;
                int v=vertices.Count;
                vertices.Add(new(x,y,z));uv.Add(new(j/(float)cols,t));
                if(i==0||j==0)continue;
                int b=v-cols-1;
                indices.AddRange(new[]{b-1,b,v,v,v-1,b-1});
            }
        }
        var mesh=Detail("Прорезиненный фартук",vertices,indices,"88785c",56);
        mesh.SetUVs(0,uv);
        foreach(int s in new[]{-1,1}){
            Rod(new(s*.123f,1.426f,.181f),new(s*.167f,1.568f,.085f),.019f,"493421",12);
            Rod(new(s*.122f,1.404f,.184f),new(s*.122f,1.404f,.218f),.012f,brass);
        }
        parent=saved;
    }
}
