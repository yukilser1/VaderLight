using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
class App {
 static EventWaitHandle stop;
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VaderLight");
 static void Log(string s){Console.WriteLine(s);File.WriteAllText(Path.Combine(dir,"status.txt"),DateTime.Now+" "+s);}
 static void Check(bool ok){if(!ok)throw new Exception("测试失败");}
 static void Main(string[] args){
 string mode=args.Length==0?"sync":args[0];
 Directory.CreateDirectory(dir);
 bool fresh;
 using(stop=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\VaderLight092",out fresh)){
 if(mode=="stop"){stop.Set();return;}
 if(!fresh){Console.WriteLine("同步已运行");return;}
 Console.CancelKeyPress+=(s,e)=>{e.Cancel=true;stop.Set();};
 try{
 int[] c={255,0xf330d9};
 Check(Game.Decode(0x072b3ff4,0x257e5bac)==0&&Game.Decode(0xd058819f,0x2fe5af54)==1);
 Check(Game.Choose(0,0,-1,0,c)==255&&Game.Choose(1,0,-1,0,c)==c[1]&&Game.Choose(1,2,-1,0,c)==0xff0000&&Game.Choose(1,2,-1,300,c)==255&&Game.Choose(0,1,123,0,c)==123);
 Log("等待 VODKA 0.9.2，按 Q 正常退出");
 while(!stop.WaitOne(10)){
 var list=Process.GetProcessesByName("vodka");
 if(list.Length==0){if(mode!="sync"||Quit(900))return;continue;}
 using(var g=new Game(list[0])){
 g.Update();Log(g.ToString());
 using(var pad=new Pad()){
 byte[] original=pad.Snapshot();
 if(mode=="probe")return;
 File.WriteAllBytes(Path.Combine(dir,"before.bin"),original);
 var t=Stopwatch.StartNew();string prev="";long next=0;int last=-1;
 try{
 while(!g.End&&!Quit(40)){
 g.Update();long ms=t.ElapsedMilliseconds;
 int color=g.Color(ms);
 if(mode=="test"){if(ms>2600)break;color=Game.Choose(1,ms<1300?2:0,-1,ms,c);}
 if(color>=0&&color!=last){
 pad.Color(color);last=color;
 if(mode=="test"){Thread.Sleep(75);var data=pad.Snapshot();Check(((data[20]<<16)|(data[21]<<8)|data[22])==color);}
 }
 if(color>=0)next=ms+3000;
 else if(last>=0&&ms>next){pad.Restore();last=-1;}
 string msg=g.ToString()+"  "+(last<0?"等待灯色":"#"+last.ToString("X6"));
 if(msg!=prev){if(prev==""||!msg.StartsWith(prev.Split('#')[0]))Log(msg);else Console.WriteLine(msg);prev=msg;}
 if(mode=="live"&&ms>1800)break;
 }
 }finally{pad.Restore();}
 Log("同步已停止");return;
 }
 }
 }
 }catch(Exception e){Log(e.Message+"。如灯效未恢复，请断开并重连手柄。");Environment.ExitCode=1;if(mode=="sync")stop.WaitOne(6000);}
 }
 }
 static bool Quit(int ms){if(stop.WaitOne(ms))return true;try{return !Console.IsInputRedirected&&Console.KeyAvailable&&Console.ReadKey(true).Key==ConsoleKey.Q;}catch{return false;}}
}

