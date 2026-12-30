using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
[assembly:System.Reflection.AssemblyFileVersion("0.16.1.1")]
[assembly:System.Reflection.AssemblyProduct("Nexus Gaming Edition")]
[assembly:System.Reflection.AssemblyTitle("Nexus Gaming Edition 0.16.1")]
[assembly:System.Reflection.AssemblyInformationalVersion("0.16.1")]
partial class Nexus{
 static Color accent=Color.FromArgb(196,149,255);
 bool allowPriority=true;
 int motion=LoadNumber("motion",2);
 static int LoadNumber(string key,int fallback){
 try{int n=int.Parse(File.ReadAllText(Path.Combine(dir,key+".txt")));return n>=0&&n<=fallback?n:fallback;}catch{return fallback;}
 }
 int ReadFlags(int i){return LoadNumber("profile-"+names[i],7);}
 void WriteNumber(string key,int value){
 try{File.WriteAllText(Path.Combine(dir,key+".txt"),value.ToString());}
 catch(Exception e){status.Text=e.Message;}
 }
 void DrawIcon(Graphics g,int i,bool active){
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var p=new Pen(active?accent:Color.Silver,1.5f)){
 if(active)g.DrawLine(p,2,7,2,33);
 g.TranslateTransform(13,12);
 switch(i){
 case 0:for(int j=0;j<4;j++)g.DrawRectangle(p,9*(j%2),9*(j/2),6,6);break;
 case 1:g.DrawEllipse(p,0,1,16,14);g.DrawLine(p,3,8,7,8);g.DrawLine(p,5,6,5,10);g.DrawEllipse(p,10,7,2,2);break;
 case 2:g.DrawRectangle(p,1,1,14,14);g.DrawLine(p,8,1,8,15);g.DrawLine(p,1,8,15,8);break;
 case 3:g.DrawLines(p,new[]{new Point(0,9),new Point(4,9),new Point(7,2),new Point(10,14),new Point(13,9),new Point(16,9)});break;
 case 4:g.DrawArc(p,1,1,14,14,200,290);g.DrawLine(p,0,6,0,0);g.DrawLine(p,0,6,6,6);break;
 case 5:for(int j=0;j<3;j++)g.DrawArc(p,j*3,2+j*3,16-j*6,16-j*6,215,110);break;
 case 6:for(int j=0;j<3;j++)g.DrawLine(p,1,3+j*5,15,3+j*5);break;
 case 7:g.DrawRectangle(p,0,1,16,11);g.DrawLine(p,8,12,8,15);g.DrawLine(p,4,15,12,15);break;
 case 8:g.DrawEllipse(p,0,2,10,9);g.DrawEllipse(p,6,6,10,9);break;
 case 9:g.DrawRectangle(p,0,4,16,8);for(int j=2;j<16;j+=4)g.DrawLine(p,j,12,j,15);break;
 case 10:g.DrawRectangle(p,0,4,16,11);g.DrawRectangle(p,5,1,6,3);g.DrawLine(p,0,9,16,9);break;
 case 11:for(int j=0;j<3;j++)g.DrawRectangle(p,1+j*6,10-j*4,3,5+j*4);break;
 default:g.DrawEllipse(p,1,1,14,14);g.DrawEllipse(p,6,6,4,4);break;
 }g.ResetTransform();}
 }
 void ProfileControls(){
 var opts=new CheckBox[3];bool loading=false;
 string[] labels={"Высокая производительность • питание","Приоритет игры выше обычного","При записи через OBS сохранять обычный приоритет"};
 for(int k=0;k<3;k++){
 var c=opts[k]=new CheckBox{Bounds=new Rectangle(24,118+k*33,524,32),Text=labels[k],ForeColor=Color.White};body.Controls.Add(c);
 c.CheckedChanged+=delegate{int i=games.SelectedIndex;if(loading||i<0||i>=names.Length)return;
 int flags=0;for(int j=0;j<3;j++)if(opts[j].Checked)flags|=1<<j;
 status.Text="Профиль сохранён для "+games.Text+". Для активной игры повторно включите авто.";WriteNumber("profile-"+names[i],flags);};
 }
 Action fill=delegate{loading=true;int i=games.SelectedIndex;bool one=i>=0&&i<names.Length;int v=one?ReadFlags(i):0;
 for(int k=0;k<3;k++){opts[k].Enabled=one;opts[k].Checked=(v&(1<<k))!=0;}loading=false;};
 EventHandler changed=delegate{fill();};games.SelectedIndexChanged+=changed;
 EventHandler detach=null;detach=delegate{if(games.Parent==null){games.SelectedIndexChanged-=changed;games.ParentChanged-=detach;}};games.ParentChanged+=detach;
 fill();
 B(body,"Показать оверлей",24,228,249,StartHud);
 B(body,"Скрыть оверлей",283,228,257,StopHud);
 L(body,"Настройки сохраняются отдельно для каждой игры. Авто использует их при запуске игры и возвращает изменения при выходе.",24,278,522,59,9);
 }
 string RecordPath{get{return Path.Combine(dir,"fps-history.txt");}}
 void SaveRecord(string s){
 string data=DateTime.Now.ToString("dd.MM.yyyy  HH:mm:ss")+"   "+s+Environment.NewLine+Environment.NewLine;
 if(File.Exists(RecordPath))data+=File.ReadAllText(RecordPath);
 if(data.Length>200000)data=data.Substring(0,200000);
 File.WriteAllText(RecordPath,data);
 }
 void Records(){
 var box=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",10),BackColor=body.BackColor,ForeColor=Color.White,Bounds=new Rectangle(24,80,525,260)};
 body.Controls.Add(box);
 Action refresh=delegate{try{box.Text=File.Exists(RecordPath)?File.ReadAllText(RecordPath):"Пока нет сравнений. Откройте «Игры» → «Тест FPS».";}catch(Exception e){box.Text=e.Message;}};
 refresh();B(body,"Обновить",24,355,247,refresh);
 B(body,"Экспорт в TXT",283,355,266,delegate{using(var d=new SaveFileDialog{FileName="Nexus-FPS.txt",Filter="Текст|*.txt"})if(d.ShowDialog()==DialogResult.OK)try{File.WriteAllText(d.FileName,box.Text);}catch(Exception e){status.Text=e.Message;}});
 }
 void SettingsPage(){
 L(body,"Анимация переходов",24,78,520,30,11);
 var cb=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(24,118,520,35)};
 cb.Items.AddRange(new[]{"Выключена","Сдержанная","Полная"});cb.SelectedIndex=motion;body.Controls.Add(cb);
 cb.SelectedIndexChanged+=delegate{motion=cb.SelectedIndex;WriteNumber("motion",motion);Slide();};
 L(body,"Центр обновлений   /   0.16.1",24,193,525,38,14);
 L(body,"Выберите локальный установщик Nexus для сравнения версий. Проверка версии не подтверждает подлинность файла. Используйте только доверенные сборки.",24,240,520,86,10);
 B(body,"Проверить установщик",24,345,520,delegate{
 using(var d=new OpenFileDialog{Filter="Nexus Gaming Edition|Nexus-Gaming-Edition-*-Setup.exe"})if(d.ShowDialog()==DialogResult.OK)try{
 var v=FileVersionInfo.GetVersionInfo(d.FileName);Version next;
 if(v.ProductName!="Nexus Gaming Edition Setup"||!Version.TryParse(v.FileVersion,out next)){status.Text="Не удалось определить версию установщика Nexus.";return;}
 if(next<=new Version(0,16,1,1)){status.Text="Выбранная версия "+next+" не новее текущей.";return;}
 if(MessageBox.Show("Запустить "+d.FileName+" (версия "+next+") и выйти из Nexus?","Обновление",MessageBoxButtons.YesNo)==DialogResult.Yes){Process.Start(d.FileName);exiting=true;Close();}
 }catch(Exception e){status.Text=e.Message;}
 });
 }
}
