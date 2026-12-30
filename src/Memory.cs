using System.Collections.Generic;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Nexus {
 Timer slide;
 void Slide(){
 if(slide!=null)slide.Dispose();
 body.Top=93;
 if(motion==0||!SystemInformation.IsMenuAnimationEnabled || !Visible)return;
 var watch=Stopwatch.StartNew();
 body.Top=93+motion*6;slide=new Timer{Interval=15};
 slide.Tick+=delegate{double d=Math.Max(0,1-watch.ElapsedMilliseconds/170.0);body.Top=93+(int)(motion*6*d*d);if(d==0)slide.Stop();};slide.Start();
 }
 [StructLayout(LayoutKind.Sequential)]struct Perf{
 public uint size; public UIntPtr commit,limit,peak,total,free,cache,kernel,paged,nonpaged,page; public uint handles,processes,threads;
 }
 [DllImport("psapi.dll")]static extern bool GetPerformanceInfo(out Perf p,int bytes);
 Label ram,commitInfo;
 Panel bar;
 void RefreshMemory(){
 if(ram==null||ram.Parent!=body)return;
 Perf p;if(!GetPerformanceInfo(out p,Marshal.SizeOf(typeof(Perf)))||p.total.ToUInt64()==0){ram.Text="Нет данных";return;}
 double unit=p.page.ToUInt64()/1073741824.0,total=p.total.ToUInt64()*unit,free=p.free.ToUInt64()*unit;
 ram.Text=String.Format("Занято {0:F1} из {1:F1} ГиБ   •   Доступно {2:F1} ГиБ",total-free,total,free);
 bar.Width=(int)(520*(1-free/total));
 commitInfo.Text=String.Format("Выделено {0:F1} из {1:F1} ГиБ   •   Пик {2:F1} ГиБ\n{3}",p.commit.ToUInt64()*unit,p.limit.ToUInt64()*unit,p.peak.ToUInt64()*unit,p.commit.ToUInt64()>=.9*p.limit.ToUInt64()?"Близко к лимиту. Проверьте приложения и файл подкачки.":"Рекомендуется автоматическое управление Windows.");
 }
 void MemoryPage(){
 B(body,"Анализ",201,10,122,OpenAdvisor);
 B(body,"Очистить кэш ОЗУ",333,10,211,RequestFlush);
 ram=L(body,"",24,68,530,38,12);
 var track=new Panel{Bounds=new Rectangle(24,113,520,8),BackColor=Color.DimGray};body.Controls.Add(track);
 bar=new Panel{Height=8,BackColor=accent};track.Controls.Add(bar);
 L(body,"Файл подкачки и лимит выделения",24,143,530,39,14);
 commitInfo=L(body,"",24,190,530,66,10);
 L(body,"В окне Windows откройте «Дополнительно» → «Виртуальная память» → «Изменить». Запишите исходные значения перед изменением.",24,259,525,83,10);
 B(body,"Настройки Windows",24,355,255,delegate{OpenSystem("SystemPropertiesPerformance.exe");});
 B(body,"Диспетчер задач",289,355,255,delegate{OpenSystem("Taskmgr.exe");});
 RefreshMemory();
 }
 void OpenSystem(string name){try{Process.Start(System.IO.Path.Combine(Environment.SystemDirectory,name));}catch(Exception e){status.Text=e.Message;}}
 Form advisor;
 static double Estimate(List<double> v){
 int n=v.Count;if(n<10)return double.NaN;
 double mx=(n-1)*.5,mean=0,xx=0,xy=0;
 for(int i=0;i<n;i++){mean+=v[i];xx+=(i-mx)*(i-mx);xy+=(i-mx)*v[i];}
 mean/=n;double slope=xy/xx,error=0;
 for(int i=0;i<n;i++){double d=v[i]-mean-slope*(i-mx);error+=d*d;}
 if(Math.Sqrt(error/n)>2)return double.NaN;
 return Math.Min(100,Math.Max(0,mean+slope*(n-1+5-mx)));
 }
 static double FreeMB(out double total){
 Perf p;total=0;if(!GetPerformanceInfo(out p,Marshal.SizeOf(typeof(Perf)))||p.total.ToUInt64()==0)return -1;
 double scale=p.page.ToUInt64()/1048576.0;total=p.total.ToUInt64()*scale;return p.free.ToUInt64()*scale;
 }
 class Candidate{
 public int pid;public long born,mb;public string name;public IntPtr window;
 public override string ToString(){return name+"   •   "+mb+" МиБ   /   PID "+pid;}
 }
 static bool Allowed(string name){
 return Array.IndexOf(new[]{"chrome","msedge","firefox","opera","brave","vivaldi","spotify","discord","telegram","slack","teams","ms-teams","zoom","vlc","whatsapp"},name.ToLowerInvariant())>=0;
 }
 static List<Candidate> Candidates(){
 var result=new List<Candidate>();int session;
 using(var self=Process.GetCurrentProcess())session=self.SessionId;
 foreach(var p in Process.GetProcesses())using(p)try{
 if(!Allowed(p.ProcessName)||p.SessionId!=session||p.MainWindowHandle==IntPtr.Zero)continue;
 result.Add(new Candidate{pid=p.Id,born=p.StartTime.Ticks,window=p.MainWindowHandle,name=p.ProcessName,mb=p.WorkingSet64/1048576});
 }catch{}
 result.Sort(delegate(Candidate a,Candidate b){return b.mb.CompareTo(a.mb);});return result;
 }
 void OpenAdvisor(){
 if(advisor!=null&&!advisor.IsDisposed){advisor.Activate();return;}
 var f=advisor=new Form{Text="Nexus Gaming Edition 0.16.1  ·  Анализ ОЗУ",Icon=Icon,BackColor=body.BackColor,ForeColor=Color.White,Font=Font,ClientSize=new Size(604,539),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false};
 var info=L(f,"",23,14,560,40,15);info.ForeColor=accent;
 var tip=L(f,"",24,59,556,63,10);
 L(f,"Приложения с окном  •  Память основного процесса",24,127,550,33,11);
 var box=new ListBox{Bounds=new Rectangle(24,166,552,160),Font=new Font("Segoe UI",11),BackColor=Color.FromArgb(34,34,48),ForeColor=Color.White,BorderStyle=BorderStyle.None,IntegralHeight=false};
 f.Controls.Add(box);
 var note=L(f,"",24,339,556,99,10);
 var samples=new List<double>();var timer=new Timer{Interval=2000};
 double baseline=-1;var watch=new Stopwatch();long lastTick=0;var clock=Stopwatch.StartNew();
 Action reload=delegate{
 box.Items.Clear();foreach(var c in Candidates())box.Items.Add(c);box.SelectedIndex=-1;
 note.Text=box.Items.Count==0?"Подходящих окон браузеров, мессенджеров и плееров нет.":"Выберите ненужное окно. Указан рабочий набор процесса. Часть памяти может быть общей. Кэш Windows управляется системой.";
 };
 Action sample=delegate{
 double total,free=FreeMB(out total);if(free<0){info.Text="Данные недоступны";tip.Text="";samples.Clear();return;}
 long now=clock.ElapsedMilliseconds;if(now-lastTick>3500)samples.Clear();lastTick=now;
 double pct=free*100/total;samples.Add(pct);if(samples.Count>30)samples.RemoveAt(0);
 double estimate=Estimate(samples);
 info.Text=String.Format("Доступно {0:F0} МиБ   /   {1:F1}% ОЗУ",free,pct);
 string trend=samples.Count<10?"Сбор данных для прогноза… "+samples.Count+" / 10":double.IsNaN(estimate)?"Нагрузка нестабильна, прогноз приостановлен.":String.Format("Прогноз через 10 с — доступно около {0:F0}% ОЗУ.",estimate);
 tip.Text=trend+"\n"+(pct<10||estimate<10?"Мало свободного запаса. Проверьте ненужные окна.":"Сейчас нет явной необходимости закрывать приложения.");
 if(baseline>=0&&watch.ElapsedMilliseconds>=6000){
 note.Text=String.Format("Доступно до запроса — {0:F0} МиБ, сейчас — {1:F0} МиБ.\nИзменение по всей системе {2:+0;-0;0} МиБ. На него влияют и другие программы.",baseline,free,free-baseline);
 baseline=-1;box.Enabled=true;samples.Clear();
 }};
 B(f,"Обновить список",24,455,226,delegate{if(baseline<0)reload();});
 B(f,"Закрыть выбранное окно",260,455,316,delegate{
 if(baseline>=0)return;
 var c=box.SelectedItem as Candidate;if(c==null){note.Text="Сначала выберите одно окно.";return;}
 if(MessageBox.Show(f,"Отправить запрос на закрытие "+c.name+" (PID "+c.pid+")? Сохраните работу. Могут закрыться вкладки или прерваться звонок.","Подтверждение",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 try{using(var p=Process.GetProcessById(c.pid)){
 if(p.StartTime.Ticks!=c.born||p.ProcessName!=c.name||p.MainWindowHandle!=c.window||!Allowed(p.ProcessName)){note.Text="Окно изменилось. Обновите список.";return;}
 double total,free=FreeMB(out total);
 if(free<0||!p.CloseMainWindow()){note.Text="Запрос не отправлен. Принудительного завершения нет.";return;}
 baseline=free;watch.Restart();box.Enabled=false;box.Items.Remove(c);box.SelectedIndex=-1;note.Text="Запрос отправлен. Через 6–8 секунд сравним доступную память. Приложение может остаться в трее.";
 }}catch(Exception err){note.Text=err.Message;}
 });
 timer.Tick+=delegate{if(f.Visible&&Visible&&WindowState!=FormWindowState.Minimized)sample();else samples.Clear();};
 f.FormClosed+=delegate{timer.Dispose();};f.Show(this);reload();sample();timer.Start();
 }
 [StructLayout(LayoutKind.Sequential)]struct TokenOne{public uint count,low,high,attributes;}
 [StructLayout(LayoutKind.Sequential)]struct PrivilegeId{public uint low,high;}
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr h,uint access,out IntPtr token);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool LookupPrivilegeValue(string system,string name,out PrivilegeId id);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool AdjustTokenPrivileges(IntPtr token,bool all,ref TokenOne state,uint bytes,IntPtr old,IntPtr required);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetSystemFileCacheSize(UIntPtr min,UIntPtr max,uint flags);
 static int FlushOnce(){
 try{
 PrivilegeId id;IntPtr token;
 if(!LookupPrivilegeValue(null,"SeIncreaseQuotaPrivilege",out id)||!OpenProcessToken(new IntPtr(-1),0x28,out token))return 1314;
 try{
 var state=new TokenOne{count=1,low=id.low,high=id.high,attributes=2};
 if(!AdjustTokenPrivileges(token,false,ref state,0,IntPtr.Zero,IntPtr.Zero)||Marshal.GetLastWin32Error()!=0)return 1314;
 var all=UIntPtr.Size==8?new UIntPtr(ulong.MaxValue):new UIntPtr(uint.MaxValue);
 if(SetSystemFileCacheSize(all,all,0))return 0;
 int code=Marshal.GetLastWin32Error();return code==0?1:code;
 }finally{CloseHandle(token);}
 }catch{return 1;}
 }
 bool flushing;
 void RequestFlush(){
 if(flushing)return;
 if(MessageBox.Show(this,"Разово очистить системный файловый кэш в ОЗУ? Приложения останутся открытыми. Возможны краткие задержки при повторной загрузке данных. Прирост доступной памяти не гарантирован. Windows может запросить права администратора.","Nexus • Файловый кэш",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 flushing=true;status.Text="Ожидание ответа Windows…";
 var worker=new System.ComponentModel.BackgroundWorker();
 worker.DoWork+=delegate(object sender,System.ComponentModel.DoWorkEventArgs e){
 double total,before=FreeMB(out total);
 using(var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--flush-file-cache"){UseShellExecute=true,Verb="runas"})){
 p.WaitForExit();if(p.ExitCode!=0)throw new System.ComponentModel.Win32Exception(p.ExitCode);}
 System.Threading.Thread.Sleep(3000);double after=FreeMB(out total);
 e.Result=before<0||after<0?"Файловый кэш очищен. Замер недоступен.":String.Format("Кэш очищен. Доступно {0:F0} → {1:F0} МиБ ({2:+0;-0;0} МиБ).",before,after,after-before);
 };
 worker.RunWorkerCompleted+=delegate(object sender,System.ComponentModel.RunWorkerCompletedEventArgs e){
 flushing=false;if(IsDisposed)return;status.Text=e.Error==null?(string)e.Result:"Очистка не подтверждена. "+e.Error.Message;RefreshMemory();
 };
 worker.RunWorkerAsync();
 }
}
