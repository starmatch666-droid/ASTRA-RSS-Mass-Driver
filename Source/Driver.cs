using AstraMD;
using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine;
using MechJebLib.PVG;
using MechJebLib.Primitives;
public partial class RSSMassDriver:PartModule,IAirstreamShield {
 [KSPField(isPersistant=true,guiActive=true,guiActiveEditor=true,guiName="模式"),UI_ChooseOption(options=new[]{"自动","载人","无人","自定义"})]
 public string mode="自动";
 [KSPField(isPersistant=true,guiActive=true,guiActiveEditor=true,guiName="自定义 G"),UI_FloatRange(minValue=1.5f,maxValue=50,stepIncrement=0.5f)]
 public float customG=5;
 [KSPField(isPersistant=true,guiActive=true,guiActiveEditor=true,guiName="上升轨迹"),UI_ChooseOption(options=new[]{"混合爬升","SSTO 缓升","MJ PVG"})]
 public string profile="混合爬升";
 bool shallow,south,hybrid;
 float priorG;
 bool watching;
 double EffectiveG(){return mode=="自定义"?customG:mode=="载人"||(mode=="自动"&&vessel.GetCrewCount()>0)?5:20;}
 void WatchG(){
  if(!watching){watching=true;priorG=customG;}
  if(customG!=priorG){priorG=customG;mode="自定义";armed=cover=false;deadline=0;}
 }
 [KSPField(isPersistant=true,guiActive=true,guiActiveEditor=true,guiName="圆轨 km"),UI_FloatRange(minValue=10,maxValue=2000,stepIncrement=5)]
 public float altitude=300;
 [KSPField(isPersistant=true,guiActive=true,guiActiveEditor=true,guiName="倾角 °"),UI_FloatRange(minValue=0,maxValue=180,stepIncrement=0.1f)]
 public float inc=28.7f;
 [KSPField(guiActive=true,guiName="投射器")] public string status="待命";
 [KSPField(isPersistant=true)] public bool spent;
 AstraLauncher mount;
 Vector3d X,Y,Z,axis;
 double a,target,i,start,launchUT,replan;
 readonly HashSet<Rigidbody> unique=new HashSet<Rigidbody>();
 float yawGoal,pitchGoal;
 bool active,aiming,trimming,inBore,locked;
 double run,speed,nextReport;
 Quaternion facing;
 Vector3 muzzleVelocity;
 double exitTime;
 int handoffFrames,goodFrames;
 bool guarding;
 Vector3 SurfaceFrame(Vector3 world){
  var b=vessel.mainBody;
  return (Vector3)((b.inverseRotation?Vector3d.zero:b.getRFrmVel(world))-Krakensbane.GetFrameVelocity());
 }
 void Guard(double t,double dt,Vector3d up,double gravity){
  if(!mount||!mount.Anchored||!mount.vessel||mount.vessel.packed)throw new Exception("失去地面锚点");
  double net=Guidance.Axial(Vector3d.Dot(axis,up),gravity,a);
  Guidance.AdvanceAxis(ref run,ref speed,dt,net);
  Vector3 pivot=mount.Pivot+(Vector3)(axis*run);
  Vector3 frame=SurfaceFrame(pivot),expected=frame+(Vector3)(axis*speed);
  float maxPos=0,maxVel=0,minAx=float.PositiveInfinity;
  foreach(var kv in held){
   var rb=kv.Key;
   maxPos=Mathf.Max(maxPos,Vector3.Distance(rb.position,pivot+facing*kv.Value.pos));
   maxVel=Mathf.Max(maxVel,(rb.velocity-expected).magnitude);
   minAx=Mathf.Min(minAx,Vector3.Dot(rb.velocity-frame,(Vector3)axis));
  }
  bool fault=Guidance.CorrectHandoff(maxPos,maxVel,minAx);
  goodFrames=fault?0:goodFrames+1;
  if(handoffFrames++<12||fault&&handoffFrames%10==0)
   Debug.Log(string.Format("[RSSMassDriver] release frame={0} minAx={1:F2} expected={2:F2} posErr={3:F2} velErr={4:F2} correction={5}",handoffFrames,minAx,speed,maxPos,maxVel,fault));
  foreach(var kv in held){
   var rb=kv.Key;
   if(rb.isKinematic)rb.isKinematic=false;
   rb.rotation=facing*kv.Value.rot;rb.position=pivot+facing*kv.Value.pos;
   rb.angularVelocity=Vector3.zero;rb.velocity=expected;
  }
  if(t-exitTime>=1.25&&goodFrames>=8){
   guarding=false;
   Debug.Log("[RSSMassDriver] release verified "+goodFrames+" frames");
  }
  if(guarding&&(run>1400||(t-launchUT)*a>=990))throw new Exception("出膛交接持续异常");
 }
 void Capture(Quaternion q,Vector3 origin){
  facing=q;
  Quaternion inv=Quaternion.Inverse(q);
  foreach(var p in load){
   var rb=p.rb;
   if(!rb||held.ContainsKey(rb)||(mount&&rb==mount.part.rb))continue;
   if(rb.isKinematic)throw new Exception("载荷刚体尚未就绪");
   held.Add(rb,new PoseData{rot=inv*rb.rotation,pos=inv*(rb.position-origin)});
  }
  if(held.Count==0)throw new Exception("无载荷刚体");
 }
 void Track(double t,double dt,bool releasing){
  // Preserve mass-centre translation, rotate the captured assembly as one.
  Vector3d course=Vector3d.Lerp(vessel.srf_velocity,vessel.obt_velocity,Mathf.SmoothStep(0,1,Mathf.Clamp01((float)(vessel.srfSpeed-1000)/4000)));
  if(!releasing&&course.magnitude>1){
   Quaternion targetQ=Quaternion.FromToRotation(facing*Vector3.up,(Vector3)course.normalized)*facing;
   facing=Quaternion.RotateTowards(facing,targetQ,Mathf.Min((float)(32*dt),Quaternion.Angle(facing,targetQ)*(1-Mathf.Exp(-8*(float)dt))));
  }
  float fade=shallow?Mathf.Clamp01((float)((target-vessel.mainBody.Radius-vessel.altitude)/10000)):sol==null?1:Mathf.Clamp01((float)(sol.Tf-t)/6);
  float roll=spin*6*(float)dt*fade*Mathf.Clamp01((float)(t-launchUT-1.5)/3);
  facing=facing*Quaternion.AngleAxis(roll,Vector3.up);
  Vector3 anchor=Vector3.zero,vel=Vector3.zero;
  float sum=0;
  foreach(var kv in held){
   var rb=kv.Key;var p=kv.Value;
   if(!rb||rb.isKinematic)throw new Exception("载荷刚体状态变化");
   sum+=rb.mass;
   anchor+=rb.mass*(rb.worldCenterOfMass-facing*(p.pos+p.rot*rb.centerOfMass));
   vel+=rb.mass*rb.velocity;
  }
  if(!(sum>0))throw new Exception("载荷质量异常");
  anchor/=sum;vel/=sum;
  foreach(var kv in held){
   var rb=kv.Key;var p=kv.Value;
   rb.rotation=facing*p.rot;rb.position=anchor+facing*p.pos;
   rb.velocity=vel;rb.angularVelocity=Vector3.zero;
  }
  if(t>=nextReport){
   Debug.Log(string.Format("[RSSMassDriver] t={0:F2}s speed={1:F1} angle={2:F2} deg",t-launchUT,vessel.srfSpeed,Vector3.Angle(facing*Vector3.up,(Vector3)course)));
   nextReport=t+(t-launchUT<3?.25:5);
  }
 }
 Part[] load;
 Light glow;
 Solution sol;
 Dictionary<Rigidbody,PoseData> held=new Dictionary<Rigidbody,PoseData>();
 class PoseData{public Quaternion rot;public Vector3 pos;}
 public bool ClosedAndLocked(){return active;}
 public Part GetPart(){return part;}
 public Vessel GetVessel(){return vessel;}
 ModuleProceduralFairing Fair{get{return part.FindModuleImplementing<ModuleProceduralFairing>();}}
 bool Closed(){var f=Fair;return f!=null&&f.isCapped&&f.Panels.Count>0;}
 void Show(string msg){Debug.Log("[RSSMassDriver] "+msg);status=msg;ScreenMessages.PostScreenMessage(msg,5,ScreenMessageStyle.UPPER_CENTER);}
 V3 Local(Vector3d v){return new V3(Vector3d.Dot(v,X),Vector3d.Dot(v,Y),Vector3d.Dot(v,Z));}
 Vector3d World(V3 v){return X*v.x+Y*v.y+Z*v.z;}
 [KSPEvent(guiActive=true,guiName="启动质量投射")]
 public void Launch(){
  armed=cover=false;deadline=0;
  if(active)return;
  if(spent||!vessel.Landed||vessel!=FlightGlobals.ActiveVessel||TimeWarp.CurrentRate!=1||vessel.packed){Show("需要在地面以正常速度启动新底座");return;}
  if(!Closed()){Show("请先封闭整流罩");return;}
  var b=vessel.mainBody;
  double lat=Math.Abs(vessel.latitude);
  if(inc==28.5f&&lat>28.5&&lat<28.7)inc=28.7f;
  if(altitude*1000<=b.atmosphereDepth||Math.Min(inc,180-inc)<lat){Show("请提高轨道高度或选择发射纬度可达的倾角");return;}
  WatchG();a=9.80665*EffectiveG();shallow=profile!="MJ PVG";hybrid=profile=="混合爬升";
  target=b.Radius+altitude*1000;i=inc*Math.PI/180;
  var mounts=vessel.FindPartModulesImplementing<AstraLauncher>();
  mount=mounts.FirstOrDefault();
  var clamps=vessel.FindPartModulesImplementing<LaunchClamp>().ToArray();
  if(mount){
   if(mounts.Count!=1||mount.part.parent!=part||mount.part.children.Count!=0||mount.fired||clamps.Length!=0||
      !part.partInfo.name.Equals("RSSDriver"+mount.size)||part.FindAttachNode("bottom").attachedPart!=mount.part){
    Show("请把同口径发射架作为末件接到底座下方，移除其他支架");return;}
   if(Fair.xSections.Any(q=>q.r>mount.size*.5+2.51)){Show("罩体超出净空，请重新拉罩");return;}
   if(Vector3.Dot(mount.part.transform.up,(Vector3)vessel.up)<.998f||vessel.srfSpeed>1){Show("请竖直放置并等待发射台稳定");return;}
   if(!mount.Anchored){Show("等待 AR 发射架锚定地面");return;}
   south=mount.direction=="自动向南"||(mount.direction=="手动"&&mount.azimuth>90&&mount.azimuth<270);
   pitchGoal=90-mount.elevation;
   double east=Math.Cos(i)/Math.Cos(lat*Math.PI/180);
   double az=Math.Asin(Math.Min(1,Math.Max(-1,east)));
   if(mount.direction=="自动向南")az=Math.PI-az;
   if(mount.direction=="手动")az=mount.azimuth*Math.PI/180;
   var ray=mount.part.transform.InverseTransformDirection((Vector3)(vessel.north*Math.Cos(az)+vessel.east*Math.Sin(az)));
   yawGoal=Mathf.Atan2(ray.x,ray.z)*Mathf.Rad2Deg;
  }
  if(a*Math.Cos((mount?pitchGoal:0)*Math.PI/180)<b.GeeASL*9.80665*1.03){Show("初始垂直推力不足，请提高仰角或 G 值");return;}
  load=vessel.parts.Where(p=>!p.FindModuleImplementing<LaunchClamp>()&&!p.FindModuleImplementing<AstraLauncher>()).ToArray();
  active=true;spent=true;start=Planetarium.GetUniversalTime();
  try{
   InputLockManager.SetControlLock(ControlTypes.TIMEWARP,warpKey);
   foreach(var p in load)p.AddShield(this);
   if(mount){
    aiming=true;
    Capture(mount.Attitude,mount.Pivot);
    mount.part.decouple(0f);
    mount.fired=true;
    locked=true;foreach(var rb in held.Keys)rb.isKinematic=true;
    Show("支架转向，目标仰角 "+mount.elevation+"°");
   }else{
    foreach(var c in clamps)c.Release();
    Capture(part.transform.rotation,part.transform.position);axis=vessel.up;Fire(start);
   }
  }catch(Exception ex){Debug.LogException(ex);Stop("启动异常，请还原发射");}
 }
 void Free(){
  if(locked)foreach(var rb in held.Keys)if(rb){
   rb.isKinematic=false;rb.velocity=(vessel?SurfaceFrame(rb.position):Vector3.zero)+muzzleVelocity;rb.angularVelocity=Vector3.zero;
  }
  locked=false;inBore=false;aiming=false;
 }
 void Aim(double now){
  if(!mount||!mount.Anchored||!mount.vessel||mount.vessel==vessel||mount.vessel.packed){Stop("支架未分离，请还原发射");return;}
  float f=(float)(now-start);
  mount.Pose(yawGoal*Mathf.SmoothStep(0,1,f/2),pitchGoal*Mathf.SmoothStep(0,1,(f-2)/4),Mathf.Clamp01((f-6)/2));
  Quaternion q=mount.Attitude;var pivot=mount.Pivot;
  foreach(var pair in held){
   var rb=pair.Key;var pose=pair.Value;
   if(!rb.isKinematic)rb.isKinematic=true;
   rb.rotation=q*pose.rot;rb.position=pivot+q*pose.pos;
  }
  status=f<2?"底盘转向":f<6?"炮身倾转 "+(90-mount.tilt).ToString("F0")+"°":"电磁轨充能";
  if(f<8.25f)return;
  axis=q*Vector3.up;
  if(Math.Abs(Vector3d.Dot(axis,vessel.up)-Math.Cos(pitchGoal*Math.PI/180))>.03){Stop("仰角异常，请还原发射");return;}
  facing=q;aiming=false;inBore=true;Fire(now);
 }
 bool Advance(double dt,Vector3d up,double gravity){
  if(!mount||!mount.Anchored||!mount.vessel||mount.vessel.packed){Stop("支架状态异常，请还原发射");return false;}
  var q=mount.Attitude;axis=q*Vector3.up;facing=q;
  double net=Guidance.Axial(Vector3d.Dot(axis,up),gravity,a);
  if(!(net>0)){Stop("导轨加速度不足");return false;}
  Guidance.AdvanceAxis(ref run,ref speed,dt,net);
  muzzleVelocity=(Vector3)(axis*speed);
  Vector3 pivot=mount.Pivot+(Vector3)(axis*run);
  foreach(var kv in held){
   if(!kv.Key.isKinematic)kv.Key.isKinematic=true;
   kv.Key.rotation=q*kv.Value.rot;kv.Key.position=pivot+q*kv.Value.pos;
  }
  status=string.Format("轨内 {0:F1}/{1:F0} m",run,mount.span);
  if(run<mount.span+2*mount.S)return false;
  Free();guarding=true;exitTime=Planetarium.GetUniversalTime();
  Debug.Log(string.Format("[RSSMassDriver] 出膛 轴向行程 {0:F2}m 速度 {1:F2}m/s",run,speed));
  return true;
 }
 void Fire(double t){
  launchUT=t;
  try{StartFX();}catch(Exception e){Debug.LogWarning(e);ClearFX();}
  glow=new GameObject("MD flash").AddComponent<Light>();glow.transform.SetParent(part.transform,false);glow.transform.localPosition=Vector3.down*2;
  glow.color=Color.cyan;glow.range=mount?mount.size*2:24;glow.intensity=8;
  Show("弹射 "+(a/9.80665).ToString("F1")+" G / "+(mount?90-pitchGoal:90)+"°");
 }
 Vector3d WorldRail(Vector3d dir,Vector3d up,double gravity){
  V3 v=Guidance.Rail(new V3(dir.x,dir.y,dir.z),new V3(up.x,up.y,up.z),gravity,a);
  return new Vector3d(v.x,v.y,v.z);
 }
 void FixedUpdate(){
  if(!active)return;
  try{
   double t=Planetarium.GetUniversalTime(),dt=TimeWarp.fixedDeltaTime;
   if(TimeWarp.CurrentRate!=1){TimeWarp.SetRate(0,true);Debug.Log("[RSSMassDriver] restoring 1x");}
   if(vessel!=FlightGlobals.ActiveVessel){Stop("切换飞船，中止投射");return;}
   if(vessel.packed){Stop("飞船脱离物理模拟，中止投射");return;}
   if(!Closed()){Stop("整流罩已打开，中止投射");return;}
   if(load.Any(p=>!p||p.vessel!=vessel)){Stop("载荷发生分离，中止投射");return;}
   if(aiming){Aim(t);if(aiming||!active||inBore)return;}
   if(glow)glow.intensity=Mathf.Max(0,8-(float)(t-launchUT)*5);
   if(mount&&t-launchUT<=2)mount.Pose(yawGoal,pitchGoal,Mathf.Clamp01(1-(float)(t-launchUT)));
   var b=vessel.mainBody;
   Vector3d r=vessel.CoM-b.position,v=vessel.obt_velocity,u=r.normalized;
   bool releasing=inBore;
   if(inBore&&!Advance(dt,u,b.gravParameter/r.sqrMagnitude))return;
   if(guarding){
    if(!releasing)Guard(t,dt,u,b.gravParameter/r.sqrMagnitude);
    status="出膛稳定 "+speed.ToString("F0")+" m/s";
   }else Track(t,dt,false);
   if(!shallow&&sol==null&&((t-launchUT)*a>=1000||r.magnitude-b.Radius>.15*(target-b.Radius))){
    Z=b.angularVelocity.normalized;Y=Vector3d.Cross(Z,u).normalized;X=Vector3d.Cross(Y,Z);
    if(X.sqrMagnitude<.9){Stop("无法建立赤道坐标系");return;}
    sol=Guidance.Solve(Local(r),Local(v),Local(axis),t,b.gravParameter,b.Radius,target,i,a);
    replan=t+.25*(sol.Tf-t);
    Show("MJ PVG 已接管，预计 "+(sol.Tf-t).ToString("F1")+" 秒，目标 "+altitude+" km / "+inc+"°");
   }
   Vector3d acc=axis*a;
   if(sol==null&&mount){
    acc=WorldRail(axis,u,b.gravParameter/r.sqrMagnitude);
   }
   if(shallow&&!guarding&&((t-launchUT)*a>=1000||r.magnitude-b.Radius>.15*(target-b.Radius))){
    Z=b.angularVelocity.normalized;
    if(X.sqrMagnitude<.9){
     Y=Vector3d.Cross(Z,u).normalized;X=Vector3d.Cross(Y,Z);
     if(X.sqrMagnitude<.9){Stop("无法建立坐标系");return;}
     Show((hybrid?"混合爬升 / ":"SSTO 缓升 · 12° / ")+(a/9.80665).ToString("F1")+" G");
    }
    bool settled;
    acc=World(Guidance.Shallow(Local(r),Local(v),new V3(0,0,1),b.gravParameter,target,i,a,south,out settled,hybrid?b.Radius:0,b.atmosphereDepth));
    trimming=Math.Abs(target-r.magnitude)<10000;
    status=trimming?"末端拉平":!hybrid?"SSTO · 缓升 12°":Vector3d.Dot(acc,v)<0?"混合 · 减速入轨":vessel.altitude<b.atmosphereDepth?"混合 · 低空加速":"混合 · 高空爬升";
    if(settled||t-launchUT>7200){Result();return;}
   }
   if(sol!=null&&t>=replan&&sol.Tf-t>5){
    replan=double.PositiveInfinity;
    string reason;
    var previous=sol;sol=Guidance.Refresh(previous,Local(r),Local(v),t,b.gravParameter,b.Radius,target,i,a,out reason);
    if(previous!=sol){previous.Dispose();Debug.Log("[RSSMassDriver] PVG 轨迹已更新，剩余 "+(sol.Tf-t));}
    else Debug.LogWarning("[RSSMassDriver] 保留原制导解 "+reason);
   }
   if(sol!=null){
    if(t<sol.Tf){
     acc=World(Guidance.Follow(sol,Local(r),Local(v),t,dt,a));
     status="MJ PVG "+(sol.Tf-t).ToString("F1")+" s";
    }else{
     if(!trimming){
      trimming=true;Show(string.Format("开始末端圆化 h={0:F1} m vr={1:F2} m/s",r.magnitude-b.Radius,Vector3d.Dot(v,u)));
     }
     bool done;
     acc=World(Guidance.Trim(Local(r),Local(v),b.gravParameter,target,a,out done));
     status="圆化 高度误差 "+(r.magnitude-target).ToString("F0")+" m";
     if(done||t-sol.Tf>120||r.magnitude-b.Radius<b.atmosphereDepth){
      Result();return;
     }
    }
   }
   if(!(acc.magnitude<=a*1.001)){Stop("加速度异常");return;}
   thrustPitch=Pitch(acc,u);coursePitch=Pitch(v,u);displayG=acc.magnitude/9.80665;
   if(t>=reportAt){reportAt=t+5;Debug.Log(string.Format("[RSSMassDriver] pitch thrust={0:F1} course={1:F1} vr={2:F1} altitude={3:F0}",thrustPitch,coursePitch,Vector3d.Dot(v,u),r.magnitude-b.Radius));}
   unique.Clear();foreach(var p in load)if(p.rb&&unique.Add(p.rb))p.rb.AddForce((Vector3)acc,ForceMode.Acceleration);
  }catch(Exception ex){Debug.LogException(ex);Stop("制导异常，请接管");}
 }
 void Result(){var b=vessel.mainBody;
      var o=vessel.orbit;
      double ap=o.ApA/1000,pe=o.PeA/1000;
      bool ok=o.eccentricity<1&&pe*1000>b.atmosphereDepth&&Math.Abs(ap-target/1000+b.Radius/1000)<=5&&Math.Abs(pe-target/1000+b.Radius/1000)<=5&&Math.Abs(o.inclination-i*180/Math.PI)<=.2;
      Stop(string.Format("{0}  远/近 {1:F1}/{2:F1} km  倾角 {3:F2}°",ok?"圆轨达标":"未达目标",ap,pe,o.inclination));
 }
 void Stop(string msg){
  active=false;InputLockManager.RemoveControlLock(warpKey);ClearFX();Free();held.Clear();
  if(glow)Destroy(glow.gameObject);
  if(mount&&mount.fired&&mount.vessel&&mount.vessel.loaded)mount.Pose(mount.yaw,mount.tilt,0);
  if(load!=null)foreach(var p in load)if(p)p.RemoveShield(this);
  if(sol!=null){sol.Dispose();sol=null;}
  if(msg!=null)Show(msg);
 }
 [KSPEvent(guiActive=true,guiName="紧急停止投射")]
 public void Abort(){if(active)Stop("已停止投射，请接管或还原发射");}
 void OnDestroy(){if(active)Stop(null);}
}










