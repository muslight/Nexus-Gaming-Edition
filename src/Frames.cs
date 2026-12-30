using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
class Frames{
 public double[] curve; public double fps,low,ms;
 public static Frames Read(string file,string exe){
 var groups=new Dictionary<string,List<double>>();
 using(var r=File.OpenText(file)){
 string[] h=(r.ReadLine()??"").Replace("\"","").Split(',');
 for(int i=0;i<h.Length;i++)h[i]=h[i].Trim().ToLowerInvariant();
 int app=Array.IndexOf(h,"application"),chain=Array.IndexOf(h,"swapchainaddress"),t=Array.IndexOf(h,"msbetweenpresents"),pid=Array.IndexOf(h,"processid");
 if(t<0)t=Array.IndexOf(h,"frametime");
 if(app<0||chain<0||t<0||pid<0)throw new IOException("Нужен CSV PresentMon с интервалами кадров.");
 while(!r.EndOfStream){
 string[] a=r.ReadLine().Replace("\"","").Split(',');
 if(a.Length<h.Length||!String.Equals(a[app],exe,StringComparison.OrdinalIgnoreCase))continue;
 double x;if(!Double.TryParse(a[t],NumberStyles.Float,CultureInfo.InvariantCulture,out x)||!(x>0&&x<60000))continue;
 string key=a[pid]+":"+a[chain];if(!groups.ContainsKey(key))groups[key]=new List<double>();groups[key].Add(x);
 }}
 var v=new List<double>();foreach(var g in groups.Values)if(g.Count>v.Count)v=g;
 double total=0;foreach(double x in v)total+=x;
 if(v.Count<100||total<10000)throw new IOException("Недостаточно кадров. Запустите выбранную игру и повторите тест.");
 double[] graph=Curve(v);v.Sort();int n=(int)Math.Ceiling(v.Count/100.0);double slow=0;
 for(int i=1;i<=n;i++)slow+=v[v.Count-i];
 return new Frames{curve=graph,fps=1000*v.Count/total,low=1000*n/slow,ms=total/v.Count};
 }
 static double[] Curve(List<double> v){int count=Math.Min(180,v.Count);var a=new double[count];for(int i=0;i<count;i++){int start=i*v.Count/count,end=(i+1)*v.Count/count;for(int j=start;j<end;j++)a[i]+=v[j];a[i]/=end-start;}return a;}
 public static string Row(string label,double a,double b){
 return String.Format("{0,-14}{1,9:F1}{2,10}{3,12}",label,a,b==0?"—":b.ToString("F1"),b==0?"—":((b/a-1)*100).ToString("+0.0;-0.0;0.0")+"%");
 }
}
