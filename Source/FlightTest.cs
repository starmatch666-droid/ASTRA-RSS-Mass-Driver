using System;
using MechJebLib.Primitives;
using AstraMD;
class FlightTest{
 static void Main(){
 foreach(double rate in new[]{.01,.02,.04}){
  double distance=0,s=0,net=Guidance.Axial(.5,9.81,196.133);
  while(distance<33)Guidance.AdvanceAxis(ref distance,ref s,rate,net);
  double x=distance,v=s;
  int corrections=0;
  for(int k=0;k<150;k++){
   if(k==1)v=-661.57;
   v+=net*rate;x+=v*rate;
   Guidance.AdvanceAxis(ref distance,ref s,rate,net);
   bool bad=Guidance.CorrectHandoff(Math.Abs(x-distance),Math.Abs(v-s),v);
   if(bad)corrections++;
   if(bad!=(k==1))throw new Exception("handoff classifier");
   x=distance;v=s;
   if(x<33||v<0)throw new Exception("backward command");
  }
  Console.WriteLine("synthetic reverse spike dt={0} detected={1}",rate,corrections);
 }
 const double rad=Math.PI/180,mu=3.986004418e14,R=6371000,dt=.02,G=R+300000;
 foreach(double epoch in new[]{0d,2.45e9})foreach(double error in new[]{0d,233d})foreach(double a in new[]{49.03325,196.133})foreach(double elev in new[]{15d,30,45,90}){
 try{
 double lat=28.612856*rad,inc=28.7*rad;
 V3 u=new V3(Math.Cos(lat),0,Math.Sin(lat)),east=new V3(0,1,0),north=V3.Cross(u,east);
 double y=Math.Cos(inc)/Math.Cos(lat);
 V3 dir=u*Math.Sin(elev*rad)+(east*y+north*Math.Sqrt(1-y*y))*Math.Cos(elev*rad);
 V3 r=u*(R+120),v=east*408;
 double t=epoch,run=0,speed=0;
 while(run<33){
  double net=Guidance.Axial(V3.Dot(dir,r.normalized),mu/(r.magnitude*r.magnitude),a);
  if(!(net>0))throw new Exception("Axial acceleration");
  double before=run;
  Guidance.AdvanceAxis(ref run,ref speed,dt,net);r+=dir*(run-before)+v*dt;t+=dt;
 }
 v+=dir*speed;
 if(epoch==0&&elev==30&&error==0)Console.WriteLine("Muzzle speed "+speed.ToString("F2")+" m/s at "+t.ToString("F2")+" s");

 while(t<epoch+1000/a){Step(ref r,ref v,Guidance.Rail(dir,r.normalized,mu/(r.magnitude*r.magnitude),a),mu,dt);t+=dt;}
 using(var s=Guidance.Solve(r,v,dir,t,mu,R,G,inc,a)){
 double mid=t+(s.Tf-t)*.25;while(t<mid){Step(ref r,ref v,Guidance.Follow(s,r,v,t,dt,a),mu,dt);t+=dt;}
 string reason;var s2=Guidance.Refresh(s,r,v,t,mu,R,G,inc,a,out reason);try{
 double check=30;
 while(t<s2.Tf){
  var cmd=Guidance.Follow(s2,r,v,t,dt,a);
  if(epoch==0&&error==0&&a>190&&elev==30&&t>=check){
   Console.WriteLine("Profile t={0:F0} altitude={1:F1}km speed={2:F0}m/s course={3:F1} thrust={4:F1}",t,(r.magnitude-R)/1000,v.magnitude,Math.Asin(V3.Dot(r.normalized,v.normalized))/rad,Math.Asin(V3.Dot(r.normalized,cmd.normalized))/rad);
   check+=10;
  }
  Step(ref r,ref v,cmd,mu,dt);t+=dt;
 }
 // Exercise terminal recovery after an imposed outward speed error.
 v+=r.normalized*error;
 bool done=false;
 while(t<s2.Tf+120){var acc=Guidance.Trim(r,v,mu,G,a,out done);if(done)break;Step(ref r,ref v,acc,mu,dt);t+=dt;}
 V3 h=V3.Cross(r,v);double e=(V3.Cross(v,h)/mu-r.normalized).magnitude,sma=1/(2/r.magnitude-V3.Dot(v,v)/mu);
 Console.WriteLine("{0:F0}G {1} deg | +{7} m/s {8} UT {9} | burn {2:F1}s trim {3:F1}s | {4:F2}/{5:F2} km i {6:F3}",a/9.80665,elev,s2.Tf-epoch,t-s2.Tf,(sma*(1+e)-R)/1000,(sma*(1-e)-R)/1000,Math.Acos(h.z/h.magnitude)/rad,error,reason,epoch);
 if(!done||Math.Abs(sma-G)+e*sma>5000||Math.Abs(Math.Acos(h.z/h.magnitude)-inc)>.2*rad)Environment.ExitCode=1;
 }finally{if(s2!=s)s2.Dispose();}
 }}catch(Exception e){Console.WriteLine(e.Message);Environment.ExitCode=1;}
 }}
 static void Step(ref V3 r,ref V3 v,V3 acc,double mu,double dt){
 acc-=r.normalized*(mu/(r.magnitude*r.magnitude));r+=v*dt+acc*(dt*dt*.5);v+=acc*dt;
 }
}



