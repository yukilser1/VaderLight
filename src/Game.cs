using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Security.Cryptography;
class Game:IDisposable {
 [DllImport("kernel32")]static extern IntPtr OpenProcess(int rights,bool inherit,int id);
 [DllImport("kernel32")]static extern bool ReadProcessMemory(IntPtr h,IntPtr p,byte[] a,int n,out IntPtr got);
 [DllImport("kernel32")]static extern bool CloseHandle(IntPtr h);
 IntPtr h;long module; Process game;
 public Game(Process p){
 game=p;var m=p.MainModule;
 using(var sha=SHA256.Create())using(var f=File.OpenRead(m.FileName))
 if(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")!="286FD48DE30C2EE1638CFD88CF37002E3E44A0B69317090CFB2F46845283426D")throw new Exception("VODKA 版本不匹配，已停止读取");
 module=m.BaseAddress.ToInt64();h=OpenProcess(16,false,p.Id);
 if(h==IntPtr.Zero)throw new Exception("无法只读访问 VODKA");
 }
 public void Dispose(){CloseHandle(h);game.Dispose();}
 public bool End{get{return game.HasExited;}}
 long R(long ptr,int n){
 if(ptr<65536||ptr>=0x800000000000L)throw new IOException();
 byte[] a=new byte[8];IntPtr got;
 if(!ReadProcessMemory(h,(IntPtr)ptr,a,n,out got)||got.ToInt64()!=n)throw new IOException();
 return BitConverter.ToInt64(a,0);
 }
 public int role=-1,stars=-1,light=-1;
 public int[] colors={255,0xf330d9};
 static readonly int[] palette={0,255,0xff0000,0x944f00,0xf330d9,0xff00,0x8000ff,0xffffff};
 public static int Decode(long id,long tag){
 if(id==0x072b3ff4&&tag==0x257e5bac)return 0;
 if(id==0xd058819f&&tag==0x2fe5af54)return 1;
 return -1;
 }
 public void Update(){
 role=stars=light=-1;
 try{
 long fx=R(module+0x532484d,4);
 if((fx&255)==1)light=(int)(((fx>>8)&255)<<16 | (fx&0xff0000)>>8 | fx>>24);
 long b=R(module+0x5324530,8);if(b<65536)return;
 long actor=R(b+0xab56e38,8);if(actor<65536||R(actor+48,1)!=3)return;
 int wanted=(int)R(b+0x7446558,4);
 long model=R(actor+32,8);if(model<65536)return;
 role=Decode(R(model+0x174,4),R(model+0x110,4));
 
 if(wanted>=0&&wanted<=6)stars=wanted;
 if(role<0)return;
 int k=(int)R(module+0x29bd238+4*role,4);
 if(k>=1&&k<=7)colors[role]=palette[k];
 }catch(IOException){}
 }
 public static int Choose(int who,int count,int rgb,long ms,int[] colors){
 if(rgb>=0)return rgb;
 
 if(count>0)return (ms/300)%2==0?0xff0000:255;
 return who<0?-1:colors[who];
 }
 public int Color(long ms){return Choose(role,stars,light,ms,colors);}
 public override string ToString(){return (role==0?"Jason":role==1?"Lucia":"等待角色")+"  通缉 "+stars+"  PS RGB "+(light<0?"无":light.ToString("X6"));}
}

