using UnityEngine;
public partial class RSSMassDriver {
 GameObject fx;
 Material plasma;
 LineRenderer[] lines;
 void StartFX(){
  var shader=Shader.Find("Legacy Shaders/Particles/Additive")??Shader.Find("Sprites/Default");
  if(!shader)return;
  plasma=new Material(shader);
  fx=new GameObject("Astra discharge");fx.transform.SetParent(part.transform,false);
  lines=new LineRenderer[14];
  for(int n=0;n<lines.Length;n++){
   var obj=new GameObject("Flux");obj.transform.SetParent(fx.transform,false);
   var l=lines[n]=obj.AddComponent<LineRenderer>();l.useWorldSpace=false;l.sharedMaterial=plasma;
   l.positionCount=n<2?65:9;
   l.startColor=n<2?new Color(.4f,.94f,1,.9f):new Color(.45f,.95f,1,.8f);
   l.endColor=n<2?l.startColor:new Color(.06f,.28f,1,0);
  }
 }
 void LateUpdate(){
  if(!fx||!active)return;
  float t=(float)(Planetarium.GetUniversalTime()-launchUT),r=part.partInfo.name=="RSSDriver20"?10:5;
  float pulse=Mathf.Clamp01(1-t/.75f);
  if(glow)glow.intensity=14*pulse+1.3f;
  for(int n=0;n<lines.Length;n++){
   var l=lines[n];l.enabled=!MapView.MapIsEnabled;
   if(n<2){
    float z=n==0?pulse:Mathf.Clamp01(1-(t-(float)(exitTime-launchUT))/.55f);
    if(n==1&&(inBore||!mount))z=0;
    l.enabled=l.enabled&&z>0;
    if(!l.enabled)continue;
    l.startWidth=l.endWidth=r*.24f*z;
    for(int j=0;j<=64;j++){
     float a=j*Mathf.PI/32;
     l.SetPosition(j,new Vector3(Mathf.Sin(a)*r*(1+3*(1-z)),-r*(.2f+6*(1-z)),Mathf.Cos(a)*r*(1+3*(1-z))));
    }
   }else{
    float scale=trimming?Mathf.Clamp01((float)displayG*.25f):1;
    float len=r*(4+6*pulse+.4f*Mathf.Sin(36*t+n))*scale;
    l.startWidth=r*(.09f+.2f*pulse)*scale;l.endWidth=0;
    for(int j=0;j<9;j++){
     float f=j/8f,a=n*Mathf.PI/6+f*.7f+t*1.7f;
     float b=r*(.88f-.69f*f);
     l.SetPosition(j,new Vector3(b*Mathf.Sin(a),-r*.12f-len*f,b*Mathf.Cos(a)));
    }
   }
  }
 }
 void ClearFX(){if(fx)Destroy(fx);if(plasma)Destroy(plasma);lines=null;}
}
