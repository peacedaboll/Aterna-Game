using System;
using System.IO;
using System.Text;
public static class RegionalLoopWriter
{
 public static string Write(string path,bool copper)
 {
  const int rate=22050,seconds=24;int n=rate*seconds;var left=new double[n];var right=new double[n];var random=new Random(copper?8441:5227);double l=0,r=0,peak=0,sum=0;
  for(int i=0;i<n;i++){
   double t=i/(double)rate,edge=Math.Min(1,Math.Min(t/.12,(seconds-t)/.12));l=.975*l+.025*(random.NextDouble()*2-1);r=.975*r+.025*(random.NextDouble()*2-1);
   double swell=.7+.3*Math.Sin(2*Math.PI*t/seconds),a=l*swell*.3,b=r*swell*.3;
   if(copper){a+=.004*Math.Sin(2*Math.PI*55*t);b+=.004*Math.Sin(2*Math.PI*55*t+.2);foreach(double start in new[]{2.1,5.4,8.2,12.8,16.7,21.2}){double d=t-start;if(d>=0&&d<.35){double drip=Math.Sin(2*Math.PI*(720*d-780*d*d))*Math.Exp(-d*24)*Math.Min(1,d/.006)*.045;double pan=Math.Sin(start*3);a+=drip*(.6-pan*.3);b+=drip*(.6+pan*.3);}}}
   else{double leaves=Math.Pow(Math.Max(0,Math.Sin(2*Math.PI*t/7.3)),4);a+=l*leaves*.18;b+=r*leaves*.18;}
   left[i]=a*edge;right[i]=b*edge;peak=Math.Max(peak,Math.Max(Math.Abs(left[i]),Math.Abs(right[i])));
  }
  double gain=.25/Math.Max(.001,peak);using(var stream=File.Create(path))using(var w=new BinaryWriter(stream)){w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+n*4);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(rate);w.Write(rate*4);w.Write((short)4);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(n*4);for(int i=0;i<n;i++){double a=left[i]*gain,b=right[i]*gain;sum+=a*a+b*b;w.Write((short)(a*32767));w.Write((short)(b*32767));}}
  return Path.GetFileName(path)+" duration=24s channels=2 peak=0.25 rms="+Math.Sqrt(sum/(n*2)).ToString("F4");
 }
}
