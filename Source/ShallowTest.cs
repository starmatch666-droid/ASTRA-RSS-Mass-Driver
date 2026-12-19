using System;
using AstraMD;
using MechJebLib.Primitives;
class ShallowTest {
 static void Main(){
 const double rad=Math.PI/180,mu=3.986004418e14,R=6371000,dt=.02;
 foreach(bool hybrid in new[]{true,false})foreach(double km in new[]{300d,1000,2000})foreach(double angle in new[]{28.7,90,135})foreach(double g in new[]{5d,20,50}){
 double lat=28.612856*rad,inc=angle*rad,a=g*9.80665,G=R+km*1000;
 V3 z=new V3(0,0,1),u=new V3(Math.Cos(lat),0,Math.Sin(lat)),east=new V3(0,1,0),north=V3.Cross(u,east);
 double y=Math.Cos(inc)/Math.Cos(lat);
 V3 dir=u*.5+(east*y+north*Math.Sqrt(1-y*y))*Math.Cos(30*rad);
 V3 r=u*(R+120),v=east*408;
 double t=0,peak=0;bool done=false;
 while(t<2500){
 V3 acc=t<1000/a?Guidance.Rail(dir,r.normalized,mu/(r.magnitude*r.magnitude),a):Guidance.Shallow(r,v,z,mu,G,inc,a,false,out done,hybrid?R:0,140000);
 if(done)break;
 if(!(acc.magnitude<=a*1.00001)||r.magnitude<R)throw new Exception();
 acc-=r.normalized*(mu/(r.magnitude*r.magnitude));r+=v*dt+acc*(dt*dt*.5);v+=acc*dt;t+=dt;
 if(r.magnitude-R>40000)peak=Math.Max(peak,Math.Asin(V3.Dot(v.normalized,r.normalized))/rad);
 }
 V3 h=V3.Cross(r,v);double e=(V3.Cross(v,h)/mu-r.normalized).magnitude,sma=1/(2/r.magnitude-V3.Dot(v,v)/mu);
 Console.WriteLine((hybrid?"Hybrid ":"SSTO ")+"{0}G {1}km {2}deg {3:F0}s pitch={4:F2} Ap/Pe={5:F2}/{6:F2} i={7:F3}",g,km,angle,t,peak,(sma*(1+e)-R)/1000,(sma*(1-e)-R)/1000,Math.Acos(h.z/h.magnitude)/rad);
 if(!done||Math.Abs(sma-G)+e*sma>5000||Math.Abs(Math.Acos(h.z/h.magnitude)-inc)>.2*rad)Environment.ExitCode=1;
 }
 }
}


