using UnityEngine;
using System.Collections.Generic;

public abstract partial class DarkroomRuntime {
    Transform spine, head;
    readonly Transform[] hips=new Transform[2], knees=new Transform[2], shoulders=new Transform[2], elbows=new Transform[2];

    Transform Joint(Transform root,string title,float x,float y,float z){
        var t=new GameObject(title).transform;
        t.SetParent(root,false);t.localPosition=new(x,y,z);return t;
    }

    // Cross sections in metres, ordered from bottom to top. Face points along local -Z.
    Transform Form(Transform root,string name,string colour,int kind,params (float y,float width,float depth,float centre)[] rings){
        const int steps=24;
        var vertices=new List<Vector3>();var indices=new List<int>();
        for(int i=0;i<rings.Length;i++){
            var row=rings[i];
            for(int j=0;j<steps;j++){
                float a=j*Mathf.PI*2/steps;
                float fold=kind==46?1+.045f*Mathf.Sin(7*a+row.y*2)+.031f*Mathf.Cos(9*a-row.y):1;
                vertices.Add(new(row.width*Mathf.Sin(a)*fold,row.y,row.centre-row.depth*Mathf.Cos(a)*fold));
                if(i==0)continue;
                int v=i*steps+j,w=i*steps+(j+1)%steps;
                indices.AddRange(new[]{v-steps,v,w,w,w-steps,v-steps});
            }
        }
        int last=vertices.Count-steps;
        for(int j=1;j<steps-1;j++)indices.AddRange(new[]{0,j,j+1,last,last+j+1,last+j});
        var mesh=new Mesh{name=name};customMeshes.Add(mesh);
        mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        var t=Joint(root,name,0,0,0);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Finish(colour,kind);
        return t;
    }
    void DressVisitor(){
        var root=person.transform;
        const string wool="342e2c",hair="211c1a",skin="aa9279";
        spine=Joint(root,"Спина",0,.89f,0);
        Form(spine,"Шинель",wool,46,(-.27f,.242f,.176f,.055f),(-.08f,.212f,.16f,.03f),(.13f,.181f,.139f,0),(.38f,.203f,.157f,-.015f),(.53f,.246f,.125f,-.049f),(.59f,.194f,.118f,-.065f),(.655f,.076f,.08f,-.09f));
        Form(spine,"Ворот","504439",46,(.5f,.154f,.145f,-.067f),(.64f,.124f,.128f,-.085f),(.694f,.133f,.117f,-.085f));
        head=Joint(spine,"Голова",0,.653f,-.136f);
        Form(head,"Лицо",skin,48,(-.04f,.035f,.055f,-.045f),(-.011f,.069f,.086f,-.025f),(.061f,.09f,.101f,-.012f),(.092f,.094f,.092f,-.008f),(.122f,.098f,.108f,-.003f),(.185f,.09f,.099f,.004f),(.219f,.036f,.061f,0));
        Form(head,"Переносица","99846e",48,(.037f,.014f,.009f,-.108f),(.048f,.019f,.019f,-.117f),(.112f,.008f,.009f,-.099f));
        Form(head,"Волосы",hair,47,(-.078f,.074f,.064f,.078f),(.008f,.108f,.091f,.059f),(.118f,.116f,.12f,.023f),(.153f,.117f,.136f,.012f),(.204f,.093f,.111f,.012f),(.238f,.039f,.059f,.008f),(.24f,.004f,.007f,0));
        parent=head;
        Box(0,.008f,-.111f,.057f,.005f,.006f,"372124",47,false,PrimitiveType.Sphere);
        for(int i=0;i<2;i++){
            int s=i*2-1;
            Box(.041f*s,.088f,-.094f,.061f,.035f,.023f,"241a1a",47,false,PrimitiveType.Sphere).transform.Rotate(0,-s*18,6*s);
            Box(.037f*s,.089f,-.106f,.007f,.005f,.004f,"d5c9ad",48,false,PrimitiveType.Sphere);
            for(int j=0;j<5;j++){
                var lockT=Form(head,"Прядь",hair,47,(-.09f+.047f*j,.002f,.003f,-.021f),(.085f+.013f*j,.013f,.024f,0),(.173f,.017f,.037f,.024f));
                lockT.localPosition=new(s*(.099f-.006f*j),.008f*j,-.045f-j*.014f);
                lockT.localRotation=Quaternion.Euler(0,0,s*7);
            }
            hips[i]=Joint(root,"Бедро",s*.096f,.89f,0);
            Form(hips[i],"Брюки","272528",46,(-.47f,.069f,.071f,-.014f),(-.28f,.083f,.102f,0),(0,.094f,.116f,0));
            knees[i]=Joint(hips[i],"Колено",0,-.434f,0);
            Form(knees[i],"Голень","272528",46,(-.39f,.075f,.072f,0),(-.19f,.069f,.082f,.017f),(.018f,.072f,.076f,-.01f));
            Form(knees[i],"Ботинок","171518",47,(-.455f,.078f,.145f,-.063f),(-.4f,.078f,.142f,-.064f),(-.33f,.068f,.081f,0));
            shoulders[i]=Joint(spine,"Плечо",s*.213f,.49f,-.037f);
            Form(shoulders[i],"Рукав",wool,46,(-.34f,.064f,.073f,0),(-.12f,.078f,.09f,.015f),(.025f,.077f,.084f,0),(.08f,.025f,.039f,0));
            elbows[i]=Joint(shoulders[i],"Локоть",0,-.309f,0);
            Form(elbows[i],"Манжета",wool,46,(-.336f,.059f,.063f,0),(-.28f,.065f,.061f,0),(.03f,.065f,.069f,0));
            Form(elbows[i],"Кисть","89725f",48,(-.437f,.024f,.043f,0),(-.39f,.031f,.056f,0),(-.32f,.026f,.036f,0));
            for(int j=0;j<4;j++){
                parent=elbows[i];
                Box(0,-.461f+.006f*j,-.036f+j*.022f,.017f,.116f,.019f,"806853",48,false,PrimitiveType.Capsule);
            }
        }
        parent=root;
        Pose(0,0,0);
    }
    void Pose(float lean,float stride,float glance){
        spine.localRotation=Quaternion.Euler(-8-Mathf.Abs(stride)*11,0,-lean);
        head.localRotation=Quaternion.Euler(15,glance,7+lean*.52f);
        for(int i=0;i<2;i++){
            float side=2*i-1, swing=side*stride;
            hips[i].localRotation=Quaternion.Euler(32*swing,0,side*3);
            knees[i].localRotation=Quaternion.Euler(-6-38*Mathf.Max(0,-swing),0,0);
            shoulders[i].localRotation=Quaternion.Euler(2-37*swing,0,side*7);
            elbows[i].localRotation=Quaternion.Euler(9+Mathf.Abs(stride)*43,0,0);
        }
    }
}
