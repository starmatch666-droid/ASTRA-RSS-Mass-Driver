using System;
using MechJebLib.PVG;
using MechJebLib.Primitives;
namespace AstraMD {
public static class Guidance {
 public static void AdvanceAxis(ref double distance,ref double speed,double dt,double net){
  if(!(dt>0&&net>0&&speed>=0))throw new ArgumentException("Invalid rail state");
  distance+=speed*dt+.5*net*dt*dt;
  speed+=net*dt;
 }
 public static bool CorrectHandoff(double positionError,double velocityError,double axialSpeed){
  return !(positionError<.5&&velocityError<6&&axialSpeed>0);
 }
 public static double Axial(double sine,double gravity,double cap){
  return Math.Sqrt(Math.Max(0,cap*cap-gravity*gravity*(1-sine*sine)))-gravity*sine;
 }
 public static V3 Rail(V3 direction,V3 up,double gravity,double cap){
  // Keep the net acceleration parallel to the bore without exceeding the selected G.
  V3 cross=gravity*(up-V3.Dot(up,direction)*direction);
  return Math.Sqrt(Math.Max(0,cap*cap-V3.Dot(cross,cross)))*direction+cross;
 }
 public static Solution Solve(V3 r,V3 v,V3 u,double now,double mu,double radius,double target,double inc,double a){
  double budget=3*Math.Sqrt(mu/target)+Math.Sqrt(4*a*(target-radius));
  var job=Ascent.Builder().Initial(r,v,u,now,mu,radius).SetTarget(target,target,target,inc,0,0,false,false)
    .AddStageUsingThrust(1000,a*1000,1000000,budget/a,1,0,true,false).FixedBurnTime(false).Build();
  job.Run();
  using(var opt=job.GetOptimizer()){
   if(opt==null||!opt.Success())throw new Exception("PVG 未收敛");
   var sol=opt.GetSolution();
   try{
    if(!(sol.Tf>now&&sol.Tf<now+budget/a))throw new Exception("PVG 时间异常");
    for(int k=1;k<=100;k++)if(!(sol.R(now+(sol.Tf-now)*k/100).magnitude>radius))throw new Exception("轨迹低于地表");
    return sol;
   }catch{sol.Dispose();throw;}
  }
 }
 public static Solution Refresh(Solution previous,V3 r,V3 v,double t,double mu,double radius,double target,double inc,double a,out string reason){
  try{
   var next=Solve(r,v,previous.Pv(t).normalized,t,mu,radius,target,inc,a);
   if(Math.Abs(next.Tf-previous.Tf)<Math.Max(10,(previous.Tf-t)*.25)){reason="updated";return next;}
   next.Dispose();reason="rejected time jump";
  }catch(Exception e){reason=e.Message;}
  return previous;
 }
 public static V3 Limit(V3 a,double cap){return a.magnitude>cap?a.normalized*cap:a;}
 public static V3 Follow(Solution s,V3 r,V3 v,double t,double dt,double a){
  double h=Math.Min(dt,s.Tf-t);
  V3 desired=s.Pv(t+h*.5).normalized*a+(s.V(t)-v)*.7+(s.R(t)-r)*.09;
  return Limit(desired,a)*(h/dt);
 }
 // Track radius and transverse speed in the instantaneous orbital plane.
 public static V3 Trim(V3 r,V3 v,double mu,double goal,double a,out bool done){
  double R=r.magnitude;V3 up=r/R;
  double vr=V3.Dot(up,v);V3 side=v-vr*up;double speed=side.magnitude;
  double dv=Math.Sqrt(mu/R)-speed,dr=goal-R;
  done=Math.Abs(dr)<300&&Math.Abs(vr)<.45&&Math.Abs(dv)<.22;
  double rate=Math.Min(.65,Math.Sqrt(.45*a/Math.Max(1,Math.Abs(dr))));
  double radial=mu/(R*R)-speed*speed/R+rate*rate*dr-1.9*rate*vr;
  double horizontal=1.5*dv+.5*vr*speed/R;
  return Limit(radial*up+horizontal*side.normalized,a);
 }
}}


