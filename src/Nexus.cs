using System.Text.RegularExpressions;
using System.Net.NetworkInformation;
using System;
using System.IO;
using System.Drawing;
using System.Management;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
partial class Nexus : Form {
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NexusOptimizer");
 string backup=Path.Combine(dir,"previous.txt");
 const string high="8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
 Color purple=Color.FromArgb(61,37,96);
 Panel body=new Panel();
 Label status=new Label(), stats=new Label();
 ComboBox games=new ComboBox(),mode=new ComboBox();
 string watching="";
 bool seen;
 DateTime until;
 System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer();
 [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr root,out IntPtr ptr);
 [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(IntPtr root,ref Guid id);
 [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
 string Active(){
 IntPtr p;
 if(PowerGetActiveScheme(IntPtr.Zero,out p)!=0)return "";
 try{return Marshal.PtrToStructure(p,typeof(Guid)).ToString();}finally{LocalFree(p);}
 }
 bool Set(string value){
 Guid g;
 return Guid.TryParse(value,out g)&&PowerSetActiveScheme(IntPtr.Zero,ref g)==0;
 }
 void Restore(){
 watching="";
 if(!File.Exists(backup)){status.Text="Нет сохранённых изменений.";return;}
 try{
 string old=File.ReadAllText(backup);
 string now=Active();
 if(now=="" || (now==high && !Set(old))){status.Text="Не удалось восстановить схему. Повтори попытку.";return;}
 File.Delete(backup);
 status.Text=now==high?"Исходная схема восстановлена.":"Схема уже изменена вручную. Оставлена текущая.";
 }catch(Exception e){status.Text=e.Message;}
 }
 int selected=-1;
 Process current;
 bool raised;
 string[] names={"cs2","TslGame","VALORANT-Win64-Shipping","GTA5","GTA5_Enhanced"};
 void Power(){
 try{
 if(File.Exists(backup)){status.Text="Сначала восстанови предыдущую схему.";return;}
 string old=Active();
 if(old==high){status.Text="Высокая производительность уже активна.";return;}
 if(old==""){status.Text="Схема недоступна.";return;}
 File.WriteAllText(backup,old);
 if(Set(high))status.Text="Высокая производительность включена.";
 else{File.Delete(backup);status.Text="Схема недоступна. Питание без изменений.";}
 }catch(Exception e){status.Text=e.Message;}
 }
 void StopAuto(){
 selected=-1;
 bool failed=false;
 if(current!=null){
 try{if(raised&&!current.HasExited&&current.PriorityClass==ProcessPriorityClass.AboveNormal)current.PriorityClass=ProcessPriorityClass.Normal;}
 catch{failed=true;}
 current.Dispose();current=null;
 }
 raised=false;seen=false;Restore();
 if(failed)status.Text+=" Проверь приоритет после выхода из игры.";
 }
 bool obsMode=true,obsActive;
 bool ObsOpen(){
 try{
 foreach(string name in new[]{"obs64","obs32"}){
 var items=Process.GetProcessesByName(name);
 foreach(var item in items)item.Dispose();
 if(items.Length>0)return true;
 }
 return false;
 }catch{return true;}
 }
 string Balance(bool active){
 obsActive=active;
 try{
 if(active){
 if(raised && current.PriorityClass==ProcessPriorityClass.AboveNormal)
 current.PriorityClass=ProcessPriorityClass.Normal;
 raised=false;
 return "OBS • без повышения приоритета игры.";
 }
 if(!allowPriority)return "Приоритет без изменений.";
 if(current.PriorityClass==ProcessPriorityClass.Normal){
 current.PriorityClass=ProcessPriorityClass.AboveNormal;raised=true;
 return "Игра • приоритет выше обычного.";
 }
 return "Приоритет без изменений.";
 }catch{return "Не удалось изменить приоритет.";}
 }
 void Scan(){
 if(selected<0)return;
 if(current!=null){
 try{if(!current.HasExited){
 bool active=obsMode&&ObsOpen();
 if(active!=obsActive)status.Text=watching+" • "+Balance(active);
 return;
 }}catch{}
 int saved=selected;StopAuto();
 if(!File.Exists(backup)){selected=saved;status.Text="Авто • ожидание следующего запуска";}
 return;
 }
 for(int i=0;i<names.Length;i++){
 if(selected!=5&&selected!=i)continue;
 var list=Process.GetProcessesByName(names[i]);
 if(list.Length==0)continue;
 current=list[0];for(int j=1;j<list.Length;j++)list[j].Dispose();
 watching=names[i];seen=true;int flags=ReadFlags(i);obsMode=(flags&4)!=0;allowPriority=(flags&2)!=0;if((flags&1)!=0)Power();else status.Text="Питание без изменений.";
 string note=Balance(obsMode&&ObsOpen());
 status.Text=watching+" • "+status.Text+" "+note;return;
 }
 }
 static string Info(string type,string field){
 try{using(var q=new ManagementObjectSearcher("SELECT "+field+" FROM Win32_"+type))
 foreach(ManagementObject x in q.Get())return Convert.ToString(x[field]);}catch{}
 return "нет данных";
 }
 Label L(Control parent,string s,int x,int y,int w,int h,float size){
 Label l=new Label{Text=s,Bounds=new Rectangle(x,y,w,h),Font=new Font("Segoe UI",size),ForeColor=Color.White};
 parent.Controls.Add(l);return l;
 }
 void B(Control parent,string s,int x,int y,int w,Action action){
 Button b=new Button{Text=s,Bounds=new Rectangle(x,y,w,44),FlatStyle=FlatStyle.Flat,BackColor=purple,ForeColor=Color.White,Cursor=Cursors.Hand};
 b.FlatAppearance.BorderSize=0;
 b.FlatAppearance.MouseOverBackColor=Color.FromArgb(82,53,129);
 b.FlatAppearance.MouseDownBackColor=purple;
 if(parent==this){b.Height=43;b.Font=new Font("Segoe UI",9,FontStyle.Bold);}
 if(parent!=this)b.BackColor=Color.FromArgb(46,44,62);
 b.Click+=delegate{action();};parent.Controls.Add(b);
 }
 void Tile(string key,string value,int y){
 Panel tile=new Panel{Bounds=new Rectangle(24,y,516,73),BackColor=Color.FromArgb(35,37,43)};
 body.Controls.Add(tile);
 L(tile,key,15,6,480,22,9).ForeColor=accent;
 Label v=L(tile,value,15,30,490,34,12);v.AutoEllipsis=true;
 tile.Paint+=delegate(object sender,PaintEventArgs e){e.Graphics.FillRectangle(Brushes.LightBlue,0,0,3,73);};
 }
 string fixPath=Path.Combine(dir,"fixik-path.txt");
 string FixFile(){
 try{if(File.Exists(fixPath)){
 string path=File.ReadAllText(fixPath);
 if(File.Exists(path)&&String.Equals(Path.GetFileName(path),"Fixik.exe",StringComparison.OrdinalIgnoreCase))return path;
 }}catch(IOException){}
 return "";
 }
 void FixPage(){
 string path=FixFile();
 L(body,"FIXIK    /    УПРАВЛЕНИЕ ОБХОДОМ",24,81,525,28,11).ForeColor=accent;
 Label info=L(body,path==""?"При первом запуске выбери установленный Fixik.exe.":path,24,112,525,55,10);
 info.AutoEllipsis=true;
 Action choose=delegate{
 using(var dlg=new OpenFileDialog{Filter="Fixik|Fixik.exe",Title="Выбери установленный Fixik.exe"}){
 if(dlg.ShowDialog()!=DialogResult.OK)return;
 if(!String.Equals(Path.GetFileName(dlg.FileName),"Fixik.exe",StringComparison.OrdinalIgnoreCase)){status.Text="Нужен Fixik.exe.";return;}
 try{File.WriteAllText(fixPath,dlg.FileName);path=dlg.FileName;info.Text=path;}
 catch(Exception err){status.Text=err.Message;}
 }};
 Action<bool> send=delegate(bool enable){
 if(!File.Exists(path)){choose();if(!File.Exists(path))return;}
 try{
 Process.Start(new ProcessStartInfo(path,enable?"--zapret on":"--zapret off"){WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=true});
 status.Text=enable?"Запуск запрошен. Проверь состояние в Fixik.":"Остановка запрошена. Проверь состояние в Fixik.";
 }catch(Exception err){status.Text=err.Message;}
 };
 B(body,"ЗАПУСК",24,169,520,delegate{send(true);});
 Control go=body.Controls[body.Controls.Count-1];go.Height=92;go.Font=new Font("Segoe UI",22,FontStyle.Bold);
 B(body,"Остановить",24,276,253,delegate{send(false);});
 B(body,"Выбрать Fixik.exe",290,276,254,choose);
 L(body,"Используются настройки установленного Fixik. Закрытие Nexus не останавливает обход. Доступность сайтов не проверяется.",24,342,520,78,10);
 }
 void Page(int i){
 body.Controls.Clear();
 foreach(Control item in Controls)if(item is Button && item.Tag is int)item.BackColor=(int)item.Tag==i?purple:Color.FromArgb(17,18,26);
 body.Invalidate();
 home.Visible=i==0;body.Visible=i!=0;status.Top=i==0?646:537;status.Height=i==0?43:104;status.Width=i==0?825:575;status.Left=i==0?221:346;status.Padding=new Padding(8,3,5,0);if(i==0){ProfileText();home.Invalidate();Sample();return;}
 string[] titles={"Главная","Игры","Оптимизация Windows","Мониторинг","Восстановление","Сеть и пинг","Журнал","Графика GPU","Nexus Connect","Память","Утилиты","История FPS","Настройки"};
 L(body,titles[i],24,14,i==9?170:i==1?324:520,48,20).Font=new Font("Segoe UI",18,FontStyle.Bold);
 if(i==5)NetworkPage();if(i==7)GraphicsPage();if(i==8)FixPage();if(i==9)MemoryPage();if(i==10)Side();if(i==11)Records();if(i==12)SettingsPage();Slide();
 if(i==6){
 var box=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=body.BackColor,ForeColor=accent,Bounds=new Rectangle(24,85,525,300),Text=String.Join(Environment.NewLine,history.ToArray())};
 body.Controls.Add(box);
 }
 if(i==1){
 B(body,"Тест FPS",365,10,177,ShowTest);
 body.Controls.Add(games);
 ProfileControls();
 B(body,"Включить авто",24,340,245,delegate{StopAuto();if(!File.Exists(backup)){selected=games.SelectedIndex;status.Text="Авто • "+games.Text;Scan();}});
 B(body,"Остановить и вернуть",280,340,260,StopAuto);
 }
 if(i==2){
 L(body,"Текущая схема питания (GUID)\n"+Active()+"\n\nВысокая производительность может увеличить нагрев и расход батареи. Ручной режим отключает авто для игр.",24,90,510,200,12);
 B(body,"Включить до закрытия Nexus",24,300,300,delegate{StopAuto();Power();});
 B(body,"Вернуть",340,300,185,StopAuto);
 }
 if(i==3){B(body,"Настройки графики",24,375,235,delegate{Process.Start("ms-settings:display-advancedgraphics");});body.Controls.Add(stats);UpdateStats();}
 if(i==4){
 L(body,File.Exists(backup)?"Есть сохранённая схема питания. Если ты уже сменил её вручную, текущий выбор сохранится.":"Нет изменений для отмены.",24,90,510,140,12);
 B(body,"Восстановить сейчас",24,250,250,delegate{StopAuto();Page(4);});
 }
 }
 Label hint=new Label();
 void Hint(){
 if(hint.Parent!=body)body.Controls.Add(hint);
 hint.Text=new[]{"Снизь качество теней и сравни FPS.","Проверь лимит FPS на уровне, который ПК удерживает.","Если игра поддерживает Reflex, сравни задержку с ним."}[mode.SelectedIndex];
 }
 void UpdateStats(){
 long free;
 stats.Text="Свободно физической памяти\n"+(long.TryParse(Info("OperatingSystem","FreePhysicalMemory"),out free)?(free/1048576.0).ToString("F1")+" ГБ":"нет данных")+"\n\nПроцесс игры\n"+(watching==""?"Нет активного профиля":watching+(seen?" • запущен":" • ожидание"));
 }
 Label report=new Label();
 volatile bool cancelTest;
 System.Collections.Generic.List<string> history=new System.Collections.Generic.List<string>();
 void Log(string value){
 history.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"   "+value);
 if(history.Count>100)history.RemoveAt(100);
 }
 bool busy;
 string last="";
 void NetworkTest(){
 if(busy)return;
 busy=true;
 report.Text="Тест запущен • 20 пар запросов…";
 System.Threading.Tasks.Task.Factory.StartNew(delegate{
 string result;
 try{
 string gw=null;
 foreach(System.Net.NetworkInformation.NetworkInterface n in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()){
 if(n.OperationalStatus!=OperationalStatus.Up)continue;
 foreach(var g in n.GetIPProperties().GatewayAddresses)
 if(g.Address.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork && g.Address.ToString()!="0.0.0.0"){gw=g.Address.ToString();break;}
 if(gw!=null)break;
 }
 string[] targets={gw,"1.1.1.1"};
 string summary="";
 double[] sum=new double[2],diff=new double[2];
 long[] peak=new long[2],prev=new long[2];
 int[] count=new int[2];
 using(Ping p=new Ping()){
 for(int k=0;k<20&&!cancelTest;k++){
 for(int i=0;i<2;i++){
 if(cancelTest||targets[i]==null)continue;
 try{
 PingReply r=p.Send(targets[i],750);
 if(r.Status!=IPStatus.Success)continue;
 long ms=r.RoundtripTime;
 if(count[i]++>0)diff[i]+=Math.Abs(ms-prev[i]);
 prev[i]=ms;peak[i]=Math.Max(peak[i],ms);sum[i]+=ms;
 }catch(PingException){}
 }
 Thread.Sleep(350);
 }}
 for(int i=0;i<2;i++){
 int c=count[i];
 summary+=(i==0?"Шлюз  ":"Интернет  ")+targets[i]+"    •    "+(targets[i]==null?"не найден":c==0?"нет ответов":String.Format("{0:F1} мс   пик {1}   разброс {2}   пропуски {3}%",sum[i]/c,peak[i],c>1?(diff[i]/(c-1)).ToString("F1"):"—",100-5*c))+"\n";
 }
 result=summary;
 }catch(Exception ex){result=ex.Message;}
 try{BeginInvoke(new Action(delegate{busy=false;if(cancelTest){report.Text="Тест остановлен";Log(report.Text);return;}Log(result);report.Text=result+"\n"+(last==""?"Повтори тест после изменений.":"Прошлый тест\n"+last);last=result;}));}catch(InvalidOperationException){}
 });
 }
 void NetworkPage(){
 L(body,"20 запросов к первому IPv4-шлюзу и 1.1.1.1 (Cloudflare).\nРазброс — среднее изменение между ответами в мс.",24,73,535,52,10);
 body.Controls.Add(report);
 L(body,"Скачки до шлюза? Сравни Wi-Fi с кабелем. Только снаружи? Приостанови загрузки и повтори тест. ICMP могут фильтровать.",24,247,530,61,10);
 B(body,"Тест / Стоп",24,317,154,RunTest);
 B(body,"Трафик ПК",188,317,155,delegate{Process.Start("resmon.exe");});
 B(body,"Сеть Windows",353,317,190,delegate{Process.Start("ms-settings:network");});
 L(body,"В мониторе ресурсов открой «Сеть» и отсортируй по объёму.",24,378,540,36,10);
 }
 void RunTest(){if(busy){cancelTest=true;return;}cancelTest=false;Log("Запуск теста сети");NetworkTest();}
 static int Nvidia(string m){
 return Regex.IsMatch(m,@"RTX\s*[45]0[789]0")?3:
 Regex.IsMatch(m,@"RTX\s*(30[789]0|[45]060)")?2:
 Regex.IsMatch(m,@"GTX\s*(1060|1070|1080|16\d\d)|RTX\s*([23]0\d0|[45]050)")?1:0;
 }
 static int Radeon(string m){
 return Regex.IsMatch(m,@"RX\s*(7900|9070)")?3:
 Regex.IsMatch(m,@"RX\s*(6[789]|7[678]|90)\d\d")?2:
 Regex.IsMatch(m,@"RX\s*(5[678]0|5[567]00|66\d\d)")?1:0;
 }
 void GraphicsPage(){
 ComboBox cards=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
 cards.SetBounds(24,78,520,32);body.Controls.Add(cards);
 try{using(var q=new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
 foreach(ManagementObject x in q.Get())cards.Items.Add(Convert.ToString(x["Name"]));}catch{}
 if(cards.Items.Count==0)cards.Items.Add("Не определена");
 ComboBox levels=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
 levels.Items.AddRange(new[]{"Экономный","Сбалансированный","Качество","Высокое качество"});
 levels.SetBounds(24,122,520,32);body.Controls.Add(levels);
 Label note=L(body,"",24,164,520,55,10);
 cards.SelectedIndexChanged+=delegate{
 string m=cards.Text.ToUpperInvariant();
 bool nv=m.Contains("NVIDIA")||m.Contains("GEFORCE")||m.Contains("RTX")||m.Contains("GTX");
 bool amd=m.Contains("RADEON")||m.Contains("AMD")||m.Contains("RX ");
 string brand=nv?"NVIDIA":amd?"AMD":"Другие";
 int t=nv?Nvidia(m):amd?Radeon(m):Regex.IsMatch(m,@"ARC\s+[AB]\d{3}")?1:0;
  levels.SelectedIndex=t;
 note.Text=brand+"  •  "+(t==0?"Базовый профиль для начальных и нераспознанных моделей.":"Стартовый профиль по названию модели. Можно изменить.");
 };
 if(cards.Items.Count==1)cards.SelectedIndex=0;else note.Text="Выберите видеокарту для подбора профиля.";
 autoBox=new CheckBox{Bounds=new Rectangle(24,219,530,32),Text="CS2   /   Авто «Качество» при запуске Nexus и выходе из игры",Checked=EnabledCS(),ForeColor=accent};
 body.Controls.Add(autoBox);
 autoBox.CheckedChanged+=delegate{
 try{if(autoBox.Checked){File.WriteAllText(off,"on");AutoCS();}else DisableCS();}
 catch(Exception err){status.Text=err.Message;}
 };
 L(body,"Выбор выше — для ручного режима. Закрой игру и выбери файл. Копия сохраняется рядом с ним (.nexus-bak).",24,254,530,54,10);
 B(body,"Применить к игре",24,311,250,delegate{if(levels.SelectedIndex>=0)Tune(levels.SelectedIndex,false);else status.Text="Выберите видеокарту."; });
 B(body,"Вернуть из копии",288,311,255,delegate{Tune(0,true);});
 B(body,"Каталог и оборудование   /   CPU + GPU",24,367,519,Hardware);
 }
 void Hardware(){
 using(Form f=new Form()){
 f.Text="Nexus Gaming Edition 0.16.1  ·  CPU + GPU";f.ClientSize=new Size(660,565);f.StartPosition=FormStartPosition.CenterParent;
 f.BackColor=body.BackColor;f.Font=Font;f.MinimizeBox=false;f.MaximizeBox=false;f.FormBorderStyle=FormBorderStyle.FixedDialog;
 L(f,"УСТАНОВЛЕНО   /   Windows",20,14,610,25,11).ForeColor=accent;
 TextBox specs=new TextBox{ReadOnly=true,Multiline=true,Bounds=new Rectangle(20,43,620,104),BackColor=BackColor,ForeColor=Color.White,ScrollBars=ScrollBars.Vertical};
 f.Controls.Add(specs);
 foreach(string type in new[]{"Processor","VideoController","BaseBoard"}){
 try{using(var q=new ManagementObjectSearcher("SELECT * FROM Win32_"+type))
 foreach(ManagementObject x in q.Get())specs.AppendText((type=="BaseBoard"?"Плата   "+x["Manufacturer"]+" "+x["Product"]:(type=="Processor"?"CPU   ":"GPU   ")+x["Name"])+Environment.NewLine);}
 catch{specs.AppendText(type+"   /   нет данных"+Environment.NewLine);}
 }
 L(f,"Разгон не активируется в Nexus. Совместимость с разгоном не проверена.",20,155,620,43,10);
 L(f,"Поиск по каталогу",20,201,250,25,10).ForeColor=accent;
 TextBox query=new TextBox{Bounds=new Rectangle(20,229,401,30)};
 ComboBox group=new ComboBox{Bounds=new Rectangle(430,229,210,30),DropDownStyle=ComboBoxStyle.DropDownList};
 group.Items.AddRange(new[]{"Все модели","CPU  |  AMD","CPU  |  Intel","GPU  |  AMD","GPU  |  NVIDIA"});
 ListBox list=new ListBox{Bounds=new Rectangle(20,266,620,240),BackColor=BackColor,ForeColor=Color.White,HorizontalScrollbar=true,IntegralHeight=false};
 f.Controls.AddRange(new Control[]{query,group,list});
 Label count=L(f,"",20,518,620,36,10);
 string[] rows=@"CPU  |  AMD 2650
CPU  |  AMD 3850
CPU  |  AMD 5150
CPU  |  AMD 5350
CPU  |  AMD A10-5700
CPU  |  AMD A10-5800K
CPU  |  AMD A10-6700
CPU  |  AMD A10-6700T
CPU  |  AMD A10-6790B
CPU  |  AMD A10-6790K
CPU  |  AMD A10-6800B
CPU  |  AMD A10-6800K
CPU  |  AMD A10-7700K
CPU  |  AMD A10-7800
CPU  |  AMD A10-7850K
CPU  |  AMD A10-7860k
CPU  |  AMD A10-7870K
CPU  |  AMD A10-7890K
CPU  |  AMD A10-9700
CPU  |  AMD A10-9700E
CPU  |  AMD A12-9800
CPU  |  AMD A12-9800E
CPU  |  AMD A4-3300
CPU  |  AMD A4-3400
CPU  |  AMD A4-3420
CPU  |  AMD A4-3450
CPU  |  AMD A4-4000
CPU  |  AMD A4-4020
CPU  |  AMD A4-5300
CPU  |  AMD A4-6300
CPU  |  AMD A4-6300B
CPU  |  AMD A4-6320
CPU  |  AMD A4-7300
CPU  |  AMD A6-3500
CPU  |  AMD A6-3650
CPU  |  AMD A6-3670K
CPU  |  AMD A6-5400K
CPU  |  AMD A6-6400K
CPU  |  AMD A6-6420K
CPU  |  AMD A6-7400K
CPU  |  AMD A6-7470K
CPU  |  AMD A6-7480
CPU  |  AMD A6-9500
CPU  |  AMD A6-9500E
CPU  |  AMD A6-9550
CPU  |  AMD A8-3850
CPU  |  AMD A8-3870K
CPU  |  AMD A8-5500
CPU  |  AMD A8-5600K
CPU  |  AMD A8-6500
CPU  |  AMD A8-6600K
CPU  |  AMD A8-7600
CPU  |  AMD A8-7650K
CPU  |  AMD A8-7670K
CPU  |  AMD A8-7680
CPU  |  AMD A8-9600
CPU  |  AMD Athlon 200GE
CPU  |  AMD Athlon 220GE
CPU  |  AMD Athlon 240GE
CPU  |  AMD Athlon 3000G (14nm)
CPU  |  AMD Athlon 5370
CPU  |  AMD Athlon II 160u
CPU  |  AMD Athlon II X2 215
CPU  |  AMD Athlon II X2 220
CPU  |  AMD Athlon II X2 221
CPU  |  AMD Athlon II X2 235e
CPU  |  AMD Athlon II X2 240
CPU  |  AMD Athlon II X2 240e
CPU  |  AMD Athlon II X2 245
CPU  |  AMD Athlon II X2 245e
CPU  |  AMD Athlon II X2 250
CPU  |  AMD Athlon II X2 250u
CPU  |  AMD Athlon II X2 255
CPU  |  AMD Athlon II X2 260
CPU  |  AMD Athlon II X2 260u
CPU  |  AMD Athlon II X2 265
CPU  |  AMD Athlon II X2 270
CPU  |  AMD Athlon II X3 400e
CPU  |  AMD Athlon II X3 405e
CPU  |  AMD Athlon II X3 415e
CPU  |  AMD Athlon II X3 425
CPU  |  AMD Athlon II X3 435
CPU  |  AMD Athlon II X3 440
CPU  |  AMD Athlon II X3 445
CPU  |  AMD Athlon II X3 450
CPU  |  AMD Athlon II X3 455
CPU  |  AMD Athlon II X3 460
CPU  |  AMD Athlon II X4 600e
CPU  |  AMD Athlon II X4 605e
CPU  |  AMD Athlon II X4 610e
CPU  |  AMD Athlon II X4 620
CPU  |  AMD Athlon II X4 630
CPU  |  AMD Athlon II X4 631
CPU  |  AMD Athlon II X4 635
CPU  |  AMD Athlon II X4 638
CPU  |  AMD Athlon II X4 640
CPU  |  AMD Athlon II X4 641
CPU  |  AMD Athlon II X4 645
CPU  |  AMD Athlon II X4 651
CPU  |  AMD Athlon II X4 651K
CPU  |  AMD Athlon X2 340
CPU  |  AMD Athlon X2 350
CPU  |  AMD Athlon X2 370K
CPU  |  AMD Athlon X2 450
CPU  |  AMD Athlon X4 530
CPU  |  AMD Athlon X4 550
CPU  |  AMD Athlon X4 740
CPU  |  AMD Athlon X4 750K
CPU  |  AMD Athlon X4 760K
CPU  |  AMD Athlon X4 840
CPU  |  AMD Athlon X4 845
CPU  |  AMD Athlon X4 860K
CPU  |  AMD Athlon X4 870K
CPU  |  AMD Athlon X4 880K
CPU  |  AMD Athlon X4 940
CPU  |  AMD Athlon X4 950
CPU  |  AMD Athlon X4 970
CPU  |  AMD E2-3200
CPU  |  AMD EPYC 4244P
CPU  |  AMD EPYC 4344P
CPU  |  AMD EPYC 4364P
CPU  |  AMD EPYC 4464P
CPU  |  AMD EPYC 4484PX
CPU  |  AMD EPYC 4564P
CPU  |  AMD EPYC 4584PX
CPU  |  AMD FX-4100
CPU  |  AMD FX-4130
CPU  |  AMD FX-4150
CPU  |  AMD FX-4170
CPU  |  AMD FX-4200
CPU  |  AMD FX-4300
CPU  |  AMD FX-4320
CPU  |  AMD FX-4350
CPU  |  AMD FX-6100
CPU  |  AMD FX-6120
CPU  |  AMD FX-6130
CPU  |  AMD FX-6200
CPU  |  AMD FX-6300
CPU  |  AMD FX-6350
CPU  |  AMD FX-8100
CPU  |  AMD FX-8120
CPU  |  AMD FX-8140
CPU  |  AMD FX-8150
CPU  |  AMD FX-8300
CPU  |  AMD FX-8310
CPU  |  AMD FX-8320
CPU  |  AMD FX-8320E
CPU  |  AMD FX-8350
CPU  |  AMD FX-8370
CPU  |  AMD FX-8370E
CPU  |  AMD FX-9370
CPU  |  AMD FX-9590
CPU  |  AMD Opteron 6320
CPU  |  AMD Opteron 6328
CPU  |  AMD Opteron 6344
CPU  |  AMD Opteron 6378
CPU  |  AMD Phenom II X2 545
CPU  |  AMD Phenom II X2 550
CPU  |  AMD Phenom II X2 550 Black
CPU  |  AMD Phenom II X2 555 Black
CPU  |  AMD Phenom II X2 560 Black
CPU  |  AMD Phenom II X2 565 Black
CPU  |  AMD Phenom II X2 B59
CPU  |  AMD Phenom II X3 705e
CPU  |  AMD Phenom II X3 710
CPU  |  AMD Phenom II X3 715 Black
CPU  |  AMD Phenom II X3 720
CPU  |  AMD Phenom II X3 720 Black
CPU  |  AMD Phenom II X3 740 Black
CPU  |  AMD Phenom II X4 805
CPU  |  AMD Phenom II X4 810
CPU  |  AMD Phenom II X4 820
CPU  |  AMD Phenom II X4 830
CPU  |  AMD Phenom II X4 840
CPU  |  AMD Phenom II X4 905e
CPU  |  AMD Phenom II X4 910
CPU  |  AMD Phenom II X4 910e
CPU  |  AMD Phenom II X4 920
CPU  |  AMD Phenom II X4 925
CPU  |  AMD Phenom II X4 940 Black
CPU  |  AMD Phenom II X4 945
CPU  |  AMD Phenom II X4 955
CPU  |  AMD Phenom II X4 955 Black
CPU  |  AMD Phenom II X4 960T Black
CPU  |  AMD Phenom II X4 965
CPU  |  AMD Phenom II X4 965 Black
CPU  |  AMD Phenom II X4 965 Black (140W)
CPU  |  AMD Phenom II X4 970
CPU  |  AMD Phenom II X4 970 Black
CPU  |  AMD Phenom II X4 975
CPU  |  AMD Phenom II X4 980 Black
CPU  |  AMD Phenom II X4 B99
CPU  |  AMD Phenom II X6 1035T
CPU  |  AMD Phenom II X6 1045T
CPU  |  AMD Phenom II X6 1055T
CPU  |  AMD Phenom II X6 1065T
CPU  |  AMD Phenom II X6 1075T
CPU  |  AMD Phenom II X6 1090T Black
CPU  |  AMD Phenom II X6 1100T Black
CPU  |  AMD Pro A10-7800B
CPU  |  AMD Pro A10-7850B
CPU  |  AMD Pro A4-7300B
CPU  |  AMD Pro A6-7400B
CPU  |  AMD Pro A8-7600B
CPU  |  AMD Ryzen 3 1200 (12nm)
CPU  |  AMD Ryzen 3 1200 (14nm)
CPU  |  AMD Ryzen 3 1300X
CPU  |  AMD Ryzen 3 2200G
CPU  |  AMD Ryzen 3 3100
CPU  |  AMD Ryzen 3 3200G
CPU  |  AMD Ryzen 3 3300X
CPU  |  AMD Ryzen 3 4100
CPU  |  AMD Ryzen 5 1400
CPU  |  AMD Ryzen 5 1500X
CPU  |  AMD Ryzen 5 1600 (12nm)
CPU  |  AMD Ryzen 5 1600 (14nm)
CPU  |  AMD Ryzen 5 1600X
CPU  |  AMD Ryzen 5 2400G
CPU  |  AMD Ryzen 5 2600
CPU  |  AMD Ryzen 5 2600X
CPU  |  AMD Ryzen 5 3400G
CPU  |  AMD Ryzen 5 3500
CPU  |  AMD Ryzen 5 3500X
CPU  |  AMD Ryzen 5 3600
CPU  |  AMD Ryzen 5 3600X
CPU  |  AMD Ryzen 5 3600XT
CPU  |  AMD Ryzen 5 4500
CPU  |  AMD Ryzen 5 4600G
CPU  |  AMD Ryzen 5 5500
CPU  |  AMD Ryzen 5 5500GT
CPU  |  AMD Ryzen 5 5600
CPU  |  AMD Ryzen 5 5600G
CPU  |  AMD Ryzen 5 5600GT
CPU  |  AMD Ryzen 5 5600T
CPU  |  AMD Ryzen 5 5600X
CPU  |  AMD Ryzen 5 5600X3D
CPU  |  AMD Ryzen 5 5600XT
CPU  |  AMD Ryzen 5 7500F
CPU  |  AMD Ryzen 5 7600
CPU  |  AMD Ryzen 5 7600X
CPU  |  AMD Ryzen 5 7600X3D
CPU  |  AMD Ryzen 5 8400F
CPU  |  AMD Ryzen 5 8500G
CPU  |  AMD Ryzen 5 8600G
CPU  |  AMD Ryzen 5 9600
CPU  |  AMD Ryzen 5 9600X
CPU  |  AMD Ryzen 5 PRO 7645
CPU  |  AMD Ryzen 7 1700
CPU  |  AMD Ryzen 7 1700X
CPU  |  AMD Ryzen 7 1800X
CPU  |  AMD Ryzen 7 2700
CPU  |  AMD Ryzen 7 2700X
CPU  |  AMD Ryzen 7 3700X
CPU  |  AMD Ryzen 7 3800X
CPU  |  AMD Ryzen 7 3800XT
CPU  |  AMD Ryzen 7 5700
CPU  |  AMD Ryzen 7 5700G
CPU  |  AMD Ryzen 7 5700X
CPU  |  AMD Ryzen 7 5700X3D
CPU  |  AMD Ryzen 7 5800X
CPU  |  AMD Ryzen 7 5800X3D
CPU  |  AMD Ryzen 7 5800XT
CPU  |  AMD Ryzen 7 7700
CPU  |  AMD Ryzen 7 7700X
CPU  |  AMD Ryzen 7 7800X3D
CPU  |  AMD Ryzen 7 8700F
CPU  |  AMD Ryzen 7 8700G
CPU  |  AMD Ryzen 7 9700X
CPU  |  AMD Ryzen 7 9800X3D
CPU  |  AMD Ryzen 7 PRO 7745
CPU  |  AMD Ryzen 9 3900
CPU  |  AMD Ryzen 9 3900X
CPU  |  AMD Ryzen 9 3900XT
CPU  |  AMD Ryzen 9 3950X
CPU  |  AMD Ryzen 9 5900X
CPU  |  AMD Ryzen 9 5900XT
CPU  |  AMD Ryzen 9 5950X
CPU  |  AMD Ryzen 9 7900
CPU  |  AMD Ryzen 9 7900X
CPU  |  AMD Ryzen 9 7900X3D
CPU  |  AMD Ryzen 9 7950X
CPU  |  AMD Ryzen 9 7950X3D
CPU  |  AMD Ryzen 9 9900X
CPU  |  AMD Ryzen 9 9900X3D
CPU  |  AMD Ryzen 9 9950X
CPU  |  AMD Ryzen 9 9950X3D
CPU  |  AMD Ryzen 9 PRO 7945
CPU  |  AMD Sempron 130
CPU  |  AMD Sempron 140
CPU  |  AMD Sempron 145
CPU  |  AMD Sempron 150
CPU  |  AMD Sempron X2 190
CPU  |  AMD Sempron X2 198
CPU  |  AMD Sempron X2 250
CPU  |  AMD Threadripper 1900X
CPU  |  AMD Threadripper 1920X
CPU  |  AMD Threadripper 1950X
CPU  |  AMD Threadripper 2920X
CPU  |  AMD Threadripper 2950X
CPU  |  AMD Threadripper 2970WX
CPU  |  AMD Threadripper 2990WX
CPU  |  AMD Threadripper 3960X
CPU  |  AMD Threadripper 3970X
CPU  |  AMD Threadripper 3990X
CPU  |  Intel 300
CPU  |  Intel Celeron 420
CPU  |  Intel Celeron 430
CPU  |  Intel Celeron 440
CPU  |  Intel Celeron 450
CPU  |  Intel Celeron E1200
CPU  |  Intel Celeron E1400
CPU  |  Intel Celeron E1500
CPU  |  Intel Celeron E1600
CPU  |  Intel Celeron E3200
CPU  |  Intel Celeron E3300
CPU  |  Intel Celeron E3400
CPU  |  Intel Celeron E3500
CPU  |  Intel Celeron G1610
CPU  |  Intel Celeron G1620
CPU  |  Intel Celeron G1630
CPU  |  Intel Celeron G1820
CPU  |  Intel Celeron G1830
CPU  |  Intel Celeron G1840
CPU  |  Intel Celeron G1850
CPU  |  Intel Celeron G3900
CPU  |  Intel Celeron G3920
CPU  |  Intel Celeron G3930
CPU  |  Intel Celeron G3930T
CPU  |  Intel Celeron G3950
CPU  |  Intel Celeron G440
CPU  |  Intel Celeron G465
CPU  |  Intel Celeron G470
CPU  |  Intel Celeron G4900
CPU  |  Intel Celeron G4900T
CPU  |  Intel Celeron G4920
CPU  |  Intel Celeron G4930
CPU  |  Intel Celeron G530
CPU  |  Intel Celeron G540
CPU  |  Intel Celeron G555
CPU  |  Intel Celeron G5900
CPU  |  Intel Celeron G5905
CPU  |  Intel Celeron G5905T
CPU  |  Intel Celeron G5920
CPU  |  Intel Celeron G5925
CPU  |  Intel Celeron G6900
CPU  |  Intel Core 2 Duo E4300
CPU  |  Intel Core 2 Duo E4400
CPU  |  Intel Core 2 Duo E4500
CPU  |  Intel Core 2 Duo E4600
CPU  |  Intel Core 2 Duo E6320
CPU  |  Intel Core 2 Duo E6400
CPU  |  Intel Core 2 Duo E6420
CPU  |  Intel Core 2 Duo E6540
CPU  |  Intel Core 2 Duo E6550
CPU  |  Intel Core 2 Duo E6700
CPU  |  Intel Core 2 Duo E6750
CPU  |  Intel Core 2 Duo E6850
CPU  |  Intel Core 2 Duo E7200
CPU  |  Intel Core 2 Duo E7300
CPU  |  Intel Core 2 Duo E7400
CPU  |  Intel Core 2 Duo E7500
CPU  |  Intel Core 2 Duo E7600
CPU  |  Intel Core 2 Duo E8190
CPU  |  Intel Core 2 Duo E8200
CPU  |  Intel Core 2 Duo E8300
CPU  |  Intel Core 2 Duo E8400
CPU  |  Intel Core 2 Duo E8500
CPU  |  Intel Core 2 Duo E8600
CPU  |  Intel Core 2 Extreme QX6700
CPU  |  Intel Core 2 Extreme QX6800
CPU  |  Intel Core 2 Extreme QX6850
CPU  |  Intel Core 2 Extreme QX9650
CPU  |  Intel Core 2 Extreme QX9770
CPU  |  Intel Core 2 Extreme QX9775
CPU  |  Intel Core 2 Extreme X6800
CPU  |  Intel Core 2 Quad Q6600
CPU  |  Intel Core 2 Quad Q6700
CPU  |  Intel Core 2 Quad Q8200
CPU  |  Intel Core 2 Quad Q8200S
CPU  |  Intel Core 2 Quad Q8300
CPU  |  Intel Core 2 Quad Q8400
CPU  |  Intel Core 2 Quad Q8400S
CPU  |  Intel Core 2 Quad Q9300
CPU  |  Intel Core 2 Quad Q9400
CPU  |  Intel Core 2 Quad Q9400S
CPU  |  Intel Core 2 Quad Q9450
CPU  |  Intel Core 2 Quad Q9505
CPU  |  Intel Core 2 Quad Q9505S
CPU  |  Intel Core 2 Quad Q9550
CPU  |  Intel Core 2 Quad Q9550S
CPU  |  Intel Core 2 Quad Q9650
CPU  |  Intel Core Ultra 5 225
CPU  |  Intel Core Ultra 5 225F
CPU  |  Intel Core Ultra 5 235
CPU  |  Intel Core Ultra 5 245K
CPU  |  Intel Core Ultra 5 245KF
CPU  |  Intel Core Ultra 7 265
CPU  |  Intel Core Ultra 7 265F
CPU  |  Intel Core Ultra 7 265K
CPU  |  Intel Core Ultra 7 265KF
CPU  |  Intel Core Ultra 9 285
CPU  |  Intel Core Ultra 9 285K
CPU  |  Intel Core i3-10100
CPU  |  Intel Core i3-10100F
CPU  |  Intel Core i3-10100T
CPU  |  Intel Core i3-10105
CPU  |  Intel Core i3-10105F
CPU  |  Intel Core i3-10300
CPU  |  Intel Core i3-10305
CPU  |  Intel Core i3-10320
CPU  |  Intel Core i3-10325
CPU  |  Intel Core i3-12100
CPU  |  Intel Core i3-12100F
CPU  |  Intel Core i3-12100T
CPU  |  Intel Core i3-13100
CPU  |  Intel Core i3-13100F
CPU  |  Intel Core i3-13100T
CPU  |  Intel Core i3-14100
CPU  |  Intel Core i3-14100F
CPU  |  Intel Core i3-2100
CPU  |  Intel Core i3-2100T
CPU  |  Intel Core i3-2105
CPU  |  Intel Core i3-2120
CPU  |  Intel Core i3-2120T
CPU  |  Intel Core i3-2125
CPU  |  Intel Core i3-2130
CPU  |  Intel Core i3-3210
CPU  |  Intel Core i3-3220
CPU  |  Intel Core i3-3220T
CPU  |  Intel Core i3-3225
CPU  |  Intel Core i3-3240
CPU  |  Intel Core i3-3240T
CPU  |  Intel Core i3-3245
CPU  |  Intel Core i3-3250
CPU  |  Intel Core i3-4130
CPU  |  Intel Core i3-4130T
CPU  |  Intel Core i3-4150
CPU  |  Intel Core i3-4160
CPU  |  Intel Core i3-4160T
CPU  |  Intel Core i3-4170
CPU  |  Intel Core i3-4330
CPU  |  Intel Core i3-4340
CPU  |  Intel Core i3-4350
CPU  |  Intel Core i3-4360
CPU  |  Intel Core i3-4360T
CPU  |  Intel Core i3-4370
CPU  |  Intel Core i3-530
CPU  |  Intel Core i3-540
CPU  |  Intel Core i3-550
CPU  |  Intel Core i3-560
CPU  |  Intel Core i3-6098P
CPU  |  Intel Core i3-6100
CPU  |  Intel Core i3-6100T
CPU  |  Intel Core i3-6300
CPU  |  Intel Core i3-6300T
CPU  |  Intel Core i3-6320
CPU  |  Intel Core i3-7100
CPU  |  Intel Core i3-7100T
CPU  |  Intel Core i3-7101TE
CPU  |  Intel Core i3-7300
CPU  |  Intel Core i3-7300T
CPU  |  Intel Core i3-7320
CPU  |  Intel Core i3-7350K
CPU  |  Intel Core i3-8100
CPU  |  Intel Core i3-8100T
CPU  |  Intel Core i3-8300
CPU  |  Intel Core i3-8300T
CPU  |  Intel Core i3-8350K
CPU  |  Intel Core i3-9100
CPU  |  Intel Core i3-9100F
CPU  |  Intel Core i3-9100T
CPU  |  Intel Core i3-9300
CPU  |  Intel Core i3-9320
CPU  |  Intel Core i3-9350K
CPU  |  Intel Core i3-9350KF
CPU  |  Intel Core i5-10400
CPU  |  Intel Core i5-10400F
CPU  |  Intel Core i5-10500
CPU  |  Intel Core i5-10600
CPU  |  Intel Core i5-10600K
CPU  |  Intel Core i5-10600KF
CPU  |  Intel Core i5-11400
CPU  |  Intel Core i5-11400F
CPU  |  Intel Core i5-11500
CPU  |  Intel Core i5-11600
CPU  |  Intel Core i5-11600K
CPU  |  Intel Core i5-11600KF
CPU  |  Intel Core i5-12400
CPU  |  Intel Core i5-12400F
CPU  |  Intel Core i5-12500
CPU  |  Intel Core i5-12600
CPU  |  Intel Core i5-12600K
CPU  |  Intel Core i5-12600KF
CPU  |  Intel Core i5-13400
CPU  |  Intel Core i5-13400F
CPU  |  Intel Core i5-13500
CPU  |  Intel Core i5-13500T
CPU  |  Intel Core i5-13600
CPU  |  Intel Core i5-13600K
CPU  |  Intel Core i5-13600KF
CPU  |  Intel Core i5-14400
CPU  |  Intel Core i5-14400F
CPU  |  Intel Core i5-14500
CPU  |  Intel Core i5-14500T
CPU  |  Intel Core i5-14600K
CPU  |  Intel Core i5-14600KF
CPU  |  Intel Core i5-2300
CPU  |  Intel Core i5-2310
CPU  |  Intel Core i5-2320
CPU  |  Intel Core i5-2380P
CPU  |  Intel Core i5-2400
CPU  |  Intel Core i5-2400S
CPU  |  Intel Core i5-2405S
CPU  |  Intel Core i5-2450P
CPU  |  Intel Core i5-2500
CPU  |  Intel Core i5-2500K
CPU  |  Intel Core i5-2550K
CPU  |  Intel Core i5-3330
CPU  |  Intel Core i5-3330S
CPU  |  Intel Core i5-3340
CPU  |  Intel Core i5-3340S
CPU  |  Intel Core i5-3350P
CPU  |  Intel Core i5-3450
CPU  |  Intel Core i5-3450S
CPU  |  Intel Core i5-3470
CPU  |  Intel Core i5-3470S
CPU  |  Intel Core i5-3550
CPU  |  Intel Core i5-3550S
CPU  |  Intel Core i5-3570
CPU  |  Intel Core i5-3570K
CPU  |  Intel Core i5-3570S
CPU  |  Intel Core i5-4430
CPU  |  Intel Core i5-4440
CPU  |  Intel Core i5-4440S
CPU  |  Intel Core i5-4460
CPU  |  Intel Core i5-4460S
CPU  |  Intel Core i5-4570
CPU  |  Intel Core i5-4570S
CPU  |  Intel Core i5-4570T
CPU  |  Intel Core i5-4590
CPU  |  Intel Core i5-4590S
CPU  |  Intel Core i5-4590T
CPU  |  Intel Core i5-4670
CPU  |  Intel Core i5-4670K
CPU  |  Intel Core i5-4670S
CPU  |  Intel Core i5-4670T
CPU  |  Intel Core i5-4690
CPU  |  Intel Core i5-4690K
CPU  |  Intel Core i5-4690S
CPU  |  Intel Core i5-5675C
CPU  |  Intel Core i5-6400
CPU  |  Intel Core i5-6400T
CPU  |  Intel Core i5-6402P
CPU  |  Intel Core i5-650
CPU  |  Intel Core i5-6500
CPU  |  Intel Core i5-6500T
CPU  |  Intel Core i5-655K
CPU  |  Intel Core i5-660
CPU  |  Intel Core i5-6600
CPU  |  Intel Core i5-6600K
CPU  |  Intel Core i5-6600T
CPU  |  Intel Core i5-661
CPU  |  Intel Core i5-670
CPU  |  Intel Core i5-680
CPU  |  Intel Core i5-7400
CPU  |  Intel Core i5-7400T
CPU  |  Intel Core i5-750
CPU  |  Intel Core i5-7500
CPU  |  Intel Core i5-7500T
CPU  |  Intel Core i5-750S
CPU  |  Intel Core i5-760
CPU  |  Intel Core i5-7600
CPU  |  Intel Core i5-7600K
CPU  |  Intel Core i5-7600T
CPU  |  Intel Core i5-7640X
CPU  |  Intel Core i5-8400
CPU  |  Intel Core i5-8400T
CPU  |  Intel Core i5-8500
CPU  |  Intel Core i5-8500T
CPU  |  Intel Core i5-8600
CPU  |  Intel Core i5-8600K
CPU  |  Intel Core i5-8600T
CPU  |  Intel Core i5-9400
CPU  |  Intel Core i5-9400F
CPU  |  Intel Core i5-9400T
CPU  |  Intel Core i5-9500
CPU  |  Intel Core i5-9500F
CPU  |  Intel Core i5-9500T
CPU  |  Intel Core i5-9600
CPU  |  Intel Core i5-9600K
CPU  |  Intel Core i5-9600KF
CPU  |  Intel Core i5-9600T
CPU  |  Intel Core i7-10700
CPU  |  Intel Core i7-10700F
CPU  |  Intel Core i7-10700K
CPU  |  Intel Core i7-10700K Avengers Collector's Edition
CPU  |  Intel Core i7-10700KF
CPU  |  Intel Core i7-11700
CPU  |  Intel Core i7-11700F
CPU  |  Intel Core i7-11700K
CPU  |  Intel Core i7-11700KF
CPU  |  Intel Core i7-12700
CPU  |  Intel Core i7-12700F
CPU  |  Intel Core i7-12700K
CPU  |  Intel Core i7-12700KF
CPU  |  Intel Core i7-13700
CPU  |  Intel Core i7-13700F
CPU  |  Intel Core i7-13700K
CPU  |  Intel Core i7-13700KF
CPU  |  Intel Core i7-13700T
CPU  |  Intel Core i7-14700
CPU  |  Intel Core i7-14700F
CPU  |  Intel Core i7-14700K
CPU  |  Intel Core i7-14700KF
CPU  |  Intel Core i7-2600
CPU  |  Intel Core i7-2600K
CPU  |  Intel Core i7-2600S
CPU  |  Intel Core i7-2700K
CPU  |  Intel Core i7-3770
CPU  |  Intel Core i7-3770K
CPU  |  Intel Core i7-3770S
CPU  |  Intel Core i7-3770T
CPU  |  Intel Core i7-3820
CPU  |  Intel Core i7-3930K
CPU  |  Intel Core i7-3960X Extreme Edition
CPU  |  Intel Core i7-3970X Extreme Edition
CPU  |  Intel Core i7-4770
CPU  |  Intel Core i7-4770K
CPU  |  Intel Core i7-4770S
CPU  |  Intel Core i7-4770T
CPU  |  Intel Core i7-4771
CPU  |  Intel Core i7-4790
CPU  |  Intel Core i7-4790K
CPU  |  Intel Core i7-4790S
CPU  |  Intel Core i7-4790T
CPU  |  Intel Core i7-4820K
CPU  |  Intel Core i7-4930K
CPU  |  Intel Core i7-4960X Extreme Edition
CPU  |  Intel Core i7-5775C
CPU  |  Intel Core i7-5820K
CPU  |  Intel Core i7-5930K
CPU  |  Intel Core i7-5960X
CPU  |  Intel Core i7-6700
CPU  |  Intel Core i7-6700K
CPU  |  Intel Core i7-6700T
CPU  |  Intel Core i7-6800K
CPU  |  Intel Core i7-6850K
CPU  |  Intel Core i7-6900K
CPU  |  Intel Core i7-6950X
CPU  |  Intel Core i7-7700
CPU  |  Intel Core i7-7700K
CPU  |  Intel Core i7-7700T
CPU  |  Intel Core i7-7740X
CPU  |  Intel Core i7-7800X
CPU  |  Intel Core i7-7820X
CPU  |  Intel Core i7-8086K
CPU  |  Intel Core i7-860
CPU  |  Intel Core i7-860S
CPU  |  Intel Core i7-870
CPU  |  Intel Core i7-8700
CPU  |  Intel Core i7-8700K
CPU  |  Intel Core i7-8700T
CPU  |  Intel Core i7-870S
CPU  |  Intel Core i7-875K
CPU  |  Intel Core i7-880
CPU  |  Intel Core i7-920
CPU  |  Intel Core i7-930
CPU  |  Intel Core i7-940
CPU  |  Intel Core i7-950
CPU  |  Intel Core i7-960
CPU  |  Intel Core i7-965 Extreme Edition
CPU  |  Intel Core i7-970
CPU  |  Intel Core i7-9700
CPU  |  Intel Core i7-9700F
CPU  |  Intel Core i7-9700K
CPU  |  Intel Core i7-9700KF
CPU  |  Intel Core i7-9700T
CPU  |  Intel Core i7-975 Extreme Edition
CPU  |  Intel Core i7-980
CPU  |  Intel Core i7-9800X
CPU  |  Intel Core i7-980X Extreme Edition
CPU  |  Intel Core i7-990X Extreme Edition
CPU  |  Intel Core i9-10850K
CPU  |  Intel Core i9-10850KA Avengers Limited Edition
CPU  |  Intel Core i9-10900
CPU  |  Intel Core i9-10900F
CPU  |  Intel Core i9-10900K
CPU  |  Intel Core i9-10900KF
CPU  |  Intel Core i9-10900X
CPU  |  Intel Core i9-10920X
CPU  |  Intel Core i9-10940X
CPU  |  Intel Core i9-10980XE
CPU  |  Intel Core i9-11900
CPU  |  Intel Core i9-11900F
CPU  |  Intel Core i9-11900K
CPU  |  Intel Core i9-11900KF
CPU  |  Intel Core i9-12900
CPU  |  Intel Core i9-12900F
CPU  |  Intel Core i9-12900K
CPU  |  Intel Core i9-12900KF
CPU  |  Intel Core i9-12900KS
CPU  |  Intel Core i9-13900
CPU  |  Intel Core i9-13900F
CPU  |  Intel Core i9-13900K
CPU  |  Intel Core i9-13900KF
CPU  |  Intel Core i9-13900KS
CPU  |  Intel Core i9-13900T
CPU  |  Intel Core i9-14900
CPU  |  Intel Core i9-14900F
CPU  |  Intel Core i9-14900K
CPU  |  Intel Core i9-14900KF
CPU  |  Intel Core i9-14900KS
CPU  |  Intel Core i9-7900X
CPU  |  Intel Core i9-7920X
CPU  |  Intel Core i9-7940X
CPU  |  Intel Core i9-7960X
CPU  |  Intel Core i9-7980XE
CPU  |  Intel Core i9-9820X
CPU  |  Intel Core i9-9900
CPU  |  Intel Core i9-9900K
CPU  |  Intel Core i9-9900K (Standard Folding Box)
CPU  |  Intel Core i9-9900KF
CPU  |  Intel Core i9-9900KS
CPU  |  Intel Core i9-9900T
CPU  |  Intel Core i9-9900X
CPU  |  Intel Core i9-9920X
CPU  |  Intel Core i9-9940X
CPU  |  Intel Core i9-9960X
CPU  |  Intel Core i9-9980XE
CPU  |  Intel Pentium E2140
CPU  |  Intel Pentium E2160
CPU  |  Intel Pentium E2180
CPU  |  Intel Pentium E2200
CPU  |  Intel Pentium E2220
CPU  |  Intel Pentium E5200
CPU  |  Intel Pentium E5300
CPU  |  Intel Pentium E5400
CPU  |  Intel Pentium E5500
CPU  |  Intel Pentium E5700
CPU  |  Intel Pentium E5800
CPU  |  Intel Pentium E6300
CPU  |  Intel Pentium E6500
CPU  |  Intel Pentium E6600
CPU  |  Intel Pentium E6700
CPU  |  Intel Pentium E6800
CPU  |  Intel Pentium G2010
CPU  |  Intel Pentium G2020
CPU  |  Intel Pentium G2030
CPU  |  Intel Pentium G2120
CPU  |  Intel Pentium G2130
CPU  |  Intel Pentium G2140
CPU  |  Intel Pentium G3220
CPU  |  Intel Pentium G3240
CPU  |  Intel Pentium G3250
CPU  |  Intel Pentium G3250T
CPU  |  Intel Pentium G3258
CPU  |  Intel Pentium G3260
CPU  |  Intel Pentium G3420
CPU  |  Intel Pentium G3430
CPU  |  Intel Pentium G3440
CPU  |  Intel Pentium G3450
CPU  |  Intel Pentium G3460
CPU  |  Intel Pentium G3470
CPU  |  Intel Pentium G4400
CPU  |  Intel Pentium G4400T
CPU  |  Intel Pentium G4500
CPU  |  Intel Pentium G4500T
CPU  |  Intel Pentium G4520
CPU  |  Intel Pentium G4560
CPU  |  Intel Pentium G4560T
CPU  |  Intel Pentium G4600
CPU  |  Intel Pentium G4600T
CPU  |  Intel Pentium G4620
CPU  |  Intel Pentium G550
CPU  |  Intel Pentium G620
CPU  |  Intel Pentium G620T
CPU  |  Intel Pentium G630
CPU  |  Intel Pentium G630T
CPU  |  Intel Pentium G640
CPU  |  Intel Pentium G640T
CPU  |  Intel Pentium G645
CPU  |  Intel Pentium G6950
CPU  |  Intel Pentium G840
CPU  |  Intel Pentium G850
CPU  |  Intel Pentium G860
CPU  |  Intel Pentium G870
CPU  |  Intel Pentium Gold G5400
CPU  |  Intel Pentium Gold G5400T
CPU  |  Intel Pentium Gold G5420
CPU  |  Intel Pentium Gold G5500
CPU  |  Intel Pentium Gold G5500T
CPU  |  Intel Pentium Gold G5600
CPU  |  Intel Pentium Gold G6400
CPU  |  Intel Pentium Gold G6405
CPU  |  Intel Pentium Gold G6500
CPU  |  Intel Pentium Gold G6600
CPU  |  Intel Pentium Gold G6605
CPU  |  Intel Pentium Gold G7400
CPU  |  Intel Xeon E-2104G
CPU  |  Intel Xeon E-2124
CPU  |  Intel Xeon E-2124G
CPU  |  Intel Xeon E-2126G
CPU  |  Intel Xeon E-2134
CPU  |  Intel Xeon E-2136
CPU  |  Intel Xeon E-2144G
CPU  |  Intel Xeon E-2146G
CPU  |  Intel Xeon E-2174G
CPU  |  Intel Xeon E-2176G
CPU  |  Intel Xeon E-2236
CPU  |  Intel Xeon E-2244G
CPU  |  Intel Xeon E-2246G
CPU  |  Intel Xeon E-2274G
CPU  |  Intel Xeon E-2276G
CPU  |  Intel Xeon E-2278G
CPU  |  Intel Xeon E-2286G
CPU  |  Intel Xeon E-2288G
CPU  |  Intel Xeon E3-1220
CPU  |  Intel Xeon E3-1220 V2
CPU  |  Intel Xeon E3-1220 V3
CPU  |  Intel Xeon E3-1220 V5
CPU  |  Intel Xeon E3-1220 V6
CPU  |  Intel Xeon E3-1225
CPU  |  Intel Xeon E3-1225 V2
CPU  |  Intel Xeon E3-1225 V3
CPU  |  Intel Xeon E3-1225 V5
CPU  |  Intel Xeon E3-1225 V6
CPU  |  Intel Xeon E3-1226 V3
CPU  |  Intel Xeon E3-1230
CPU  |  Intel Xeon E3-1230 V2
CPU  |  Intel Xeon E3-1230 V3
CPU  |  Intel Xeon E3-1230 V5
CPU  |  Intel Xeon E3-1230 V6
CPU  |  Intel Xeon E3-1231 V3
CPU  |  Intel Xeon E3-1235
CPU  |  Intel Xeon E3-1235L V5
CPU  |  Intel Xeon E3-1240
CPU  |  Intel Xeon E3-1240 V2
CPU  |  Intel Xeon E3-1240 V3
CPU  |  Intel Xeon E3-1240 V5
CPU  |  Intel Xeon E3-1240 V6
CPU  |  Intel Xeon E3-1240L V5
CPU  |  Intel Xeon E3-1241 V3
CPU  |  Intel Xeon E3-1245
CPU  |  Intel Xeon E3-1245 V2
CPU  |  Intel Xeon E3-1245 V3
CPU  |  Intel Xeon E3-1245 V5
CPU  |  Intel Xeon E3-1245 V6
CPU  |  Intel Xeon E3-1246 V3
CPU  |  Intel Xeon E3-1260L V5
CPU  |  Intel Xeon E3-1265L V2
CPU  |  Intel Xeon E3-1265L V3
CPU  |  Intel Xeon E3-1270
CPU  |  Intel Xeon E3-1270 V2
CPU  |  Intel Xeon E3-1270 V3
CPU  |  Intel Xeon E3-1270 V5
CPU  |  Intel Xeon E3-1270 V6
CPU  |  Intel Xeon E3-1271 V3
CPU  |  Intel Xeon E3-1275
CPU  |  Intel Xeon E3-1275 V2
CPU  |  Intel Xeon E3-1275 V3
CPU  |  Intel Xeon E3-1275 V5
CPU  |  Intel Xeon E3-1275 V6
CPU  |  Intel Xeon E3-1276 V3
CPU  |  Intel Xeon E3-1280
CPU  |  Intel Xeon E3-1280 V5
CPU  |  Intel Xeon E3-1280 V6
CPU  |  Intel Xeon E3-1285 V6
CPU  |  Intel Xeon E5-1620
CPU  |  Intel Xeon E5-1620 V2
CPU  |  Intel Xeon E5-1620 V3
CPU  |  Intel Xeon E5-1620 V4
CPU  |  Intel Xeon E5-1630 V3
CPU  |  Intel Xeon E5-1630 V4
CPU  |  Intel Xeon E5-1650
CPU  |  Intel Xeon E5-1650 V2
CPU  |  Intel Xeon E5-1650 V3
CPU  |  Intel Xeon E5-1650 V4
CPU  |  Intel Xeon E5-1660
CPU  |  Intel Xeon E5-1660 V2
CPU  |  Intel Xeon E5-1660 V3
CPU  |  Intel Xeon E5-1680 V3
CPU  |  Intel Xeon E5-2420V2
CPU  |  Intel Xeon E5-2430V2
CPU  |  Intel Xeon E5-2440V2
CPU  |  Intel Xeon E5-2450V2
CPU  |  Intel Xeon E5-2470V2
CPU  |  Intel Xeon E5-2603
CPU  |  Intel Xeon E5-2603 V2
CPU  |  Intel Xeon E5-2603 V3
CPU  |  Intel Xeon E5-2603 V4
CPU  |  Intel Xeon E5-2609
CPU  |  Intel Xeon E5-2609 V2
CPU  |  Intel Xeon E5-2609 V3
CPU  |  Intel Xeon E5-2609 V4
CPU  |  Intel Xeon E5-2620
CPU  |  Intel Xeon E5-2620 V2
CPU  |  Intel Xeon E5-2620 V3
CPU  |  Intel Xeon E5-2620 V4
CPU  |  Intel Xeon E5-2622 V3
CPU  |  Intel Xeon E5-2623 V3
CPU  |  Intel Xeon E5-2630
CPU  |  Intel Xeon E5-2630 V2
CPU  |  Intel Xeon E5-2630 V3
CPU  |  Intel Xeon E5-2630 V4
CPU  |  Intel Xeon E5-2630L V2
CPU  |  Intel Xeon E5-2630L V3
CPU  |  Intel Xeon E5-2637 V2
CPU  |  Intel Xeon E5-2637 V3
CPU  |  Intel Xeon E5-2640
CPU  |  Intel Xeon E5-2640 V2
CPU  |  Intel Xeon E5-2640 V3
CPU  |  Intel Xeon E5-2640 V4
CPU  |  Intel Xeon E5-2643 V2
CPU  |  Intel Xeon E5-2643 V3
CPU  |  Intel Xeon E5-2643 V4
CPU  |  Intel Xeon E5-2650
CPU  |  Intel Xeon E5-2650 V2
CPU  |  Intel Xeon E5-2650 V3
CPU  |  Intel Xeon E5-2650 V4
CPU  |  Intel Xeon E5-2650L
CPU  |  Intel Xeon E5-2650L V2
CPU  |  Intel Xeon E5-2650L V3
CPU  |  Intel Xeon E5-2650L V4
CPU  |  Intel Xeon E5-2658 V3
CPU  |  Intel Xeon E5-2660
CPU  |  Intel Xeon E5-2660 V2
CPU  |  Intel Xeon E5-2660 V3
CPU  |  Intel Xeon E5-2660 V4
CPU  |  Intel Xeon E5-2665
CPU  |  Intel Xeon E5-2667 V2
CPU  |  Intel Xeon E5-2667 V3
CPU  |  Intel Xeon E5-2670
CPU  |  Intel Xeon E5-2670 V2
CPU  |  Intel Xeon E5-2670 V3
CPU  |  Intel Xeon E5-2680
CPU  |  Intel Xeon E5-2680 V2
CPU  |  Intel Xeon E5-2680 V3
CPU  |  Intel Xeon E5-2680 V4
CPU  |  Intel Xeon E5-2683 V3
CPU  |  Intel Xeon E5-2683 V4
CPU  |  Intel Xeon E5-2685 V3
CPU  |  Intel Xeon E5-2687W
CPU  |  Intel Xeon E5-2687W V2
CPU  |  Intel Xeon E5-2687W V3
CPU  |  Intel Xeon E5-2687W V4
CPU  |  Intel Xeon E5-2690
CPU  |  Intel Xeon E5-2690 V2
CPU  |  Intel Xeon E5-2690 V3
CPU  |  Intel Xeon E5-2690 V4
CPU  |  Intel Xeon E5-2695 V2
CPU  |  Intel Xeon E5-2695 V3
CPU  |  Intel Xeon E5-2695 V4
CPU  |  Intel Xeon E5-2697 V2
CPU  |  Intel Xeon E5-2697 V3
CPU  |  Intel Xeon E5-2697 V4
CPU  |  Intel Xeon E5-2698 V3
CPU  |  Intel Xeon E5-2698 V4
CPU  |  Intel Xeon E5-2699 V3
CPU  |  Intel Xeon E5-2699 V4
CPU  |  Intel Xeon E5-4620
CPU  |  Intel Xeon E5-4650
GPU  |  AMD FireGL V7300
GPU  |  AMD FirePro 2270
GPU  |  AMD FirePro 2450
GPU  |  AMD FirePro 2460
GPU  |  AMD FirePro R5000
GPU  |  AMD FirePro RG220A
GPU  |  AMD FirePro S10000
GPU  |  AMD FirePro S7000
GPU  |  AMD FirePro S9000
GPU  |  AMD FirePro S9050
GPU  |  AMD FirePro S9150
GPU  |  AMD FirePro V3800
GPU  |  AMD FirePro V3900
GPU  |  AMD FirePro V4900
GPU  |  AMD FirePro V5700
GPU  |  AMD FirePro V5800
GPU  |  AMD FirePro V5900
GPU  |  AMD FirePro V7750
GPU  |  AMD FirePro V7900
GPU  |  AMD FirePro V7900 SDI
GPU  |  AMD FirePro V8750
GPU  |  AMD FirePro V8800
GPU  |  AMD FirePro V9800
GPU  |  AMD FirePro W2100
GPU  |  AMD FirePro W4100
GPU  |  AMD FirePro W4300
GPU  |  AMD FirePro W5000
GPU  |  AMD FirePro W5100
GPU  |  AMD FirePro W600
GPU  |  AMD FirePro W7000
GPU  |  AMD FirePro W7100
GPU  |  AMD FirePro W8000
GPU  |  AMD FirePro W8100
GPU  |  AMD FirePro W9000
GPU  |  AMD FirePro W9100
GPU  |  AMD Radeon 9550
GPU  |  AMD Radeon HD 3450
GPU  |  AMD Radeon HD 4350
GPU  |  AMD Radeon HD 4550
GPU  |  AMD Radeon HD 4650
GPU  |  AMD Radeon HD 4670
GPU  |  AMD Radeon HD 4670 X2
GPU  |  AMD Radeon HD 4830
GPU  |  AMD Radeon HD 4850
GPU  |  AMD Radeon HD 4870
GPU  |  AMD Radeon HD 4890
GPU  |  AMD Radeon HD 5450
GPU  |  AMD Radeon HD 5550
GPU  |  AMD Radeon HD 5570
GPU  |  AMD Radeon HD 5670
GPU  |  AMD Radeon HD 5750
GPU  |  AMD Radeon HD 5770
GPU  |  AMD Radeon HD 5830
GPU  |  AMD Radeon HD 5850
GPU  |  AMD Radeon HD 5870
GPU  |  AMD Radeon HD 5870 X2
GPU  |  AMD Radeon HD 5970
GPU  |  AMD Radeon HD 6450
GPU  |  AMD Radeon HD 6570
GPU  |  AMD Radeon HD 6670
GPU  |  AMD Radeon HD 6750
GPU  |  AMD Radeon HD 6770
GPU  |  AMD Radeon HD 6790
GPU  |  AMD Radeon HD 6850
GPU  |  AMD Radeon HD 6870
GPU  |  AMD Radeon HD 6870 X2
GPU  |  AMD Radeon HD 6950
GPU  |  AMD Radeon HD 6970
GPU  |  AMD Radeon HD 6990
GPU  |  AMD Radeon HD 7750
GPU  |  AMD Radeon HD 7770
GPU  |  AMD Radeon HD 7770 GHz Edition
GPU  |  AMD Radeon HD 7790
GPU  |  AMD Radeon HD 7850
GPU  |  AMD Radeon HD 7870
GPU  |  AMD Radeon HD 7870 GHz Edition
GPU  |  AMD Radeon HD 7870 XT
GPU  |  AMD Radeon HD 7950
GPU  |  AMD Radeon HD 7970
GPU  |  AMD Radeon HD 7970 GHz Edition
GPU  |  AMD Radeon HD 7990
GPU  |  AMD Radeon PRO W6400
GPU  |  AMD Radeon PRO W6600
GPU  |  AMD Radeon PRO W6800
GPU  |  AMD Radeon PRO W7500
GPU  |  AMD Radeon PRO W7600
GPU  |  AMD Radeon PRO W7700
GPU  |  AMD Radeon PRO W7800
GPU  |  AMD Radeon PRO W7900
GPU  |  AMD Radeon Pro Duo
GPU  |  AMD Radeon Pro Duo Polaris
GPU  |  AMD Radeon Pro VII
GPU  |  AMD Radeon Pro W5500
GPU  |  AMD Radeon Pro W5700
GPU  |  AMD Radeon Pro WX 2100
GPU  |  AMD Radeon Pro WX 3100
GPU  |  AMD Radeon Pro WX 3200
GPU  |  AMD Radeon Pro WX 4100
GPU  |  AMD Radeon Pro WX 5100
GPU  |  AMD Radeon Pro WX 7100
GPU  |  AMD Radeon Pro WX 8200
GPU  |  AMD Radeon Pro WX 9100
GPU  |  AMD Radeon R5 220
GPU  |  AMD Radeon R5 230
GPU  |  AMD Radeon R7 240
GPU  |  AMD Radeon R7 250
GPU  |  AMD Radeon R7 250X
GPU  |  AMD Radeon R7 260
GPU  |  AMD Radeon R7 260X
GPU  |  AMD Radeon R7 265
GPU  |  AMD Radeon R7 350
GPU  |  AMD Radeon R7 360
GPU  |  AMD Radeon R7 370
GPU  |  AMD Radeon R9 270
GPU  |  AMD Radeon R9 270X
GPU  |  AMD Radeon R9 280
GPU  |  AMD Radeon R9 280X
GPU  |  AMD Radeon R9 285
GPU  |  AMD Radeon R9 290
GPU  |  AMD Radeon R9 290X
GPU  |  AMD Radeon R9 295X2
GPU  |  AMD Radeon R9 380
GPU  |  AMD Radeon R9 380X
GPU  |  AMD Radeon R9 390
GPU  |  AMD Radeon R9 390X
GPU  |  AMD Radeon R9 390X2
GPU  |  AMD Radeon R9 Fury
GPU  |  AMD Radeon R9 Fury X
GPU  |  AMD Radeon R9 Nano
GPU  |  AMD Radeon RX 460
GPU  |  AMD Radeon RX 470
GPU  |  AMD Radeon RX 480
GPU  |  AMD Radeon RX 550 - 512
GPU  |  AMD Radeon RX 550 - 640
GPU  |  AMD Radeon RX 5500 XT
GPU  |  AMD Radeon RX 560 - 1024
GPU  |  AMD Radeon RX 560 - 896
GPU  |  AMD Radeon RX 5600 XT
GPU  |  AMD Radeon RX 570
GPU  |  AMD Radeon RX 5700
GPU  |  AMD Radeon RX 5700 XT
GPU  |  AMD Radeon RX 580
GPU  |  AMD Radeon RX 590
GPU  |  AMD Radeon RX 6400
GPU  |  AMD Radeon RX 6500 XT
GPU  |  AMD Radeon RX 6600
GPU  |  AMD Radeon RX 6600 XT
GPU  |  AMD Radeon RX 6650 XT
GPU  |  AMD Radeon RX 6700
GPU  |  AMD Radeon RX 6700 XT
GPU  |  AMD Radeon RX 6750 XT
GPU  |  AMD Radeon RX 6800
GPU  |  AMD Radeon RX 6800 XT
GPU  |  AMD Radeon RX 6900 XT
GPU  |  AMD Radeon RX 6950 XT
GPU  |  AMD Radeon RX 7600
GPU  |  AMD Radeon RX 7600 XT
GPU  |  AMD Radeon RX 7700 XT
GPU  |  AMD Radeon RX 7800 XT
GPU  |  AMD Radeon RX 7900 GRE
GPU  |  AMD Radeon RX 7900 XT
GPU  |  AMD Radeon RX 7900 XTX
GPU  |  AMD Radeon RX 9060 XT
GPU  |  AMD Radeon RX 9070
GPU  |  AMD Radeon RX 9070 XT
GPU  |  AMD Radeon RX VEGA 56
GPU  |  AMD Radeon RX VEGA 64
GPU  |  AMD Radeon VII
GPU  |  AMD Vega Frontier Edition
GPU  |  AMD Vega Frontier Edition Liquid
GPU  |  NVIDIA GeForce 210
GPU  |  NVIDIA GeForce 7200 GS
GPU  |  NVIDIA GeForce 8400 GS
GPU  |  NVIDIA GeForce 8500 GT
GPU  |  NVIDIA GeForce 9400 GT
GPU  |  NVIDIA GeForce 9500 GT
GPU  |  NVIDIA GeForce 9600 GSO
GPU  |  NVIDIA GeForce 9600 GT
GPU  |  NVIDIA GeForce 9800 GT
GPU  |  NVIDIA GeForce 9800 GTX+
GPU  |  NVIDIA GeForce FX 5200
GPU  |  NVIDIA GeForce GT 1030
GPU  |  NVIDIA GeForce GT 1030 DDR4
GPU  |  NVIDIA GeForce GT 220
GPU  |  NVIDIA GeForce GT 430
GPU  |  NVIDIA GeForce GT 440
GPU  |  NVIDIA GeForce GT 520
GPU  |  NVIDIA GeForce GT 610
GPU  |  NVIDIA GeForce GT 620
GPU  |  NVIDIA GeForce GT 630
GPU  |  NVIDIA GeForce GT 640
GPU  |  NVIDIA GeForce GT 710
GPU  |  NVIDIA GeForce GT 720
GPU  |  NVIDIA GeForce GT 730
GPU  |  NVIDIA GeForce GT 740
GPU  |  NVIDIA GeForce GTS 250
GPU  |  NVIDIA GeForce GTS 450
GPU  |  NVIDIA GeForce GTX 1050
GPU  |  NVIDIA GeForce GTX 1050 Ti
GPU  |  NVIDIA GeForce GTX 1060 3GB
GPU  |  NVIDIA GeForce GTX 1060 6GB
GPU  |  NVIDIA GeForce GTX 1070
GPU  |  NVIDIA GeForce GTX 1070 Ti
GPU  |  NVIDIA GeForce GTX 1080
GPU  |  NVIDIA GeForce GTX 1080 Ti
GPU  |  NVIDIA GeForce GTX 1630
GPU  |  NVIDIA GeForce GTX 1650 G5
GPU  |  NVIDIA GeForce GTX 1650 G6
GPU  |  NVIDIA GeForce GTX 1650 SUPER
GPU  |  NVIDIA GeForce GTX 1660
GPU  |  NVIDIA GeForce GTX 1660 SUPER
GPU  |  NVIDIA GeForce GTX 1660 Ti
GPU  |  NVIDIA GeForce GTX 260
GPU  |  NVIDIA GeForce GTX 275
GPU  |  NVIDIA GeForce GTX 285
GPU  |  NVIDIA GeForce GTX 295
GPU  |  NVIDIA GeForce GTX 460
GPU  |  NVIDIA GeForce GTX 460 SE
GPU  |  NVIDIA GeForce GTX 460 X2
GPU  |  NVIDIA GeForce GTX 465
GPU  |  NVIDIA GeForce GTX 470
GPU  |  NVIDIA GeForce GTX 480
GPU  |  NVIDIA GeForce GTX 550 Ti
GPU  |  NVIDIA GeForce GTX 560
GPU  |  NVIDIA GeForce GTX 560 SE
GPU  |  NVIDIA GeForce GTX 560 Ti
GPU  |  NVIDIA GeForce GTX 560 Ti 448
GPU  |  NVIDIA GeForce GTX 560 Ti X2
GPU  |  NVIDIA GeForce GTX 570
GPU  |  NVIDIA GeForce GTX 580
GPU  |  NVIDIA GeForce GTX 580 X2
GPU  |  NVIDIA GeForce GTX 590
GPU  |  NVIDIA GeForce GTX 650
GPU  |  NVIDIA GeForce GTX 650 Ti
GPU  |  NVIDIA GeForce GTX 650 Ti Boost
GPU  |  NVIDIA GeForce GTX 660
GPU  |  NVIDIA GeForce GTX 660 Ti
GPU  |  NVIDIA GeForce GTX 670
GPU  |  NVIDIA GeForce GTX 680
GPU  |  NVIDIA GeForce GTX 690
GPU  |  NVIDIA GeForce GTX 750
GPU  |  NVIDIA GeForce GTX 750 Ti
GPU  |  NVIDIA GeForce GTX 760
GPU  |  NVIDIA GeForce GTX 760 X2
GPU  |  NVIDIA GeForce GTX 770
GPU  |  NVIDIA GeForce GTX 780
GPU  |  NVIDIA GeForce GTX 780 Ti
GPU  |  NVIDIA GeForce GTX 950
GPU  |  NVIDIA GeForce GTX 950 75W
GPU  |  NVIDIA GeForce GTX 960
GPU  |  NVIDIA GeForce GTX 970
GPU  |  NVIDIA GeForce GTX 980
GPU  |  NVIDIA GeForce GTX 980 Ti
GPU  |  NVIDIA GeForce GTX Titan
GPU  |  NVIDIA GeForce GTX Titan Black
GPU  |  NVIDIA GeForce GTX Titan X
GPU  |  NVIDIA GeForce GTX Titan Z
GPU  |  NVIDIA GeForce RTX 2060
GPU  |  NVIDIA GeForce RTX 2060 12GB
GPU  |  NVIDIA GeForce RTX 2060 SUPER
GPU  |  NVIDIA GeForce RTX 2070
GPU  |  NVIDIA GeForce RTX 2070 SUPER
GPU  |  NVIDIA GeForce RTX 2080
GPU  |  NVIDIA GeForce RTX 2080 SUPER
GPU  |  NVIDIA GeForce RTX 2080 Ti
GPU  |  NVIDIA GeForce RTX 3050 6GB
GPU  |  NVIDIA GeForce RTX 3050 8GB
GPU  |  NVIDIA GeForce RTX 3060 12GB
GPU  |  NVIDIA GeForce RTX 3060 8GB
GPU  |  NVIDIA GeForce RTX 3060 Ti
GPU  |  NVIDIA GeForce RTX 3060 Ti LHR
GPU  |  NVIDIA GeForce RTX 3070
GPU  |  NVIDIA GeForce RTX 3070 LHR
GPU  |  NVIDIA GeForce RTX 3070 Ti
GPU  |  NVIDIA GeForce RTX 3080 10GB
GPU  |  NVIDIA GeForce RTX 3080 10GB LHR
GPU  |  NVIDIA GeForce RTX 3080 12GB LHR
GPU  |  NVIDIA GeForce RTX 3080 Ti
GPU  |  NVIDIA GeForce RTX 3090
GPU  |  NVIDIA GeForce RTX 3090 Ti
GPU  |  NVIDIA GeForce RTX 4060
GPU  |  NVIDIA GeForce RTX 4060 Ti
GPU  |  NVIDIA GeForce RTX 4070
GPU  |  NVIDIA GeForce RTX 4070 SUPER
GPU  |  NVIDIA GeForce RTX 4070 Ti
GPU  |  NVIDIA GeForce RTX 4070 Ti SUPER
GPU  |  NVIDIA GeForce RTX 4080
GPU  |  NVIDIA GeForce RTX 4080 SUPER
GPU  |  NVIDIA GeForce RTX 4090
GPU  |  NVIDIA GeForce RTX 5050
GPU  |  NVIDIA GeForce RTX 5060
GPU  |  NVIDIA GeForce RTX 5060 Ti
GPU  |  NVIDIA GeForce RTX 5070
GPU  |  NVIDIA GeForce RTX 5070 Ti
GPU  |  NVIDIA GeForce RTX 5080
GPU  |  NVIDIA GeForce RTX 5090
GPU  |  NVIDIA NVS 810
GPU  |  NVIDIA Quadro 2000D
GPU  |  NVIDIA Quadro 400
GPU  |  NVIDIA Quadro 4000
GPU  |  NVIDIA Quadro 410
GPU  |  NVIDIA Quadro 5000
GPU  |  NVIDIA Quadro 6000
GPU  |  NVIDIA Quadro FX 1800
GPU  |  NVIDIA Quadro GP100
GPU  |  NVIDIA Quadro GV100
GPU  |  NVIDIA Quadro K1200
GPU  |  NVIDIA Quadro K2000
GPU  |  NVIDIA Quadro K2000D
GPU  |  NVIDIA Quadro K2200
GPU  |  NVIDIA Quadro K4000
GPU  |  NVIDIA Quadro K4000M
GPU  |  NVIDIA Quadro K420
GPU  |  NVIDIA Quadro K4200
GPU  |  NVIDIA Quadro K5000
GPU  |  NVIDIA Quadro K5200
GPU  |  NVIDIA Quadro K600
GPU  |  NVIDIA Quadro K6000
GPU  |  NVIDIA Quadro K620
GPU  |  NVIDIA Quadro M2000
GPU  |  NVIDIA Quadro M4000
GPU  |  NVIDIA Quadro M5000
GPU  |  NVIDIA Quadro M6000
GPU  |  NVIDIA Quadro NVS 295
GPU  |  NVIDIA Quadro NVS 420
GPU  |  NVIDIA Quadro NVS 450
GPU  |  NVIDIA Quadro P1000
GPU  |  NVIDIA Quadro P2000
GPU  |  NVIDIA Quadro P2200
GPU  |  NVIDIA Quadro P400
GPU  |  NVIDIA Quadro P4000
GPU  |  NVIDIA Quadro P5000
GPU  |  NVIDIA Quadro P600
GPU  |  NVIDIA Quadro P6000
GPU  |  NVIDIA Quadro P620
GPU  |  NVIDIA Quadro RTX 4000
GPU  |  NVIDIA Quadro RTX 5000
GPU  |  NVIDIA Quadro RTX 6000
GPU  |  NVIDIA Quadro RTX 8000
GPU  |  NVIDIA RTX 2000 Ada Generation
GPU  |  NVIDIA RTX 2000E Ada Generation
GPU  |  NVIDIA RTX 4000 Ada Generation
GPU  |  NVIDIA RTX 4000 SFF Ada Generation
GPU  |  NVIDIA RTX 4500 Ada Generation
GPU  |  NVIDIA RTX 5000 Ada Generation
GPU  |  NVIDIA RTX 6000 Ada Generation
GPU  |  NVIDIA RTX A1000
GPU  |  NVIDIA RTX A2000 12GB
GPU  |  NVIDIA RTX A2000 6GB
GPU  |  NVIDIA RTX A400
GPU  |  NVIDIA RTX A4000
GPU  |  NVIDIA RTX A4500
GPU  |  NVIDIA RTX A5000
GPU  |  NVIDIA RTX A5500
GPU  |  NVIDIA RTX A6000
GPU  |  NVIDIA T1000 4GB
GPU  |  NVIDIA T1000 8GB
GPU  |  NVIDIA T400  2GB
GPU  |  NVIDIA T400 4GB
GPU  |  NVIDIA T600
GPU  |  NVIDIA TITAN RTX
GPU  |  NVIDIA Titan V
GPU  |  NVIDIA Titan X (Pascal)
GPU  |  NVIDIA Titan Xp".Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
 EventHandler filter=delegate{
 string[] words=query.Text.Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
 list.BeginUpdate();list.Items.Clear();
 foreach(string row in rows){
 if(group.SelectedIndex>0&&!row.StartsWith(group.Text))continue;
 bool ok=true;
 foreach(string word in words)if(row.IndexOf(word,StringComparison.OrdinalIgnoreCase)<0){ok=false;break;}
 if(ok)list.Items.Add(row);
 }
 list.EndUpdate();count.Text="Найдено: "+list.Items.Count+" из "+rows.Length+"   •   Выбор модели не меняет настройки.";
 };
 query.TextChanged+=filter;group.SelectedIndexChanged+=filter;group.SelectedIndex=0;
 f.ActiveControl=query;f.ShowDialog(this);
 }
 }
 CheckBox autoBox;
 string off=Path.Combine(dir,"cs2-auto.off");
 bool waitingCS;
 bool EnabledCS(){try{return File.Exists(off)&&File.ReadAllText(off)=="on";}catch{return false;}}
 void DisableCS(){
 File.WriteAllText(off,"off");waitingCS=false;
 if(autoBox!=null&&autoBox.Checked)autoBox.Checked=false;
 status.Text="Автонастройка CS2 отключена.";
 }
 bool RunningCS(){
 var list=Process.GetProcessesByName("cs2");
 foreach(var p in list)p.Dispose();
 return list.Length>0;
 }
 void AutoCS(){
 try{
 if(!EnabledCS())return;
 waitingCS=RunningCS();
 if(waitingCS){status.Text="CS2 открыта • профиль применится после выхода.";return;}
 string steam=Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null));
 if(String.IsNullOrEmpty(steam))steam=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
 string root=Path.Combine(steam,"userdata");
 if(!Directory.Exists(root)){status.Text="CS2 • не найдена папка Steam userdata.";return;}
 object user=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",null);
 uint id=user is int?unchecked((uint)(int)user):0;
 string found=null;
 foreach(string folder in Directory.GetDirectories(root)){
 string account=Path.GetFileName(folder);
 if(!Regex.IsMatch(account,@"^[1-9][0-9]*$")||(id!=0&&account!=id.ToString()))continue;
 string file=Path.Combine(folder,@"730\local\cfg\cs2_video.txt");
 if(!File.Exists(file))continue;
 if(found!=null){status.Text="CS2 • несколько профилей. Войди в Steam и перезапусти Nexus.";return;}
 found=file;
 }
 if(found==null){status.Text="CS2 • файл настроек не найден. Запусти игру и выйди из неё.";return;}
 Tune(2,false,found);
 }catch(Exception err){status.Text="CS2 • "+err.Message;}
 }
 void Tune(int level,bool undo,string target=null){
 try{
 using(var d=new OpenFileDialog()){
 d.Filter="Настройки игры|cs2_video.txt;GameUserSettings.ini;settings.xml";
 bool automatic=target!=null;
 if(!automatic&&d.ShowDialog()!=DialogResult.OK)return;
 string f=target??d.FileName, b=f+".nexus-bak";
 string n=Path.GetFileName(f).ToLowerInvariant(), path=f.ToLowerInvariant();
 bool cs=n=="cs2_video.txt", gta=n=="settings.xml"&&path.Contains(@"\gta v\");
 bool ini=n=="gameusersettings.ini"&&(path.Contains(@"\tslgame\")||path.Contains(@"\valorant\"));
 if(!cs&&!gta&&!ini)throw new Exception("Не распознана папка игры.");
 if(!automatic)foreach(string name in names)if(Process.GetProcessesByName(name).Length>0)throw new Exception("Закрой поддерживаемые игры.");
 if(undo){
 if(!File.Exists(b))throw new Exception("Нет копии.");
 if(MessageBox.Show("Заменить текущие настройки исходной копией? Более поздние изменения будут потеряны.","Nexus",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 if(cs)DisableCS();
 File.Replace(b,f,null);status.Text="Графика восстановлена.";return;
 }
 if(!automatic&&File.Exists(b))throw new Exception("Уже есть копия. Сначала верни исходные настройки.");
 var enc=new System.Text.UTF8Encoding(false,true);
 string old=enc.GetString(File.ReadAllBytes(f)),s=old;
 string[] keys=cs?new[]{"shaderquality","r_ssao","r_texturefilteringquality"}:gta?new[]{"TextureQuality","ShadowQuality","ReflectionQuality"}:new[]{"TextureQuality","ShadowQuality","EffectsQuality"};
 int[] vals=cs?new[]{level>=2?1:0,level>=2?1:0,new[]{0,2,4,5}[level]}:new[]{gta?Math.Min(level,2):level,Math.Max(0,level-1),Math.Max(0,level-1)};
 string changes="";
 for(int i=0;i<keys.Length;i++){
 string k=keys[i];
 string pattern=cs?"(?m)^([ \\t]*\"setting\\."+k+"\"[ \\t]+\")([0-9]+)(?=\")":gta?"(<"+k+"\\s+value=\" )([0-9]+)(?=\")".Replace(" ",""):@"(?m)^([ \t]*sg\."+k+@"[ \t]*=[ \t]*)([0-9]+)(?=[ \t]*\r?$)";
 var matches=Regex.Matches(s,pattern);
 if(matches.Count!=1)continue;
 var g=matches[0].Groups[2];
 if(g.Value==vals[i].ToString())continue;
 changes+=k+"   "+g.Value+" → "+vals[i]+"\n";
 s=s.Remove(g.Index,g.Length).Insert(g.Index,vals[i].ToString());
 }
 if(old==s)throw new Exception("Нет изменений. Параметры совпадают или формат не поддерживается.");
 if(!automatic&&MessageBox.Show(f+"\n"+changes+"Применить?","Nexus GPU",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 string tmp=f+"."+Guid.NewGuid()+".tmp";
 try{File.WriteAllBytes(tmp,enc.GetBytes(s));if(enc.GetString(File.ReadAllBytes(f))!=old)throw new Exception("Файл изменился.");if(cs&&RunningCS()){waitingCS=true;return;}
 if(cs&&!automatic)DisableCS();
 if(automatic&&File.Exists(b)){
 string prior=enc.GetString(File.ReadAllBytes(b));
 if(!prior.Contains("setting."))throw new Exception("Проверь резервную копию CS2.");
 File.Replace(tmp,f,null);
 }else File.Replace(tmp,f,b);}
 finally{if(File.Exists(tmp))File.Delete(tmp);}
 status.Text="Графика обновлена • "+n;Log(changes);
 }}catch(Exception ex){status.Text=ex.Message;}
 }
 string FindUtility(int i){
 string[][] paths={
 new[]{@"NVIDIA Corporation\NVIDIA app\CEF\NVIDIA app.exe",@"NVIDIA Corporation\NVIDIA app\NVIDIA app.exe"},
 new[]{@"AMD\CNext\CNext\RadeonSoftware.exe"},
 new[]{@"MSI Afterburner\MSIAfterburner.exe"},
 new[]{@"RivaTuner Statistics Server\RTSS.exe"},
 new[]{@"Intel\Intel(R) Extreme Tuning Utility\Client\XtuUiLauncher.exe",@"Intel\Intel(R) Extreme Tuning Utility\Client\XtuUi.exe"}};
 foreach(string root in new[]{Environment.GetEnvironmentVariable("ProgramW6432"),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)}){
 if(String.IsNullOrEmpty(root))continue;
 foreach(string path in paths[i]){
 string file=Path.Combine(root,path);
 if(File.Exists(file))return file;
 }}
 return null;
 }
 bool installing;
 Button[] shortcuts=new Button[5];
 string[] apps={"NVIDIA App","AMD Adrenalin","MSI Afterburner","RivaTuner (RTSS)","Intel XTU"};
 void RefreshApps(){
 for(int i=2;i<=3;i++){
 shortcuts[i].Enabled=!installing;
 shortcuts[i].Text=(FindUtility(i)==null?"+ ":"")+apps[i];
 }
 }
 void Launch(int i){
 try{
 string file=FindUtility(i);
 if(file!=null){Process.Start(new ProcessStartInfo(file){WorkingDirectory=Path.GetDirectoryName(file),UseShellExecute=true});return;}
 if(i!=2&&i!=3){status.Text="Утилита не найдена в стандартных папках.";return;}
 if(installing)return;
 string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe");
 if(!File.Exists(exe)){status.Text="WinGet не найден. Установи или обнови «Установщик приложений» в Microsoft Store.";return;}
 string package=i==2?"Guru3D.Afterburner":"Guru3D.RTSS";
 ProcessStartInfo start=new ProcessStartInfo(exe,"install --exact --source winget --id "+package+" --silent --no-upgrade");
 start.UseShellExecute=true;
 installing=true;RefreshApps();
 status.Text="Установка "+apps[i]+" через WinGet. Проверь запросы Windows и условия в окне установки.";
 ThreadPool.QueueUserWorkItem(delegate(object state){
 string result;
 try{
 using(Process proc=Process.Start(start)){
 proc.WaitForExit();
 result=FindUtility(i)!=null?apps[i]+" доступна. Нажми ещё раз для запуска.":apps[i]+" не найдена в стандартных папках. Код WinGet: 0x"+proc.ExitCode.ToString("X8");
 }
 }catch(Exception err){result=err.Message;}
 try{BeginInvoke((Action)delegate{installing=false;RefreshApps();status.Text=result;});}catch(InvalidOperationException){}
 });
 }catch(Exception err){installing=false;RefreshApps();status.Text=err.Message;}
 }
 void Side(){
 Panel p=new Panel{Bounds=new Rectangle(24,75,526,345),BackColor=Color.FromArgb(26,28,34)};
 body.Controls.Add(p);
 B(p,"Каталог процессоров и видеокарт",0,5,520,Hardware);
 L(p,"Дополнительные приложения",0,67,500,28,11);
 for(int k=0;k<apps.Length;k++){int id=k;B(p,apps[k],(k%2)*264,110+(k/2)*55,k==4?520:256,delegate{Launch(id);});shortcuts[k]=(Button)p.Controls[p.Controls.Count-1];}
 RefreshApps();
 L(p,"+ установить через WinGet   /   без + открыть",0,290,510,30,10);
 }
 Nexus(){
 Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 report.SetBounds(24,128,535,115);report.ForeColor=accent;report.Text="Запусти тест до и после изменений.";
 Directory.CreateDirectory(dir);
 Text="Nexus Gaming Edition 0.16.1";ClientSize=new Size(1064,698);StartPosition=FormStartPosition.CenterScreen;AutoScroll=true;DoubleBuffered=true;
 Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(12,13,19);
 body.Bounds=new Rectangle(346,93,575,426);body.BackColor=Color.FromArgb(24,25,34);Controls.Add(body);
 body.ControlAdded+=delegate(object src,ControlEventArgs e){
 ComboBox cb=e.Control as ComboBox;
 if(cb!=null){cb.FlatStyle=FlatStyle.Flat;cb.BackColor=Color.FromArgb(43,46,54);cb.ForeColor=Color.White;}
 };
 status=L(this,"Профиль не активен",206,537,575,112,10);
 status.BackColor=Color.FromArgb(26,29,35);status.Padding=new Padding(17,14,12,0);status.ForeColor=accent;status.TextChanged+=delegate{Log(status.Text);};
 string[] nav={"Обзор","Игры","Windows","Мониторинг","Откат","Сеть","Журнал","Графика","Connect","Память","Утилиты","История FPS","Настройки"};
 int[] order={0,1,7,9,3,11,2,5,10,8,4,6,12};
 for(int j=0;j<order.Length;j++){
 int index=order[j];B(this,"   "+nav[index],9,70+j*43,193,delegate{Page(index);});
 var btn=(Button)Controls[Controls.Count-1];btn.Tag=index;btn.Height=39;btn.Font=new Font("Segoe UI",11);btn.TextAlign=ContentAlignment.MiddleLeft;
 btn.Paint+=delegate(object sender,PaintEventArgs e){DrawIcon(e.Graphics,index,btn.BackColor==purple);};
 btn.Padding=new Padding(30,0,0,0);
 }
 games.Items.AddRange(new[]{"Counter-Strike 2","PUBG","Valorant","GTA V Legacy","GTA V Enhanced","Все поддерживаемые игры"});
 mode.Items.AddRange(new[]{"Максимальный FPS","Стабильность","Минимальная задержка"});
 games.SetBounds(24,78,500,32);mode.SetBounds(24,124,500,32);
 games.DropDownStyle=mode.DropDownStyle=ComboBoxStyle.DropDownList;
 games.SelectedIndex=mode.SelectedIndex=0;
 hint.SetBounds(24,173,515,68);hint.ForeColor=accent;
 mode.SelectedIndexChanged+=delegate{Hint();};
 stats.SetBounds(24,90,510,280);stats.ForeColor=Color.White;stats.Font=new Font("Segoe UI",14);
 tick.Interval=2000;tick.Tick+=delegate{
 Scan();
 try{if(EnabledCS()){if(RunningCS())waitingCS=true;else if(waitingCS)AutoCS();}}catch(Exception err){Log(err.Message);}
 if(Visible&&WindowState!=FormWindowState.Minimized){if(stats.Parent==body)UpdateStats();RefreshMemory();Sample();}
 };
 InitTray();
 if(File.Exists(backup))Restore();
 Shown+=delegate{AutoCS();Sample();};
 BuildHome();Page(0);tick.Start();
 }

 static EventWaitHandle reopen;
 static bool quiet;
 NotifyIcon trayIcon;
 bool exiting, notified;
 void OpenNexus(){
  if(exiting||IsDisposed)return;
  ShowInTaskbar=true;Opacity=1;
  if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
  Show();Activate();BringToFront();
 }
 void InitTray(){
  var menu=new ContextMenuStrip();
  menu.Items.Add("Открыть Nexus Gaming Edition 0.16.1",null,delegate{OpenNexus();});
  menu.Items.Add("Скрыть оверлей",null,delegate{StopHud();});
  menu.Items.Add("Выход",null,delegate{exiting=true;Close();});
  trayIcon=new NotifyIcon{Icon=this.Icon??SystemIcons.Application,Text="Nexus Gaming Edition 0.16.1",ContextMenuStrip=menu,Visible=true};
  trayIcon.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)OpenNexus();};
  if(quiet){
   ShowInTaskbar=false;Opacity=0;
   Shown+=delegate{Hide();Opacity=1;};
  }
  FormClosing+=delegate(object sender,FormClosingEventArgs e){
   if(!exiting&&e.CloseReason==CloseReason.UserClosing){
    e.Cancel=true;Hide();
    if(!notified){notified=true;trayIcon.ShowBalloonTip(3000,"Nexus Gaming Edition 0.16.1","Чтобы завершить работу, выберите «Выход» в меню значка.",ToolTipIcon.Info);}
    return;
   }
   exiting=true;tick.Stop();StopAuto();
  };
  FormClosed+=delegate{StopHud();trayIcon.Visible=false;trayIcon.Dispose();menu.Dispose();};
  tick.Tick+=delegate{if(reopen.WaitOne(0))OpenNexus();};
 }
 [STAThread] static void Main(string[] args){
 if(args.Length==1&&args[0]=="--flush-file-cache"){Environment.ExitCode=FlushOnce();return;}
 quiet=Array.IndexOf(args,"--tray")>=0;
 using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\NexusPreviewOpen0141"))
 using(var m=new Mutex(false,@"Local\NexusOptimizer01")){
 reopen=signal;
 try{if(!m.WaitOne(0)){if(!quiet)signal.Set();return;}}catch(AbandonedMutexException){}
 Application.EnableVisualStyles();Application.Run(new Nexus());
 GC.KeepAlive(m);
 }}
}
