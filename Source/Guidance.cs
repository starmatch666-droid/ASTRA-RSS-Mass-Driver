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
 static double Smooth(double x){x=Math.Min(1,Math.Max(0,x));return x*x*(3-2*x);}
 public static V3 Shallow(V3 r,V3 v,V3 pole,double mu,double goal,double inc,double cap,bool south,out bool done,double ground=0,double atmosphere=0){
  double R=r.magnitude,dh=goal-R; V3 up=r/R;
  double vr=V3.Dot(up,v);V3 horizontal=v-vr*up;
  double speed=horizontal.magnitude,circular=Math.Sqrt(mu/R);
  V3 east=V3.Cross(pole,up).normalized,north=V3.Cross(up,east);
  double eastPart=Math.Max(-1,Math.Min(1,Math.Cos(inc)/Math.Max(.00001,V3.Cross(pole,up).magnitude)));
  V3 initial=east*eastPart+north*((south?-1:1)*Math.Sqrt(1-eastPart*eastPart));
  V3 tangent=speed>1?horizontal.normalized:initial;
  V3 normal=V3.Cross(up,tangent);
  double climb=Math.Tan(Math.PI/15)*Math.Min(circular,speed)*Math.Min(1,speed/(.52*circular));
  double cruise=circular;
  if(ground>0){
   double altitude=R-ground,remaining=Math.Max(0,dh);
   double edge=atmosphere>0?atmosphere:Math.Min(50000,.3*(goal-ground));
   double pitch=8+17*Smooth((altitude/edge-.018)/.29)+19*Smooth((altitude-edge)/Math.Max(10000,.65*edge));
   double end=Math.Sqrt(mu/goal);
   double ceiling=Math.Min(18000,Math.Sqrt(.55*cap*R));
   cruise=Math.Max(circular,Math.Min(ceiling,Math.Sqrt(end*end+1.13*cap*remaining)));
   climb=Math.Tan(pitch*Math.PI/180)*Math.Min(cruise,speed);
  }
  double desired=Math.Sign(dh)*Math.Min(climb,Math.Min((ground>0?.78:.32)*Math.Abs(dh),Math.Sqrt((ground>0?1.08:.8)*cap*Math.Abs(dh))));
  double radial=mu/(R*R)-speed*speed/R+Math.Max(-.75*cap,Math.Min(.75*cap,(ground>0?2.1:1.35)*(desired-vr)));
  double nz=V3.Dot(pole,tangent),error=V3.Dot(normal,pole)-Math.Cos(inc);
  double correction=speed*error*nz/(nz*nz+.0003)*.3;
  V3 plan=tangent*(Math.Min(cap,1.2*(cruise-speed))+.5*vr*speed/R)+normal*Math.Max(-.38*cap,Math.Min(.38*cap,correction));
  if(speed<.65*circular && (speed<.35*circular||V3.Dot(tangent,initial)<.98))
   plan=(initial*circular-horizontal).normalized*cap;
  done=Math.Abs(dh)<200&&Math.Abs(vr)<.4&&Math.Abs(circular-speed)<.3;
  return Limit(up*radial+Limit(plan,Math.Sqrt(Math.Max(0,cap*cap-radial*radial))),cap);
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






