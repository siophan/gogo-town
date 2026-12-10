using Core.Map;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapQuadMeshCodex {
  [Restores("Core.Map.MapIconRTRenderer","CreateQuadMesh")]
  public static Mesh Create(){
   var mesh=new Mesh{name="MapIconQuad"};
   mesh.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
   mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
   // Exact metadata InitializeArray bytes, not inferred winding.
   mesh.triangles=new[]{0,1,2,0,2,3};
   mesh.bounds=new Bounds(Vector3.zero,Vector3.one);
   mesh.UploadMeshData(false);return mesh;
  }
 }
}
