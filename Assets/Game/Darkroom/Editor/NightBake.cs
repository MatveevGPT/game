using System.IO;
using UnityEditor;
using UnityEngine;
public static class NightBake {
    // All coordinates remain in Unity space, including in the offline BVH.
    // Approximate diffuse albedo of each surface for the first indirect bounce.
    static Color Reflectance(Material mat){
        if(!mat||!mat.HasProperty("_Kind"))return Color.gray;
        var tint=mat.GetColor("_Tint").linear;
        return (int)mat.GetFloat("_Kind") switch {
            1=>new(.19f,.15f,.12f), 2 or 46=>new(.24f,.128f,.067f),
            3=>new(.325f,.293f,.262f), 4=>new(.43f,.385f,.34f),
            13=>new(.52f,.505f,.48f), 10 or 47=>new(.14f,.104f,.069f),
            40 or 39=>new(.138f,.12f,.093f), 45=>new(.105f,.066f,.045f),
            >=20 and <=32=>new(.29f,.22f,.16f), _=>tint
        };
    }
    [MenuItem("Darkroom/Export lighting geometry")]
    public static void Export(){
        var room=DarkroomPreview.Interior;
        if(!room)throw new System.Exception("Enable Live Preview first.");
        Directory.CreateDirectory("Builds");
        using var file=new BinaryWriter(File.Create("Builds/Room.bin"));
        using var colors=new BinaryWriter(File.Create("Builds/Reflectance.bin"));
        foreach(var f in room.GetComponentsInChildren<MeshFilter>()){
            if(f.name=="Opaline"||f.name=="Rotor"||f.transform.parent.name=="Opaline"||f.transform.parent.name=="Rotor")continue;
            var r=f.GetComponent<MeshRenderer>();
            if(!r || !r.enabled || f.GetComponent<TextMesh>() || !f.sharedMesh)continue;
            if(r.sharedMaterial.HasProperty("_Kind") && r.sharedMaterial.GetFloat("_Kind")==53)continue;
            var mesh=f.sharedMesh;
            var v=mesh.vertices;var t=mesh.triangles;
            file.Write(v.Length);file.Write(t.Length);
            var matrix=f.transform.localToWorldMatrix;
            foreach(var p in v){
                var q=matrix.MultiplyPoint3x4(p);
                file.Write(q.x);file.Write(q.y);file.Write(q.z);
            }
            foreach(var id in t)file.Write(id);
            var mats=r.sharedMaterials;
            for(int i=0;i<mesh.subMeshCount;i++){
                var c=Reflectance(mats[Mathf.Min(mats.Length-1,i)]);
                colors.Write((int)mesh.GetIndexCount(i)/3);
                colors.Write(c.r);colors.Write(c.g);colors.Write(c.b);
            }
        }
    }
}
