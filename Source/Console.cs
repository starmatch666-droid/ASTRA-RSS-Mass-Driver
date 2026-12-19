using System;
using UnityEngine;
using System.Linq;
public partial class RSSMassDriver{
 [KSPField(isPersistant=true,guiActive=true,guiActiveEditor=true,guiName="轴向自旋 RPM"),UI_FloatRange(minValue=0,maxValue=30,stepIncrement=1)]public float spin=6;
 string warpKey{get{return "ASTRA_1X_"+GetInstanceID();}}
 bool visible,armed,cover;
 double deadline,reportAt,thrustPitch,coursePitch,displayG;
 Rect panel=new Rect(56,105,482,512);
 static double Pitch(Vector3d v,Vector3d u){return Math.Asin(Math.Min(1,Math.Max(-1,Vector3d.Dot(v.normalized,u))))*180/Math.PI;}
 [KSPEvent(guiActive=true,guiName="ASTRA · 发射控制台")]
 public void TogglePanel(){visible=!visible;armed=cover=false;deadline=0;}
 void Update(){
  if(!active&&!spent&&(HighLogic.LoadedSceneIsEditor||HighLogic.LoadedSceneIsFlight))WatchG();
  if(!HighLogic.LoadedSceneIsFlight||!visible)return;
  if(deadline>0&&TimeWarp.CurrentRate!=1){armed=cover=false;deadline=0;Show("倍率变化，取消倒计时");}
  if(!vessel||vessel!=FlightGlobals.ActiveVessel){visible=armed=cover=false;deadline=0;return;}
  if(deadline>0&&Planetarium.GetUniversalTime()>=deadline){
   deadline=0;
   if(armed&&cover&&TimeWarp.CurrentRate==1&&Check())Launch();else Show("自检条件变化，倒计时取消");
   armed=cover=false;
  }
 }
 AstraLauncher Stand(){return part.children.Select(p=>p.FindModuleImplementing<AstraLauncher>()).FirstOrDefault(x=>x!=null);}
 bool Check(){
  var ar=Stand();
  return !spent&&vessel.Landed&&Closed()&&(!ar||ar.Anchored)&&TimeWarp.CurrentRate==1&&altitude*1000>vessel.mainBody.atmosphereDepth&&Math.Min(inc,180-inc)>=Math.Abs(vessel.latitude);
 }
 static Color Ink(int n){return new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);}
 void Fill(float x,float y,float w,float h,int c){
  var old=GUI.color;GUI.color=Ink(c);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=old;
 }
 void Label(float x,float y,float w,string v,int size,int color,bool mid=false){
  var st=new GUIStyle(GUI.skin.label);st.fontSize=size;st.normal.textColor=Ink(color);st.alignment=mid?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
  GUI.Label(new Rect(x,y,w,31),v,st);
 }
 bool Key(int x,int y,int w,int h,string txt,int col,int font=15){
  Rect r=new Rect(x,y,w,h);bool hot=r.Contains(Event.current.mousePosition);
  Fill(x,y,w,h,col);if(hot)Fill(x,y,w,2,0xffffff);
  Label(x,y+(h-31)/2,w,txt,font,0xffffff,true);
  return GUI.Button(r,"",GUIStyle.none);
 }
 void OnGUI(){
  if(!visible||!HighLogic.LoadedSceneIsFlight||!vessel||vessel!=FlightGlobals.ActiveVessel)return;
  panel=GUI.Window(GetInstanceID(),panel,DrawPanel,"",GUIStyle.none);
  panel.x=Mathf.Clamp(panel.x,0,Mathf.Max(0,Screen.width-panel.width));panel.y=Mathf.Clamp(panel.y,0,Mathf.Max(0,Screen.height-panel.height));
 }
 void DrawPanel(int id){
  const int ice=0x64e6ee,white=0xf2f4f6,dim=0x99b2bf,amber=0xffb145,slate=0x243b47;
  Fill(0,0,482,512,0x0d171f);Fill(0,0,482,4,armed?amber:ice);Fill(0,4,482,55,0x172932);
  Label(16,13,150,"A S T R A",23,white);Label(166,15,245,"投射控制    /    LAUNCH   03",14,dim);
  if(Key(430,14,36,33,"×",slate,21))TogglePanel();
  var ar=active?mount:Stand();
  bool ready=!active&&Check();
  Label(18,69,295,part.partInfo.name=="RSSDriver20"?"MD–20    /    HEAVY":"MD–10    /    STANDARD",17,white);
  Label(296,69,170,active?"●  执行中   1×":spent?"●  已释放":ready?"●  自检通过":"●  请核对条件",15,ready||active?ice:amber,true);
  Fill(16,107,450,84,0x142630);
  string[] labels=active&&!aiming?new[]{"推力仰角","轨道速度仰角","施加过载"}:new[]{"圆轨高度","目标倾角","发射仰角"};
  string[] vals=active&&!aiming?new[]{thrustPitch.ToString("F1")+"°",coursePitch.ToString("F1")+"°",displayG.ToString("F1")+" G"}:new[]{altitude+" km",inc.ToString("F1")+"°",(ar?ar.elevation:90)+"°"};
  for(int k=0;k<3;k++){Label(16+150*k,111,150,labels[k],13,dim,true);Label(16+150*k,142,150,vals[k],22,ice,true);}
  Label(18,200,445,active||spent?status:(Closed()?"罩体封闭":"罩体未封闭")+"     /     "+(ar?ar.anchorStatus:"垂直投射")+"  /  "+mode+" "+EffectiveG().ToString("0.#")+" G",14,white);
  if(!active&&!spent){
   Label(18,240,209,"轴向自旋     "+spin.ToString("F0")+" RPM",15,dim);
   if(!armed)spin=Mathf.Round(GUI.HorizontalSlider(new Rect(230,249,227,22),spin,0,30));
   if(Key(18,276,202,36,profile,slate)&&!armed)profile=profile=="混合爬升"?"SSTO 缓升":profile=="SSTO 缓升"?"MJ PVG":"混合爬升";
   if(Key(230,276,234,36,"自定义 "+customG.ToString("0.#")+" G",mode=="自定义"?0xa26316:slate)&&!armed)mode="自定义";
   if(Key(16,328,215,49,armed?"01   已授权  /  解除":"01   接通发射授权",armed?0xa26316:slate)&&ready){armed=!armed;cover=false;deadline=0;}
   if(Key(241,328,225,49,cover?"02   关闭保险盖":"02   打开保险盖",cover?0xa26316:slate)&&armed){cover=!cover;deadline=0;}
   if(cover&&armed&&ready){
    if(Key(16,393,450,72,deadline>0?"T − "+Math.Max(0,deadline-Planetarium.GetUniversalTime()).ToString("F1")+"   /   取消":"启 动 投 射     •     LAUNCH",0xb92d2a,21))deadline=deadline>0?0:Planetarium.GetUniversalTime()+3;
   }else{
    Fill(16,393,450,72,0x283039);for(int k=0;k<20;k++)Fill(20+k*22,398,12,6,amber);
    Label(16,416,450,"S A F E    /    发射保险",17,dim,true);
   }
  }else{
   Label(18,245,445,string.Format("远地点  {0:F1} km      近地点  {1:F1} km",vessel.orbit.ApA/1000,vessel.orbit.PeA/1000),16,white);
   Label(18,288,445,string.Format("高度  {0:F1} km     速度  {1:F0} m/s",vessel.altitude/1000,vessel.obt_velocity.magnitude),18,ice);
   float p=aiming?Mathf.Clamp01((float)(Planetarium.GetUniversalTime()-start)/8.25f):Mathf.Clamp01((float)(vessel.altitude/(altitude*1000)));
   for(int k=0;k<36;k++)Fill(19+k*12.4f,342,10,15,k<36*p?ice:slate);
   if(active&&Key(16,393,450,72,"紧 急 停 止    /    ABORT",0x9d3229,19))Abort();
  }
  Label(16,472,450,active?"投射期间锁定 1×   /   禁止分级与切船":"ASTRA    •    MASS DRIVER    /    RSS",12,dim,true);
  GUI.DragWindow(new Rect(0,0,415,58));
 }
}






