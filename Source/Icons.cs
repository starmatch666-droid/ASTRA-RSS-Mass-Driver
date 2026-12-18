using System;
using UnityEngine;
using System.Linq;
using AstraMD;

[KSPAddon(KSPAddon.Startup.MainMenu,false)]
public class AstraIcons : MonoBehaviour {
 void Start(){
  foreach(var ap in PartLoader.LoadedPartsList){
   if(ap.name!="AstraRail20"&&ap.name!="AstraRail10")continue;
   try{Install(ap,ap.name=="AstraRail20");}
   catch(Exception e){Debug.LogError("[RSSMassDriver] icon "+ap.name+" "+e);}
  }
 }
 void Install(AvailablePart ap,bool large){
  var icon=ap.iconPrefab;
  if(!icon||icon.transform.Find("AstraIcon"))return;
  var shader=Shader.Find("KSP/ScreenSpaceMask");
  if(!shader)return;
  var old=icon.GetComponentsInChildren<Renderer>(true);
  var root=new GameObject("AstraIcon");root.transform.SetParent(icon.transform,false);
  var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);var cylinder=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
  cube.SetActive(false);cylinder.SetActive(false);
  try{
   var box=cube.GetComponent<MeshFilter>().sharedMesh;var tube=cylinder.GetComponent<MeshFilter>().sharedMesh;
   float s=large?1:.7f;
   var pitch=Matrix4x4.TRS(Vector3.up*20*s,Quaternion.Euler(32,0,0),Vector3.one);
   var colors=new[]{new Color(.27f,.32f,.4f),new Color(.52f,.59f,.68f),new Color(.82f,.87f,.95f),new Color(1,.63f,.1f),Color.cyan};
   Bounds bounds=new Bounds(Vector3.zero,Vector3.zero);
   foreach(var batch in Shape.Layout(36*s,large).GroupBy(p=>p.mat)){
    var go=new GameObject("AR "+batch.Key);go.transform.SetParent(root.transform,false);go.layer=old.Length==0?icon.layer:old[0].gameObject.layer;
    var mesh=new Mesh();
    mesh.CombineMeshes(batch.Select(p=>new CombineInstance{
     mesh=p.round?tube:box,
     transform=(p.group>=2?pitch:Matrix4x4.identity)*Matrix4x4.TRS(new Vector3((float)p.x,(float)p.y,(float)p.z),Quaternion.Euler(0,(float)p.yaw,(float)p.roll),new Vector3((float)p.w,(float)p.h/(p.round?2:1),(float)p.d))
    }).ToArray(),true,true);
    go.AddComponent<MeshFilter>().sharedMesh=mesh;bounds.Encapsulate(mesh.bounds);
    var m=new Material(shader);
    if(m.HasProperty("_Color"))m.color=colors[batch.Key];
    if(m.HasProperty("_MainTex"))m.mainTexture=Texture2D.whiteTexture;
    foreach(var property in new[]{"_Multiplier","_MaxX","_MaxY"})if(m.HasProperty(property))m.SetFloat(property,1);
    foreach(var property in new[]{"_MinX","_MinY"})if(m.HasProperty(property))m.SetFloat(property,0);
    go.AddComponent<MeshRenderer>().sharedMaterial=m;
   }
   float scale=.95f/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
   root.transform.localScale=Vector3.one*scale;root.transform.localPosition=-bounds.center*scale;
   foreach(var r in old)r.enabled=false;
   Debug.Log("[RSSMassDriver] icon ready "+ap.name);
  }catch{Destroy(root);throw;}finally{Destroy(cube);Destroy(cylinder);}
 }
}
