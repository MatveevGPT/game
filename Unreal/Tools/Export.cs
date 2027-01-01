#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using System.Linq;

public abstract partial class DarkroomRuntime {
    public static void ExportSalon(){
        var room=new GameObject("Export").AddComponent<Darkroom>();
        room.BuildEditorInterior();
        room.WriteSalon();
    }
    void WriteSalon(){
        door.SetActive(true);
        person.SetActive(true);
        DressSalon();
        Physics.SyncTransforms();
        int Joint(Transform t)=>t.name switch {
            "Skull" or "Mandible" or "OpticL" or "OpticR"=>14,
            "ArmL" or "WristL"=>15,"ArmR" or "WristR"=>16,
            "LegL"=>17,"LegR"=>18,_=>11};
        int GroupId(Transform t) => t==targets[0][0]?7:t==sheet?9:
            t.IsChildOf(lever)?8:t.IsChildOf(shutter)?10:t.IsChildOf(cords)?19:t.IsChildOf(stork)?Joint(t):t.IsChildOf(doll)?12:
            t.IsChildOf(jamb)?13:t.IsChildOf(shelf.transform)?1:t.IsChildOf(door.transform)?2:
            t.IsChildOf(person.transform)?3:t.IsChildOf(targets[1][0].parent)?4:t.IsChildOf(sign.transform)?5:0;
        using var w=new BinaryWriter(File.Create(Path.Combine(Application.dataPath,"../Salon.bin")));
        void Vec(Vector3 v,float scale=100){w.Write(v.z*scale);w.Write(v.x*scale);w.Write(v.y*scale);}
        void Text(string s){var bytes=System.Text.Encoding.UTF8.GetBytes(s);w.Write(bytes.Length);w.Write(bytes);}
        void Tint(Color32 c){w.Write((int)c.r<<16|(int)c.g<<8|c.b);}
        w.Write(507);
        for(int i=0;i<6;i++) Vec(targets[i][0].position);
        foreach(var c in GetComponentsInChildren<Collider>().Where(c=>c.enabled)){
            w.Write(1);w.Write(GroupId(c.transform));Vec(c.bounds.center);Vec(c.bounds.extents);
        }
        foreach(var l in GetComponentsInChildren<TextMesh>()){
            w.Write(2);w.Write(GroupId(l.transform));Vec(l.transform.position);
            w.Write(l.transform.eulerAngles.y+180);w.Write(l.characterSize*760);
            Tint(l.color);Text(l.text);
        }
        foreach(var f in GetComponentsInChildren<MeshFilter>()){
            var r=f.GetComponent<MeshRenderer>();
            if(!r||!r.enabled||!f.sharedMesh)continue;
            var m=f.sharedMesh;
            var mat=f.transform.localToWorldMatrix;
            var normal=mat.inverse.transpose;
            var v=m.vertices;var n=m.normals;var uv=m.uv;
            var surface=r.sharedMaterial;
            int kind=Mathf.RoundToInt(surface.GetFloat("_Kind"));
            w.Write(3);w.Write(GroupId(f.transform));w.Write(v.Length);
            for(int i=0;i<v.Length;i++){
                var p=mat.MultiplyPoint3x4(v[i]);
                var dir=normal.MultiplyVector(n[i]).normalized;
                Vec(p);Vec(dir,1);
                bool side=Mathf.Abs(dir.x)>.6f;
                Vector2 st=Mathf.Abs(dir.y)>.6f?new(p.x,p.z):side?new(p.z,p.y):new(p.x,p.y);
                if(kind>=20 && kind<=32){
                    Vector2 q=new(side?Mathf.Sign(dir.x)*v[i].z:v[i].x,v[i].y);
                    st=kind<30?new Vector2(.5f,0)+(new Vector2((kind-20)%3,2-(kind-20)/3)+Vector2.one*.5f+q*.92f)/6:
                        new Vector2(kind==31?.5f:0,kind==32?0:.5f)+(Vector2.one*.5f+q*.99f)*.5f;
                }else if((surface.GetFloat("_Mapped")==2||kind==46||kind==60||kind==61)&&uv.Length==v.Length)st=uv[i];
                else if(kind==5)st=Vector2.zero;
                else if(kind==2)st=new Vector2(st.y,st.x)*.64f;
                else st*=kind==1?.285f:kind==48?1.8f:kind==45?.32f:.56f;
                w.Write(st.x);w.Write(1-st.y);
            }
            w.Write(m.subMeshCount);
            for(int s=0;s<m.subMeshCount;s++){
                var a=r.sharedMaterials[Mathf.Min(s,r.sharedMaterials.Length-1)];
                Color32 col=a&&a.HasProperty("_Tint")?a.GetColor("_Tint"):Color.gray;
                Tint(col);
                w.Write(Mathf.RoundToInt(a.GetFloat("_Kind")));
                var map=a.GetTexture("_Base");
                Text(kind==60?"PosterSheet":kind==61?"Bindings":map && map.name!="Street" && UnityEditor.EditorUtility.IsPersistent(map)?map.name:"");
                var tri=m.GetTriangles(s);
                w.Write(tri.Length);
                if(mat.determinant<0)System.Array.Reverse(tri);
                foreach(var j in tri)w.Write(j);
            }
        }
        w.Write(0);
    }
}
#endif
