using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;
using Microsoft.Win32;
[assembly: System.Reflection.AssemblyFileVersion("0.16.1.1")]
[assembly: System.Reflection.AssemblyProduct("Nexus Gaming Edition Setup")]
[assembly: System.Reflection.AssemblyTitle("Nexus Gaming Edition 0.16.1 Setup")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.16.1")]
class Setup:Form{
 string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Nexus Gaming Edition");
 string exe{get{return Path.Combine(folder,"Nexus Gaming Edition 0.16.1.exe");}}
 Label title,info,location;
 Button go,more,browse;
 CheckBox desk,start,msi,rt;
 Panel line;
 Timer timer=new Timer{Interval=15};
 bool busy,done,options,existing;
 int target;
 T Add<T>(string text,int x,int y,int w,int h,int size) where T:Control,new(){
 var a=new T{Text=text,Bounds=new Rectangle(x,y,w,h),Font=new Font("Segoe UI",size),ForeColor=Color.White};
 Controls.Add(a);var b=a as Button;if(b!=null){b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=Color.FromArgb(43,46,54);b.Cursor=Cursors.Hand;}return a;
 }
 void View(bool edit){
 options=edit;
 foreach(Control c in new Control[]{desk,start,msi,rt,browse})c.Visible=edit;
 browse.Enabled=!existing;
 title.Text=edit?"Параметры установки":"Nexus Gaming Edition";
 info.Text=edit?"Дополнительные утилиты устанавливаются отдельно через WinGet.":"Игровые профили, мониторинг памяти и настройки графики.\nУстановка для текущего пользователя. Закройте Nexus перед началом.";
 location.Text=folder;
 more.Text=edit?"Назад":"Настроить";
 target=edit?300:155;title.Left=60;timer.Start();
 }
 Setup(){
 string old=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\NexusPreview","DisplayIcon",null) as string;
 if(!String.IsNullOrEmpty(old)){folder=Path.GetDirectoryName(old);existing=true;}
 Text="Nexus Gaming Edition 0.16.1  ·  Установка";ClientSize=new Size(760,480);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;DoubleBuffered=true;
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);BackColor=Color.FromArgb(18,20,26);
 Add<Label>("Nexus Gaming Edition 0.16.1",40,32,650,32,11).ForeColor=Color.FromArgb(255,176,91);
 title=Add<Label>("",40,82,670,62,27);info=Add<Label>("",42,149,675,60,11);info.ForeColor=Color.LightGray;
 location=Add<Label>("",42,212,532,53,10);location.AutoEllipsis=true;
 browse=Add<Button>("Выбрать",583,205,135,40,10);
 desk=Add<CheckBox>("Ярлык на рабочем столе",42,264,325,35,10);desk.Checked=true;
 start=Add<CheckBox>("С Windows — сразу в трей",42,305,325,35,10);
 if(existing){
 start.Checked=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run","NexusPreview",null)!=null;
 desk.Checked=File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Nexus Gaming Edition 0.16.1.lnk"))||File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Nexus Preview.lnk"));
 }
 msi=Add<CheckBox>("MSI Afterburner",390,264,320,35,10);
 rt=Add<CheckBox>("RivaTuner Statistics Server",390,305,320,35,10);
 Add<Panel>("",40,365,680,4,9).BackColor=Color.FromArgb(46,48,55);
 line=Add<Panel>("",40,365,1,4,9);line.BackColor=Color.Coral;line.BringToFront();
 more=Add<Button>("",40,397,205,52,11);go=Add<Button>("Установить Nexus",456,397,264,52,12);go.BackColor=Color.FromArgb(167,61,23);
 timer.Tick+=delegate{int diff=target-line.Width;line.Width+=Math.Sign(diff)*Math.Min(Math.Abs(diff),1+Math.Abs(diff)/4);title.Left=Math.Max(40,title.Left-2);if(line.Width==target&&title.Left==40)timer.Stop();};
 browse.Click+=delegate{using(var f=new FolderBrowserDialog()){if(f.ShowDialog()==DialogResult.OK){folder=Path.Combine(f.SelectedPath,"Nexus Gaming Edition");location.Text=folder;}}};
 more.Click+=delegate{if(done)Close();else View(!options);};
 go.Click+=delegate{if(done){try{Process.Start(exe);Close();}catch(Exception e){MessageBox.Show(e.Message);}return;}Install();};
 FormClosing+=delegate(object s,FormClosingEventArgs e){e.Cancel=busy;};View(false);
 }
 static int Run(string app,string args){
 using(var p=Process.Start(new ProcessStartInfo(app,args){UseShellExecute=false,CreateNoWindow=true})){p.WaitForExit();return p.ExitCode;}
 }
 void Install(){
 if(Process.GetProcessesByName("NexusOptimizer").Length>0||Process.GetProcessesByName("Nexus Gaming Edition 0.16.1").Length>0){MessageBox.Show("Сначала закройте Nexus.");return;}
 if(!existing&&Directory.Exists(folder)&&Directory.GetFileSystemEntries(folder).Length>0){MessageBox.Show("Выберите другую папку. Каталог Nexus Gaming Edition занят.");return;}
 bool a=msi.Checked,b=rt.Checked;
 string args=(desk.Checked?"/desktop ":"")+(start.Checked?"/startup ":"")+"/D="+folder;
 View(false);busy=true;go.Visible=more.Visible=false;title.Text="Установка Nexus";info.Text="Копирование файлов и создание ярлыков";target=390;
 var worker=new BackgroundWorker{WorkerReportsProgress=true};
 worker.ProgressChanged+=delegate(object s,ProgressChangedEventArgs e){info.Text=e.UserState.ToString();target=e.ProgressPercentage;timer.Start();};
 worker.DoWork+=delegate(object s,DoWorkEventArgs e){
 string temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".exe");
 try{
 using(var input=typeof(Setup).Assembly.GetManifestResourceStream("Core.exe"))
 using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);
 if(Run(temp,args)!=0||!File.Exists(exe))throw new IOException("Проверьте доступ к папке установки и закройте Nexus.");
 }finally{try{File.Delete(temp);}catch{}}
 string warn="";
 foreach(string id in new[]{a?"Guru3D.Afterburner":null,b?"Guru3D.RTSS":null}){
 if(id==null)continue;worker.ReportProgress(id.Contains("RTSS")?610:510,"Установка "+id);
 try{if(Run(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe"),"install --source winget --id "+id+" --exact --silent --no-upgrade --disable-interactivity")==0)continue;}catch{}
 warn+=" "+id;
 }
 e.Result=warn;
 };
 worker.RunWorkerCompleted+=delegate(object s,RunWorkerCompletedEventArgs e){
 busy=false;go.Visible=more.Visible=true;
 if(e.Error!=null){View(true);MessageBox.Show(e.Error.Message);return;}
 done=true;title.Text="Nexus установлен";target=680;timer.Start();info.Text=(string)e.Result==""?"Можно запускать программу.":"Установка не подтверждена для"+e.Result;go.Text="Запустить Nexus";more.Text="Завершить";
 };worker.RunWorkerAsync();
 }
 [STAThread]static void Main(){Application.EnableVisualStyles();Application.Run(new Setup());}
}
