using System;
using System.Collections.Generic;
using System.Globalization;
namespace AstraMD {
public class Shape {
 public int group,mat; public bool round;
 public double x,y,z,w,h,d,yaw,roll;
 public static IEnumerable<Shape> Layout(double L,bool large){
  var parts=new List<Shape>();
  double s=large?1:0.70, r=large?13.5:8.5, thickness=large?2.5:2, radius=large?17.5:12.5;
  Action<int,int,bool,double,double,double,double,double,double,double,double> put=(g,m,c,x,y,z,w,h,d,a,b)=>{
   double rad=a*Math.PI/180;
   parts.Add(new Shape{group=g,mat=m,round=c,x=x*Math.Cos(rad)+z*Math.Sin(rad),y=y,z=z*Math.Cos(rad)-x*Math.Sin(rad),w=w,h=h,d=d,yaw=a,roll=b});
  };
  // groups 0 foundation, 1 turntable, 2 pitching frame, 3+ charge banks
  for(int n=0;n<5;n++){
   double R=radius-new double[]{0,.45,.25,1,1.6}[n]*s;
   put(n<3?0:1,new int[]{0,2,0,3,1}[n],true,0,(.95+n*.56)*s,0,2*R,.6*s,2*R,0,0);
  }
  for(int k=0;k<72;k++){
   double a=5*k;
   put(0,k%6==0?3:1,false,0,1.57*s,radius-.28*s,1*s,.48*s,1*s,a,0);
   if(k%2==0)put(1,k%6==0?4:2,false,0,3.57*s,radius-2.7*s,1.55*s,.25*s,1.35*s,a,0);
  }
  foreach(int sign in new[]{-1,1}){
   double x=sign*(r+1.65*s);
   put(1,0,false,x,11*s,0,3.4*s,16*s,7*s,0,0);
   put(1,1,false,x,10*s,0,3.8*s,12*s,8.6*s,0,0);
   for(int q=-1;q<=1;q++)put(1,2,false,x+sign*2*s,10*s,q*2.7*s,.28*s,11*s,.55*s,0,0);
   for(int k=0;k<4;k++){
    double D=(9-2*k)*s;
    put(1,new int[]{0,2,3,0}[k],true,x+sign*k*.8*s,20*s,0,D,(4-k*.58)*s,D,0,90);
   }
   put(1,1,false,sign*10*s,4*s,6*s,4*s,2*s,8*s,0,0);
  }
  // segmented open breech rings
  for(int j=0;j<48;j++){
   double a=j*7.5;
   put(2,1,false,0,0,r+.85*s,(r+.85*s)*.134,2.3*s,1.7*s,a,0);
   put(2,j%4<2?3:0,false,0,.12*s,r+1.78*s,(r+1.78*s)*.133,.72*s,.22*s,a,0);
   put(2,2,false,0,-.86*s,r-1.7*s,(r-1.7*s)*.134,.5*s,4*s,a,0);
  }
  int count=Math.Max(5,Math.Min(36,(int)Math.Ceiling(L/(5*s))));
  double step=L/count;
  for(int k=0;k<4;k++){
   double a=45+k*90;
   put(2,0,false,0,L/2,r+thickness*.44,4.6*s,L,thickness*.84,a,0);
   for(int j=0;j<count;j++){
    double y=(j+.5)*step;
    put(2,1,false,0,y,r+thickness*.77,4.95*s,step*.88,thickness*.35,a,0);
    put(2,2,false,0,y,r+thickness*.94,3.3*s,step*.71,.22*s,a,0);
    put(2,0,false,0,y,r+thickness*.993,2.35*s,step*.61,.14*s,a,0);
    put(3+j,4,false,0,y,r+thickness+.08*s,.54*s,step*.55,.12*s,a,0);
    foreach(int b in new[]{-1,1}){
     put(2,0,false,b*2.43*s,y,r+thickness*.45,.52*s,step*.95,thickness*.92,a,0);
     put(3+j,4,false,b*2.72*s,y,r+thickness*.41,.15*s,step*.83,.34*s,a,0);
    }
    put(2,j%3==0?3:2,false,0,y-step*.46,r+thickness*.52,5.65*s,.32*s,thickness*.94,a,0);
    if(j==count-1 || j==0){
     for(int n=0;n<3;n++)put(2,3,false,0,y+(n-1)*.72*s,r+thickness+.21*s,2.5*s,.35*s,.1*s,a,-12);
    }
   }
  }
  return parts;
 }
#if EXPORT
 static void Main(){
  CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
  foreach(var p in Layout(55,true))Console.WriteLine(string.Join(",",p.group,p.mat,p.round?1:0,p.x,p.y,p.z,p.w,p.h,p.d,p.yaw,p.roll));
 }
#endif
}}
