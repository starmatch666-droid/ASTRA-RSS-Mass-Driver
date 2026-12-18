using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using AstraMD;
public class AstraLauncher:PartModule{
 [KSPField]public int size=20;
 [KSPField(isPersistant=true,guiActive=true,guiActiveEditor=true,guiName="发射仰角 °"),UI_FloatRange(minValue=5,maxValue=90,stepIncrement=1)]public float elevation=30;
 [KSPField(isPersistant=true,guiActive=true,guiActiveEditor=true,guiName="方位"),UI_ChooseOption(options=new[]{"自动向北","自动向南","手动"})]public string direction="自动向北";
 [KSPField(isPersistant=true,guiActive=true,guiActiveEditor=true,guiName="手动方位 °"),UI_FloatRange(minValue=0,maxValue=359,stepIncrement=1)]public float azimuth=90;
 [KSPField(guiActive=true,guiActiveEditor=true,guiName="轨长")]public string lengthInfo;
 [KSPField(isPersistant=true)]public float span,yaw,tilt;
 [KSPField(isPersistant=true)]public bool fired;
 public float S{get{return size==20?1f:.7f;}}
 public Vector3 Pivot{get{return barrel.position;}}
 public Quaternion Attitude{get{return barrel.rotation;}}
 Transform deck,turret,barrel;
 Transform[] rods=new Transform[4];
 List<Mesh> meshes=new List<Mesh>();
 List<Material> mats=new List<Material>(),lights=new List<Material>();
 float next;
 ConfigurableJoint ground;
 bool ready;
 [KSPField(guiActive=true,guiName="地面锚定")] public string anchorStatus="等待落地";
 public bool Anchored {get{return ground!=null;}}
 void FixedUpdate(){
  if(!ready||!HighLogic.LoadedSceneIsFlight||!vessel||vessel.packed||part.packed||!part.rb||ground)return;
  if(!(vessel.Landed||vessel.situation==Vessel.Situations.PRELAUNCH)||vessel.srfSpeed>1||part.rb.isKinematic)return;
  // As with the stock clamp, only the stationary base owns a world joint.
  ground=part.gameObject.AddComponent<ConfigurableJoint>();
  ground.autoConfigureConnectedAnchor=false;
  ground.anchor=Vector3.zero;
  ground.connectedAnchor=part.transform.position;
  ground.xMotion=ground.yMotion=ground.zMotion=ConfigurableJointMotion.Locked;
  ground.angularXMotion=ground.angularYMotion=ground.angularZMotion=ConfigurableJointMotion.Locked;
  part.PermanentGroundContact=true;
  anchorStatus="已锚定";
  Debug.Log("[RSSMassDriver] AR-"+size+" ground anchor locked");
 }
 void Unanchor(){
  if(ground){Destroy(ground);ground=null;}
  if(part)part.PermanentGroundContact=false;
  anchorStatus="等待落地";
 }
 public void OnVesselPack(){Unanchor();}
 
