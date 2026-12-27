using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
class Watch {
 static void Main(){
 bool first;
 using(var mutex=new Mutex(true,@"Local\VaderLightWatch092",out first)){
 if(!first)return;
 string dir=AppDomain.CurrentDomain.BaseDirectory;
 int session=Process.GetCurrentProcess().SessionId;
 for(;;){
 try{
 foreach(var game in Process.GetProcessesByName("vodka"))using(game){
 if(game.SessionId!=session||game.HasExited)continue;
 while(!game.HasExited){
 using(var child=Process.Start(new ProcessStartInfo(Path.Combine(dir,"VaderLight.exe"),"auto"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir})){
 child.WaitForExit();
 if(child.ExitCode==0){game.WaitForExit();break;}
 }
 if(game.WaitForExit(12000))break;
 }
 }
 }catch(Exception){Thread.Sleep(4000);}
 Thread.Sleep(1500);
 }
 }
 }
}
