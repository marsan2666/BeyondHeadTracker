using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

static class Device {
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("cfgmgr32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out int size,ref Guid guid,string id,int flags);
    [DllImport("cfgmgr32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid guid,string id,[Out] char[] paths,int size,int flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string path,uint access,int share,IntPtr sa,int mode,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)] static extern bool ReadFile(SafeFileHandle file,IntPtr data,int size,IntPtr count,IntPtr ov);
    [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetOverlappedResult(SafeFileHandle file,IntPtr ov,out int count,bool wait);
    [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle file,IntPtr ov);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    public static volatile bool Stop;
    public static volatile int Key=191;
    public static int CenterRequest;
    public class Frame {
        public string State="search",Error="";
        public int Hz,Recoveries,Updates,Centers;
        public double Progress;
        public V Pose,Bias;
        public bool Sent;
    }
    public static volatile Frame Latest=new Frame();
    static string[] Paths(){
        Guid id;HidD_GetHidGuid(out id);int n;
        if(CM_Get_Device_Interface_List_SizeW(out n,ref id,null,0)!=0||n<2)return new string[0];
        char[] paths=new char[n];
        if(CM_Get_Device_Interface_ListW(ref id,null,paths,n,0)!=0)return new string[0];
        return new string(paths).Split(new char[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
    }
    public static void Run(){
        while(!Stop){
            string error="";
            try{
                foreach(string path in Paths()){
                    if(Stop)return;
                    if(path.IndexOf("vid_28de&pid_2300",StringComparison.OrdinalIgnoreCase)<0)continue;
                    using(SafeFileHandle file=CreateFile(path,0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){
                        if(file.IsInvalid){error="USB "+Marshal.GetLastWin32Error();continue;}
                        using(var ev=new ManualResetEvent(false))
                        using(var udp=new UdpClient(AddressFamily.InterNetwork)){
                            IntPtr data=Marshal.AllocHGlobal(4096),ov=Marshal.AllocHGlobal(32);
                            try{
                                for(int i=0;i<32;i+=4)Marshal.WriteInt32(ov,i,0);
                                Marshal.WriteIntPtr(ov,IntPtr.Size*2+8,ev.SafeWaitHandle.DangerousGetHandle());
                                Listen(file,ev,data,ov,udp);
                            }finally{Marshal.FreeHGlobal(ov);Marshal.FreeHGlobal(data);}
                        }
                        error="IMU 0 Hz";
                        Latest=new Frame{Error=error};
                    }
                }
            }catch(Exception e){error=e.Message;}
            Latest=new Frame{Error=error};
            for(int i=0;i<10&&!Stop;i++)Thread.Sleep(100);
        }
    }
    static void Listen(SafeFileHandle file,ManualResetEvent ev,IntPtr data,IntPtr ov,UdpClient udp){
        var dest=new IPEndPoint(IPAddress.Loopback,4242);
        var clock=Stopwatch.StartNew();var t=new Tracker();
        byte[] buf=new byte[52],packet=new byte[48];
        int hz=0,old=0,centers=0,prevKey=Key;
        bool down=GetAsyncKeyState(prevKey)<0,sent=false;
        double last=0,rate=0,send=-1,show=-1;
        Interlocked.Exchange(ref CenterRequest,0);
        while(!Stop){
            ev.Reset();
            bool ok=ReadFile(file,data,4096,IntPtr.Zero,ov);
            if(!ok&&Marshal.GetLastWin32Error()!=997)return;
            int n;
            if(!ok&&!ev.WaitOne(t.Count==0?750:1500)){
                CancelIoEx(file,ov);
                GetOverlappedResult(file,ov,out n,true);
                return;
            }
            if(!GetOverlappedResult(file,ov,out n,true))return;
            double now=clock.Elapsed.TotalSeconds;
            if(now-last>(t.Count==0?.8:2))return;
            if(n<52)continue;
            Marshal.Copy(data,buf,0,52);
            if(t.Report(buf,52)==0)continue;
            last=now;
            int key=Key;bool held=key!=0&&GetAsyncKeyState(key)<0;
            bool center=Interlocked.Exchange(ref CenterRequest,0)!=0||(key==prevKey&&held&&!down);
            down=held;prevKey=key;
            if(center&&t.Ready){t.Center();centers++;}
            if(now-rate>=1){hz=(int)Math.Round((t.Count-old)/(now-rate));old=t.Count;rate=now;}
            if(t.Ready&&now-send>=.005){
                Tracker.Packet(t.Pose(),packet);
                try{sent=udp.Send(packet,packet.Length,dest)==48;}catch(SocketException){sent=false;}
                send=now;
            }
            if(now-show>=.08){
                Latest=new Frame{State=!t.Ready?"cal":t.Still?"still":t.Progress>0?"recover":"track",
                    Hz=hz,Pose=t.Pose(),Bias=t.Bias,Recoveries=t.Recoveries,Updates=t.Updates,
                    Progress=t.Progress,Centers=centers,Sent=sent};
                show=now;
            }
        }
    }
}