 public override void OnStart(StartState state){
  base.OnStart(state);ready=true;
  if(HighLogic.LoadedSceneIsEditor||HighLogic.LoadedSceneIsFlight)Build(fired?span:Measure());
 }
 float Measure(){
  var f=part.parent?part.parent.FindModuleImplementing<ModuleProceduralFairing>():null;
  float h=0;
  if(f!=null&&f.xSections!=null)foreach(var q in f.xSections)h=Mathf.Max(h,q.h);
  return Mathf.Max(size*1.55f,Mathf.Ceil(h+6*S));
 }
 void Update(){
  if(!deck||fired||Time.unscaledTime<next)return;
  next=Time.unscaledTime+.6f;
  if(HighLogic.LoadedSceneIsEditor||(vessel&&vessel.Landed)){
   float h=Measure();if(Math.Abs(h-span)>.5)Build(h);
  }
 }
 Transform Node(Transform owner,string label){
  var t=new GameObject(label).transform;t.SetParent(owner,false);t.gameObject.layer=part.gameObject.layer;return t;
 }
 Material Paint(int n){
  var m=new Material(Shader.Find("Standard")??Shader.Find("KSP/Diffuse")??Shader.Find("Diffuse"));
  m.color=new Color[]{new Color(.105f,.137f,.17f),new Color(.27f,.33f,.4f),new Color(.61f,.66f,.72f),new Color(1,.52f,.035f),new Color(.02f,.34f,.43f)}[n];
  if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",.32f);
  if(n==4)m.EnableKeyword("_EMISSION");
  mats.Add(m);return m;
 }
 void Build(float len){
  Clear();span=len;lengthInfo=len.ToString("F0")+" m";
  deck=Node(part.transform,"Foundation");turret=Node(deck,"Azimuth");barrel=Node(turret,"Elevation");barrel.localPosition=Vector3.up*20*S;
  var box=GameObject.CreatePrimitive(PrimitiveType.Cube);var tube=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
  box.SetActive(false);tube.SetActive(false);
  try{
   Mesh cube=box.GetComponent<MeshFilter>().sharedMesh,cyl=tube.GetComponent<MeshFilter>().sharedMesh;
   foreach(var batch in Shape.Layout(len,size==20).GroupBy(q=>q.group<3?q.group*10+q.mat:30+q.group)){
    var b=batch.First();var root=Node(b.group==0?deck:b.group==1?turret:barrel,"Frame "+batch.Key);
    Mesh mesh=new Mesh();
    var items=batch.Select(q=>new CombineInstance{mesh=q.round?cyl:cube,transform=Matrix4x4.TRS(new Vector3((float)q.x,(float)q.y,(float)q.z),Quaternion.Euler(0,(float)q.yaw,(float)q.roll),new Vector3((float)q.w,(float)q.h/(q.round?2:1),(float)q.d))}).ToArray();
    mesh.CombineMeshes(items,true,true);meshes.Add(mesh);
    root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
    var paint=Paint(b.mat);root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paint;
    if(b.mat==4&&b.group>=3)lights.Add(paint);
   }
   for(int n=0;n<4;n++){
    var t=rods[n]=Node(turret,"Hydraulic");t.gameObject.AddComponent<MeshFilter>().sharedMesh=cyl;
    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(n%2==0?0:2);
   }
   Pose(yaw,tilt,0);
  }finally{Destroy(box);Destroy(tube);}
 }
 public void Pose(float heading,float pitch,float power){
  yaw=heading;tilt=pitch;
  turret.localRotation=Quaternion.AngleAxis(yaw,Vector3.up);barrel.localRotation=Quaternion.AngleAxis(tilt,Vector3.right);
  for(int n=0;n<4;n++){
   float x=n<2?-11:11;
   var a=new Vector3(x,4,8)*S;
   var b=barrel.localPosition+barrel.localRotation*(new Vector3(x,14,10)*S);
   var delta=b-a;float d=(n%2==0?2.5f:1.5f)*S;
   Vector3 mid=a+delta.normalized*Mathf.Min(11*S,.7f*delta.magnitude);
   if(n%2==0)b=mid;else a=mid;
   rods[n].localPosition=(a+b)/2;rods[n].localRotation=Quaternion.FromToRotation(Vector3.up,delta);
   rods[n].localScale=new Vector3(d,(b-a).magnitude/2,d);
  }
  for(int n=0;n<lights.Count;n++){
   float e=Mathf.Clamp01(power*(lights.Count+1)-n);
   lights[n].color=Color.Lerp(new Color(.02f,.26f,.36f),Color.cyan,e);
   if(lights[n].HasProperty("_EmissionColor"))lights[n].SetColor("_EmissionColor",Color.cyan*(.12f+e*2.6f));
  }
 }
 void Clear(){
  if(deck)Destroy(deck.gameObject);
  foreach(var m in meshes)Destroy(m);foreach(var m in mats)Destroy(m);
  meshes.Clear();mats.Clear();lights.Clear();
 }
 void OnDestroy(){if(ready)Unanchor();Clear();}
}


