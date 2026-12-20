using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Net;
using System.Net.Sockets;
class Tests {
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS: "+label);}
    static V a=new V(0,4096,0),g=new V(-19,5,1);
    static void Feed(Tracker t,int n,V rate){for(int i=0;i<n;i++)t.Update(a,rate,.001);}
    static Tracker Start(){
        Tracker t=new Tracker();Feed(t,2100,g);return t;
    }
    static void Main(string[] args){
        foreach(int d in new int[]{8,12}){
            Tracker t=Start();V u=g+new V(d,0,0);
            Feed(t,4000,u);Check(t.Recoveries==0&&t.Progress>0,"wait "+d);
            Feed(t,1000,u);Check(t.Recoveries==1&&(t.Bias-u).Len<.01,"recover "+d);
            t.Center();Check(t.Pose().Len<1e-7,"center");
        }
        Tracker v=Start();Feed(v,5000,g+new V(4,0,0));
        Check(v.Recoveries==0&&v.Updates>0&&Math.Abs(v.Bias.x+15)<.01,"small offset");
        V shifted=g+new V(12,0,0);
        v=Start();Feed(v,2800,shifted);Feed(v,100,new V(0,500,0));Feed(v,2800,shifted);
        Check(v.Recoveries==0,"interrupted by rotation");
        v.Update(a,shifted,.1);Feed(v,2500,shifted);Check(v.Recoveries==0,"stream gap");
        v=Start();Feed(v,6000,new V(0,500,0));Check(v.Recoveries==0,"sustained fast turn");
        v=Start();var rng=new Random(42);
        for(int i=0;i<5300;i++)v.Update(a+new V(rng.Next(-15,16),rng.Next(-15,16),rng.Next(-15,16)),shifted+new V(rng.Next(-3,4),rng.Next(-3,4),rng.Next(-3,4)),.001);
        Check(v.Recoveries==1,"noisy stillness");
        byte[] data=new byte[52];data[0]=32;
        for(int i=0;i<3;i++)Buffer.BlockCopy(BitConverter.GetBytes(unchecked((uint)((i-1)*48000))),0,data,13+17*i,4);
        Tracker w=new Tracker();
        Check(w.Report(data,52)==3&&w.Report(data,52)==0&&Math.Abs(w.Elapsed-.002)<1e-8,"wrap and duplicates");
        using(var rx=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
        using(var tx=new UdpClient()){
            byte[] b=new byte[48];Tracker.Packet(new V(15,-35,42),b);
            tx.Send(b,48,(IPEndPoint)rx.Client.LocalEndPoint);
            IPEndPoint from=null;rx.Client.ReceiveTimeout=1000;b=rx.Receive(ref from);
            Check(b.Length==48&&BitConverter.ToDouble(b,24)==15&&BitConverter.ToDouble(b,32)==-35&&BitConverter.ToDouble(b,40)==42,"UDP loopback");
        }
        if(args.Length==0)return;
        Tracker r=new Tracker();V peak=new V();
        foreach(Match m in Regex.Matches(File.ReadAllText(args[0]),@"read 52 bytes:\s*((?:[0-9A-Fa-f]{2}\s+){51}[0-9A-Fa-f]{2})")){
            string[] hex=Regex.Split(m.Groups[1].Value,@"\s+");
            for(int i=0;i<52;i++)data[i]=Convert.ToByte(hex[i],16);
            r.Report(data,52);V p=r.Pose();
            peak=new V(Math.Max(peak.x,Math.Abs(p.x)),Math.Max(peak.y,Math.Abs(p.y)),Math.Max(peak.z,Math.Abs(p.z)));
        }
        Console.WriteLine("{0} samples, {1:F3}s, peaks {2:F2} {3:F2} {4:F2}, initial {5:F2} {6:F2} {7:F2}",r.Count,r.Elapsed,peak.x,peak.y,peak.z,r.Initial.x,r.Initial.y,r.Initial.z);
        Check(r.Count==22816&&(peak-new V(67.8,49.8,51.2)).Len<.25,"recorded IMU replay");
    }
}
