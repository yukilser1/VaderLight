using System;
using System.Runtime.InteropServices;
using System.Threading;
class Pad:IDisposable {
 const string D="hidapi.dll";
 [DllImport(D)] static extern IntPtr hid_enumerate(ushort vid,ushort pid);
 [DllImport(D)] static extern void hid_free_enumeration(IntPtr list);
 [DllImport(D)] static extern IntPtr hid_open_path(string path);
 [DllImport(D)] static extern int hid_write(IntPtr h,byte[] data,int n);
 [DllImport(D)] static extern int hid_read_timeout(IntPtr h,byte[] data,int n,int ms);
 [DllImport(D)] static extern void hid_close(IntPtr h);
 IntPtr h;
 public void Dispose(){if(h!=IntPtr.Zero)hid_close(h);h=IntPtr.Zero;}
 public Pad(){
 var list=hid_enumerate(0x37d7,0x2401);
 try{for(var p=list;p!=IntPtr.Zero;p=Marshal.ReadIntPtr(p,56)){
 string path=Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(p));
 if((ushort)Marshal.ReadInt16(p,48)!=0xffa0)continue;
 h=hid_open_path(path);if(h!=IntPtr.Zero)break;
 }}finally{if(list!=IntPtr.Zero)hid_free_enumeration(list);}
 if(h==IntPtr.Zero)throw new Exception("未找到飞智 HID 接口");
 try{var a=Query(1);if(a[5]!=130)throw new Exception("型号不匹配");Console.WriteLine("Vader 5 Pro  "+BitConverter.ToString(a,15,2));}catch{Dispose();throw;}
 }
 void Send(byte cmd,params byte[] data){
 byte[] buf=new byte[33];buf[1]=90;buf[2]=165;buf[3]=cmd;buf[4]=(byte)(2+data.Length);data.CopyTo(buf,5);
 for(int i=3;i<5+data.Length;i++)buf[5+data.Length]+=buf[i];
 if(hid_write(h,buf,33)!=33)throw new Exception("USB 写入失败");
 }
 byte[] Read(byte cmd){
 var a=new byte[32];var t=System.Diagnostics.Stopwatch.StartNew();
 while(t.ElapsedMilliseconds<950){int n=hid_read_timeout(h,a,32,100);if(n<0)break;if(n==32&&a[0]==90&&a[1]==165&&a[2]==cmd)return a;}
 throw new Exception("手柄未响应 "+cmd.ToString("X"));
 }
  int last=-1;
 public void Color(int c){
 if(c==last)return;
 Send(245,(byte)(c>>16),(byte)(c>>8),(byte)c);last=c;
 }
 bool Own(byte[] a){
 if(last<0||a[8]!=1||a[4]!=0||a[6]!=100)return false;
 for(int i=20;i<50;i+=3)if(((a[i]<<16)|(a[i+1]<<8)|a[i+2])!=last)return false;
 return true;
 }
 byte[] Query(byte c,params byte[] args){
 Send(c,args);try{return Read(c);}catch{byte other=(byte)(c==1?161:1);Send(other);Thread.Sleep(65);Send(c,args);return Read(c);}
 }
 byte profile;
 byte[] saved;
 byte Active(){var a=Query(161);if(a[5]>3)throw new Exception("不支持当前手柄模式");return a[5];}
 public byte[] Snapshot(){
 byte slot=Active();Send(167,slot,20);
 byte[] data=new byte[320];int seen=0;
 for(int i=0;i<16;i++){
 var a=Read(167);if(a[3]!=16||a[4]>=16)throw new Exception("灯效格式未知");
 seen|=1<<a[4];Array.Copy(a,6,data,20*a[4],20);
 }
 if(seen!=65535||data[0]!=0||data[1]!=3||data[7]!=10)throw new Exception("无法验证灯效备份");
 if(saved==null){saved=data;profile=slot;}
 else if(profile!=slot)throw new Exception("配置已切换，跳过恢复");
 return data;
 }
 public void Restore(){
 if(saved==null||last<0)return;Thread.Sleep(100);
 var current=Snapshot();if(!Own(current)&&!Same(saved,current))throw new Exception("灯光配置已变化，跳过恢复");
 Apply(saved);last=-1;
 if(!Same(saved,Snapshot()))throw new Exception("灯光读回不一致");
 Console.WriteLine("原灯效数据已核对");
 }
 static bool Same(byte[] a,byte[] b){return Convert.ToBase64String(a)==Convert.ToBase64String(b);}
 void Apply(byte[] data){
 if(Active()!=profile)throw new Exception("配置已切换");
 Query(168,profile,0,16,20);
 for(byte i=0;i<16;i++){var chunk=new byte[21];chunk[0]=i;Array.Copy(data,i*20,chunk,1,20);if(Query(169,chunk)[5]!=i)throw new Exception("灯效数据包未确认");}
 }
}




