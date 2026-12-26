using System.IO;
using UnityEditor;
using UnityEngine;
public static class NightBake {
    // All coordinates remain in Unity space, including in the offline BVH.
    [MenuItem("Darkroom/Export lighting geometry")]
    public static void Export(){
        var room=DarkroomPreview.Interior;
        if(!room)throw new System.Exception("Enable Live Preview first.");
        Directory.CreateDirectory("Builds");
        using var file=new BinaryWriter(File.Create("Builds/Room.bin"));
        foreach(var f in room.GetComponentsInChildren<MeshFilter>()){
            if(f.name=="Opaline"||f.name=="Rotor"||f.transform.parent.name=="Opaline"||f.transform.parent.name=="Rotor")continue;
            var r=f.GetComponent<MeshRenderer>();
            if(!r || !r.enabled || f.GetComponent<TextMesh>() || !f.sharedMesh)continue;
            var mesh=f.sharedMesh;
            var v=mesh.vertices;var t=mesh.triangles;
            file.Write(v.Length);file.Write(t.Length);
            var matrix=f.transform.localToWorldMatrix;
            foreach(var p in v){
                var q=matrix.MultiplyPoint3x4(p);
                file.Write(q.x);file.Write(q.y);file.Write(q.z);
            }
            foreach(var id in t)file.Write(id);
        }
    }
}
