using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Globalization;
partial class Nexus{
 class Hud:Form{
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x08080020;return c;}}
 }
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 Hud hud;
 Timer hudTimer;
 Process capture;string hudSession;
 volatile string sensors="";volatile bool pending;
 void Sensors(){
 if(pending)return;pending=true;
 System.Threading.ThreadPool.QueueUserWorkItem(delegate(object state){
 try{
 string cpu="",gpu="";
 using(var q=new ManagementObjectSearcher(@"root\LibreHardwareMonitor","SELECT * FROM Sensor WHERE SensorType='Temperature'"))
 using(var data=q.Get())foreach(ManagementObject x in data){
 string n=Convert.ToString(x["Name"]);if(x["Value"]==null)continue;
 if(n=="CPU Package"||n=="Core (Tctl/Tdie)")cpu="   CPU "+Convert.ToDouble(x["Value"]).ToString("F0")+" °C";
 if(n=="GPU Core")gpu="   GPU "+Convert.ToDouble(x["Value"]).ToString("F0")+" °C";
 }sensors=cpu+gpu;
 }catch{sensors="";}finally{pending=false;}
 });
 }
 void StopHud(){
 if(hudTimer!=null){hudTimer.Dispose();hudTimer=null;}
 if(hud!=null){hud.Close();hud.Dispose();hud=null;}
 var p=capture;capture=null;
 if(p!=null){
 string session=hudSession;
 var cleanup=new System.Threading.Thread(delegate(){
 try{
 if(!p.HasExited){
 try{using(var stop=Process.Start(new ProcessStartInfo(p.StartInfo.FileName,"--terminate_existing_session --session_name "+session){UseShellExecute=false,CreateNoWindow=true})){stop.WaitForExit(1500);}}catch{}
 if(!p.WaitForExit(1500))p.Kill();
 }
 }catch{}finally{p.Dispose();}
 });
 cleanup.Start();}
 }
 void StartHud(){
 int i=games.SelectedIndex;if(i<0||i>=names.Length){status.Text="Для оверлея выберите одну игру.";return;}
 var list=Process.GetProcessesByName(names[i]);if(list.Length==0){status.Text="Сначала запустите "+games.Text;return;}
 Screen screen=Screen.PrimaryScreen;try{screen=Screen.FromHandle(list[0].MainWindowHandle);}catch{}foreach(var item in list)item.Dispose();
 StopHud();
 try{
 var h=hud=new Hud{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,TopMost=true,StartPosition=FormStartPosition.Manual,BackColor=Color.FromArgb(17,21,28),Opacity=.90,Bounds=new Rectangle(screen.Bounds.X+18,screen.Bounds.Y+18,475,42)};
 var text=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,ForeColor=accent,Font=new Font("Segoe UI",10,FontStyle.Bold),Text="NEXUS   /   Ожидание кадров"};h.Controls.Add(text);
 string exe=names[i]+".exe";
 hudSession="NexusHUD"+Guid.NewGuid().ToString("N");
 var p=capture=new Process{StartInfo=new ProcessStartInfo(Path.Combine(Application.StartupPath,"PresentMon.exe"),"--process_name "+exe+" --session_name "+hudSession+" --v1_metrics --output_stdout --no_console_stats --terminate_on_proc_exit"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true}};
 var groups=new Dictionary<string,List<double>>();
 int col=-1,chain=-1;
 p.OutputDataReceived+=delegate(object o,DataReceivedEventArgs e){
 if(String.IsNullOrEmpty(e.Data))return;
 var a=e.Data.Replace("\"","").Split(',');
 if(a[0].Equals("Application",StringComparison.OrdinalIgnoreCase)){
 for(int j=0;j<a.Length;j++){if(a[j].Equals("MsBetweenPresents",StringComparison.OrdinalIgnoreCase))col=j;if(a[j]=="SwapChainAddress")chain=j;}return;}
 if(!a[0].Equals(exe,StringComparison.OrdinalIgnoreCase)||col<0||chain<0||a.Length<=Math.Max(col,chain))return;
 double d;if(!double.TryParse(a[col],NumberStyles.Float,CultureInfo.InvariantCulture,out d)||!(d>0&&d<60000))return;
 lock(groups){if(!groups.ContainsKey(a[chain]))groups[a[chain]]=new List<double>();groups[a[chain]].Add(d);}
 };
 p.Start();p.BeginOutputReadLine();h.Show();
 long idle,k,u;GetSystemTimes(out idle,out k,out u);int cycles=0;sensors="";
 hudTimer=new Timer{Interval=1000};
 hudTimer.Tick+=delegate{
 if(p.HasExited){status.Text="Оверлей остановлен. Проверьте игру и доступ PresentMon к событиям Windows.";StopHud();return;}
 List<double> frames=new List<double>();lock(groups){foreach(var v in groups.Values)if(v.Count>frames.Count)frames=v;groups.Clear();}
 double sum=0;foreach(double d in frames)sum+=d;
 long ni,nk,nu;GetSystemTimes(out ni,out nk,out nu);long total=nk-k+nu-u;
 string load=total>0?Math.Min(100,Math.Max(0,100-100.0*(ni-idle)/total)).ToString("F0")+"%":"—";
 idle=ni;k=nk;u=nu;
 if(cycles++%4==0)Sensors();
 text.Text=(sum>0?(frames.Count*1000/sum).ToString("F0")+" FPS    "+(sum/frames.Count).ToString("F1")+" мс":"FPS —")+"    CPU "+load+(sensors==""?"    °C —":sensors);
 };
 hudTimer.Start();status.Text="Оверлей • "+games.Text+"   /   Скрыть можно через трей.";
 }catch(Exception e){StopHud();status.Text=e.Message;}
 }
}
