using System.Runtime.InteropServices;
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Management;
using System.Collections.Generic;
using System.ComponentModel;
partial class Nexus{
 class Surface:Panel{public Surface(){DoubleBuffered=true;}}
 Surface home;
 Bitmap art;
 Color ice=Color.FromArgb(125,194,255);
 Color muted=Color.FromArgb(187,188,207);
 string[] models={"…","…","…"};
 List<double>[] traces={new List<double>(),new List<double>(),new List<double>()};
 string lastGame="";
 Frames prior,latest;
 bool sampling;
 long oldIdle,oldK,oldU;
 Button profile;
 ComboBox pick;
 void SaveGraph(string game,Frames a,Frames b){
 lastGame=game;prior=a;latest=b;if(home!=null)home.Invalidate();
 using(var w=new BinaryWriter(File.Create(Path.Combine(dir,"last-fps.bin")))){
 w.Write(game);foreach(var x in new[]{a,b}){w.Write(x.fps);w.Write(x.low);w.Write(x.curve.Length);foreach(double n in x.curve)w.Write(n);}
 }}
 void LoadGraph(){
 try{using(var r=new BinaryReader(File.OpenRead(Path.Combine(dir,"last-fps.bin")))){
 string name=r.ReadString();var pair=new[]{new Frames(),new Frames()};
 foreach(var x in pair){x.fps=r.ReadDouble();x.low=r.ReadDouble();int n=r.ReadInt32();if(n<2||n>180)return;x.curve=new double[n];for(int i=0;i<n;i++){double d=r.ReadDouble();if(!(d>=0&&d<=60000))return;x.curve[i]=d;}}
 lastGame=name;prior=pair[0];latest=pair[1];}}catch{}
 }
 void Txt(Graphics g,string value,int x,int y,int width,int size,Color c,bool bold=false){
 using(var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(c))
 using(var sf=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
 g.DrawString(value,font,b,new RectangleF(x,y,width,size*2),sf);
 }
 void Card(Graphics g,Rectangle r){
 using(var path=new GraphicsPath()){
 foreach(var pt in new[]{new Point(r.Left,r.Top),new Point(r.Right-24,r.Top),new Point(r.Right-24,r.Bottom-24),new Point(r.Left,r.Bottom-24)}){
 int angle=pt.X==r.Left?(pt.Y==r.Top?180:90):(pt.Y==r.Top?270:0);
 path.AddArc(pt.X,pt.Y,24,24,angle,90);}
 path.CloseFigure();using(var fill=new LinearGradientBrush(r,Color.FromArgb(29,30,40),Color.FromArgb(16,17,24),70f))g.FillPath(fill,path);
 using(var edge=new Pen(Color.FromArgb(66,66,85)))g.DrawPath(edge,path);}
 }
 void Plot(Graphics g,IList<double> data,Rectangle r,double max,Color c,bool shade){
 if(data.Count<2)return;
 var pts=new List<PointF>();
 for(int i=0;i<data.Count;i++){if(data[i]<0){pts.Clear();continue;}pts.Add(new PointF(r.X+i*r.Width/(float)(data.Count-1),r.Bottom-(float)(data[i]/max*r.Height)));}
 if(pts.Count<2)return;
 using(var pen=new Pen(c,2f))g.DrawLines(pen,pts.ToArray());
 if(shade){pts.Add(new PointF(r.Right,r.Bottom+1));pts.Add(new PointF(pts[0].X,r.Bottom+1));using(var b=new LinearGradientBrush(r,Color.FromArgb(115,c),Color.FromArgb(8,c),90f))g.FillPolygon(b,pts.ToArray());}
 }
 void PaintHome(object sender,PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 Txt(g,"Обзор",0,3,300,30,Color.White,true);
 Txt(g,"●   "+(selected<0?"Профиль выключен":current==null?"Ожидание игры":"Активен  /  "+watching),603,16,220,14,selected<0?muted:Color.LightGreen);
 Card(g,new Rectangle(1,56,822,241));
 g.DrawImage(art,new Rectangle(361,59,458,235),new Rectangle(841,90,666,351),GraphicsUnit.Pixel);
 using(var b=new LinearGradientBrush(new Rectangle(360,58,98,237),Color.FromArgb(25,26,35),Color.Transparent,0f))g.FillRectangle(b,360,59,98,235);
 Txt(g,"Игровой профиль",23,92,380,29,Color.White,true);
 var images=new[]{new Rectangle(531,473,181,137),new Rectangle(914,470,204,137),new Rectangle(1327,477,177,128)};
 for(int j=0;j<3;j++){
 int x=1+j*278;Card(g,new Rectangle(x,311,266,164));
 g.DrawImage(art,new Rectangle(x+150,319,108,76),images[j],GraphicsUnit.Pixel);
 Txt(g,new[]{"CPU","GPU","ОЗУ"}[j],x+13,321,135,20,Color.White,true);
 Txt(g,models[j],x+13,350,137,13,muted);
 var v=traces[j];double last=v.Count==0?-1:v[v.Count-1];
 Txt(g,last<0?"—":last.ToString("F0")+"%",x+13,380,132,27,Color.White,true);
 if(anim<1&&v.Count>1&&last>=0&&v[v.Count-2]>=0){v=new List<double>(v);v[v.Count-1]=last+(v[v.Count-2]-last)*Math.Pow(1-anim,2);}
 Plot(g,v,new Rectangle(x+12,417,242,47),100,j==1?ice:accent,true);
 }
 Card(g,new Rectangle(1,490,822,143));
 Txt(g,"Последний тест",13,500,219,21,Color.White,true);
 if(latest==null){Txt(g,"Выполните два замера в «Тест FPS», чтобы сравнить результаты.",14,558,780,17,muted);return;}
 Txt(g,lastGame,14,532,268,13,accent);
 Txt(g,"Средний FPS",14,555,130,13,muted);Txt(g,"1% Low",152,555,110,13,muted);
 Txt(g,latest.fps.ToString("F0"),14,575,130,28,Color.White,true);Txt(g,latest.low.ToString("F0"),152,575,116,28,Color.White,true);
 double peak=1;foreach(var f in new[]{prior,latest})foreach(var n in f.curve)peak=Math.Max(peak,n);
 Txt(g,"Кадр, мс   /   0 – "+peak.ToString("F1"),284,504,256,14,muted);
 Txt(g,"━  До",614,504,80,14,ice);Txt(g,"━  После",693,504,112,14,accent);
 var rect=new Rectangle(289,535,512,80);
 using(var p=new Pen(Color.FromArgb(49,50,66)))for(int j=0;j<5;j++)g.DrawLine(p,289,535+j*20,801,535+j*20);
 Plot(g,prior.curve,rect,peak,ice,false);Plot(g,latest.curve,rect,peak,accent,false);
 }
 Timer tween=new Timer{Interval=16};
 double anim=1;
 void Animate(){
 tween.Stop();anim=1;
 if(motion==0||!SystemInformation.IsMenuAnimationEnabled||!home.Visible||WindowState==FormWindowState.Minimized)return;
 anim=0;tween.Start();
 }
 void ThemeMenu(){
 var menu=new ContextMenuStrip();
 string[] labels={"Cyber Purple","Ice Blue","Crimson Red","Toxic Green","Minimal"};
 Color[] colors={Color.FromArgb(196,149,255),ice,Color.FromArgb(255,111,135),Color.FromArgb(135,230,141),Color.LightGray};
 Action<int> choose=delegate(int i){
 accent=colors[i];purple=Color.FromArgb(accent.R/3,accent.G/3,accent.B/3);
 profile.BackColor=Color.FromArgb(accent.R/2,accent.G/3,accent.B*3/4);
 profile.FlatAppearance.MouseOverBackColor=Color.FromArgb(accent.R*2/3,accent.G/2,accent.B*4/5);
 status.ForeColor=accent;
 foreach(Control item in Controls)if(item.Tag is int&&item.BackColor!=Color.FromArgb(17,18,26))item.BackColor=purple;
 Invalidate(true);};
 B(this,"",9,642,193,delegate{menu.Show(this,new Point(9,642),ToolStripDropDownDirection.AboveRight);});
 var selector=(Button)Controls[Controls.Count-1];
 for(int j=0;j<labels.Length;j++){int id=j;menu.Items.Add(labels[id],null,delegate{choose(id);selector.Text="◆   "+labels[id]+"   ▾";WriteNumber("accent",id);});}
 int chosen=File.Exists(Path.Combine(dir,"accent.txt"))?LoadNumber("accent",4):0;
 choose(chosen);selector.Text="◆   "+labels[chosen]+"   ▾";
 FormClosed+=delegate{menu.Dispose();};
 }
 void BuildHome(){
 using(var stream=typeof(Nexus).Assembly.GetManifestResourceStream("Concept.png"))
 using(var img=Image.FromStream(stream))art=new Bitmap(img);
 Paint+=delegate(object s,PaintEventArgs e){
 e.Graphics.DrawImage(art,new Rectangle(16,4,125,34),new Rectangle(22,16,223,63),GraphicsUnit.Pixel);
 Txt(e.Graphics,"Gaming Edition   0.16.1",16,40,190,14,muted);};
 home=new Surface{Bounds=new Rectangle(221,3,826,638),BackColor=BackColor};Controls.Add(home);home.Paint+=PaintHome;
 pick=new ComboBox{Bounds=new Rectangle(26,153,314,35),Font=new Font("Segoe UI",13),FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Color.FromArgb(39,39,54),ForeColor=Color.White};
 foreach(var game in games.Items)pick.Items.Add(game);
 pick.SelectedIndex=0;home.Controls.Add(pick);
 pick.SelectedIndexChanged+=delegate{games.SelectedIndex=pick.SelectedIndex;ProfileText();};
 games.SelectedIndexChanged+=delegate{pick.SelectedIndex=games.SelectedIndex;};
 B(home,"Включить профиль",26,212,201,delegate{
 bool off=selected==games.SelectedIndex;StopAuto();
 if(!off&&!File.Exists(backup)){selected=games.SelectedIndex;status.Text="Авто • "+games.Text;Scan();}
 ProfileText();});
 profile=(Button)home.Controls[home.Controls.Count-1];profile.Font=new Font("Segoe UI",10,FontStyle.Bold);
 profile.BackColor=Color.FromArgb(118,47,201);profile.FlatAppearance.MouseOverBackColor=Color.FromArgb(155,76,237);
 B(home,"Тест FPS",239,212,101,ShowTest);
 ThemeMenu();
 tween.Tick+=delegate{if(!home.Visible||WindowState==FormWindowState.Minimized){tween.Stop();anim=1;return;}
 anim=Math.Min(1,anim+(motion==1?.17:.09));home.Invalidate();if(anim>=1)tween.Stop();};
 FormClosed+=delegate{tween.Dispose();};
 home.MouseClick+=delegate(object s,MouseEventArgs e){if(e.Y>489)Page(11);else if(e.Y>=311&&e.Y<475)Page(e.X<278?3:e.X<556?7:9);};
 LoadGraph();GetSystemTimes(out oldIdle,out oldK,out oldU);
 FormClosed+=delegate{art.Dispose();};
 }
 void ProfileText(){if(profile!=null)profile.Text=selected==games.SelectedIndex?"Отключить профиль":"Включить профиль";}
 static double ReadGPU(){
 double max=-1;
 try{var sums=new Dictionary<string,double>();
 using(var query=new ManagementObjectSearcher("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine"))
 using(var result=query.Get())foreach(ManagementObject obj in result){
 string key=Convert.ToString(obj["Name"]);int pos=key.IndexOf("luid_");if(pos<0||!key.EndsWith("engtype_3D"))continue;
 key=key.Substring(pos);if(!sums.ContainsKey(key))sums[key]=0;sums[key]+=Convert.ToDouble(obj["UtilizationPercentage"]);max=Math.Max(max,sums[key]);}
 }catch{}return Math.Min(max,100);
 }
 void Sample(){
 if(sampling||!home.Visible||WindowState==FormWindowState.Minimized)return;
 ProfileText();sampling=true;bool init=models[0]=="…";
 double[] data={-1,-1,-1};string[] specs=new string[3];
 var worker=new BackgroundWorker();
 worker.DoWork+=delegate{
 long idle,k,u;if(GetSystemTimes(out idle,out k,out u)){long total=k-oldK+u-oldU;if(total>0)data[0]=Math.Min(100,Math.Max(0,100-100.0*(idle-oldIdle)/total));oldK=k;oldU=u;oldIdle=idle;}
 Perf p;if(GetPerformanceInfo(out p,Marshal.SizeOf(typeof(Perf)))&&p.total.ToUInt64()>0){
 data[2]=100-100.0*p.free.ToUInt64()/p.total.ToUInt64();specs[2]=(p.total.ToUInt64()*p.page.ToUInt64()/1073741824.0).ToString("F1")+" ГиБ";}
 if(init){specs[0]=Info("Processor","Name").Replace("AMD ","").Replace("(R)","").Replace("(TM)","");
 specs[1]="3D • все GPU";
 try{using(var q=new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
 using(var list=q.Get())if(list.Count==1)foreach(ManagementObject obj in list)specs[1]=Convert.ToString(obj["Name"]).Replace("NVIDIA ","").Replace("AMD ","");}catch{}}
 data[1]=ReadGPU();
 };
 worker.RunWorkerCompleted+=delegate(object s,RunWorkerCompletedEventArgs e){
 sampling=false;if(IsDisposed||home.IsDisposed)return;if(init)models=specs;
 for(int i=0;i<3;i++){traces[i].Add(data[i]);if(traces[i].Count>36)traces[i].RemoveAt(0);}
 Animate();home.Invalidate();};
 worker.RunWorkerAsync();
 }
}
