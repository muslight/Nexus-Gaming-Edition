using System;
using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;
partial class Nexus{
 Form test;
 void ShowTest(){
 if(test!=null&&!test.IsDisposed){test.Show();test.WindowState=FormWindowState.Normal;test.Activate();return;}
 int index=games.SelectedIndex;
 if(index<0||index>=names.Length){MessageBox.Show("Выберите одну игру.");return;}
 string exe=names[index]+".exe",game=games.Text;
 var f=test=new Form{Text="Nexus Gaming Edition 0.16.1  ·  "+game,Icon=Icon,BackColor=body.BackColor,ForeColor=Color.White,Font=Font,ClientSize=new Size(604,492),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false};
 L(f,"Тест FPS   /   "+game,24,13,562,42,16);
 L(f,"Что проверяем? Укажите одну настройку или название профиля.",24,60,560,31,10);
 var setting=new TextBox{Bounds=new Rectangle(24,96,552,32),MaxLength=70,BackColor=Color.FromArgb(44,47,55),ForeColor=Color.White};f.Controls.Add(setting);
 var msg=L(f,"Запустите игру. После нажатия вернитесь к игре за 8 секунд.\nПовторите одну сцену длительностью 30 секунд.",24,135,555,66,10);
 var table=L(f,"",24,209,563,125,11);table.Font=new Font("Consolas",12);
 L(f,"Выше FPS и ниже время кадра — лучше. Один прогон не доказывает причину изменения. Для возврата автопрофиля — «Игры» → «Остановить и вернуть».",24,342,556,68,9);
 Frames before=null;bool busyNow=false;
 Action<Frames,bool> display=delegate(Frames x,bool after){
 if(!after){before=x;setting.ReadOnly=true;}
 string rows=Frames.Row("FPS",before.fps,after?x.fps:0)+"\n"+Frames.Row("1% Low",before.low,after?x.low:0)+"\n"+Frames.Row("Кадр, мс",before.ms,after?x.ms:0);
 table.Text="                    До     После     Разница\n"+rows;
 msg.Text=after?"Сравнение готово. Результат добавлен в журнал.":"Теперь измените настройку в Nexus и повторите ту же сцену.\nИгра для обоих замеров — "+game;
 if(after){string record=game+" • "+setting.Text+"\n"+rows;Log(record);try{SaveRecord(record);SaveGraph(game,before,x);}catch(Exception err){msg.Text="Ошибка записи истории: "+err.Message;}}
 };
 Action<bool> run=delegate(bool import){
 if(busyNow)return;
 if(setting.Text.Trim()==""){msg.Text="Сначала укажите, какую функцию проверяете.";return;}
 string path=Path.Combine(Path.GetTempPath(),"Nexus-"+Guid.NewGuid()+".csv");
 if(import){using(var dlg=new OpenFileDialog{Filter="PresentMon CSV|*.csv"}){if(dlg.ShowDialog(f)!=DialogResult.OK)return;path=dlg.FileName;}}
 else if(Process.GetProcessesByName(names[index]).Length==0){msg.Text="Сначала запустите "+game+" ("+exe+").";return;}
 bool after=before!=null;
 busyNow=true;setting.ReadOnly=true;msg.Text=import?"Чтение CSV…":"Вернитесь в игру. Через 8 секунд начнётся запись на 30 секунд.";
 var worker=new BackgroundWorker();
 worker.DoWork+=delegate(object sender,DoWorkEventArgs e){
 try{
 if(!import){
 string pm=Path.Combine(Application.StartupPath,"PresentMon.exe");
 var info=new ProcessStartInfo(pm,"--process_name "+exe+" --session_name Nexus"+Process.GetCurrentProcess().Id+" --v1_metrics --delay 8 --timed 30 --terminate_after_timed --output_file \""+path+"\""){UseShellExecute=false,CreateNoWindow=true};
 using(var p=Process.Start(info)){
 if(!p.WaitForExit(55000)){try{p.Kill();}catch{}throw new IOException("Время ожидания истекло.");}
 if(p.ExitCode!=0||!File.Exists(path))throw new IOException("PresentMon не начал запись. Проверьте права на сбор событий Windows или импортируйте CSV.");
 }}
 e.Result=Frames.Read(path,exe);
 }finally{if(!import)try{File.Delete(path);}catch{}}
 };
 worker.RunWorkerCompleted+=delegate(object sender,RunWorkerCompletedEventArgs e){
 busyNow=false;if(f.IsDisposed)return;setting.ReadOnly=before!=null;
 if(e.Error!=null)msg.Text=e.Error.Message;else display((Frames)e.Result,after);
 };
 worker.RunWorkerAsync();
 };
 B(f,"Замер до",24,421,131,delegate{if(before==null)run(false);else if(!busyNow)msg.Text="Для новой пары нажмите «Сбросить».";});
 B(f,"Замер после",162,421,137,delegate{if(before!=null)run(false);else if(!busyNow)msg.Text="Сначала сделайте замер до изменения.";});
 B(f,"CSV",306,421,105,delegate{run(true);});
 B(f,"Сбросить",418,421,158,delegate{if(!busyNow){before=null;setting.ReadOnly=false;table.Text="";msg.Text="Готово к новому замеру."; }});
 f.FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busyNow&&e.CloseReason==CloseReason.UserClosing&&!exiting){e.Cancel=true;msg.Text="Дождитесь завершения записи."; }};
 f.Show(this);
 }
}
