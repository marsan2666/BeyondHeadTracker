using System;
using System.Collections.Generic;

struct V {
    public double x,y,z;
    public V(double a,double b,double c){x=a;y=b;z=c;}
    public static V operator +(V a,V b){return new V(a.x+b.x,a.y+b.y,a.z+b.z);}
    public static V operator -(V a,V b){return new V(a.x-b.x,a.y-b.y,a.z-b.z);}
    public static V operator *(V a,double n){return new V(a.x*n,a.y*n,a.z*n);}
    public double Dot(V b){return x*b.x+y*b.y+z*b.z;}
    public V Cross(V b){return new V(y*b.z-z*b.y,z*b.x-x*b.z,x*b.y-y*b.x);}
    public double Len{get{return Math.Sqrt(Dot(this));}}
    public V Unit{get{return Len==0?this:this*(1/Len);}}
    public static V Up=new V(0,1,0);
}
struct Q {
    public double w;
    public V v;
    public Q(double r,V p){w=r;v=p;}
    public Q Conj{get{return new Q(w,v*(-1));}}
    public Q Unit{get{double k=1/Math.Sqrt(w*w+v.Dot(v));return new Q(w*k,v*k);}}
    public static Q operator *(Q a,Q b){
        return new Q(a.w*b.w-a.v.Dot(b.v),a.v*b.w+b.v*a.w+a.v.Cross(b.v));
    }
    public static Q Align(V a){
        a=a.Unit;
        if(a.y<-.999999)return new Q(0,a.Cross(new V(1,0,0)).Unit);
        return new Q(1+a.y,a.Cross(V.Up)).Unit;
    }
    public V Angles(){
        Q u=Unit;double r=u.w,x=u.v.x,y=u.v.y,z=u.v.z;
        return new V(Math.Atan2(2*(x*z+r*y),1-2*(x*x+y*y)),
            Math.Asin(Math.Max(-1,Math.Min(1,2*(r*x-y*z)))),
            Math.Atan2(2*(x*y+r*z),1-2*(x*x+z*z)))*(180/Math.PI);
    }
}
class Tracker {
    public bool Ready,Still;
    public int Recoveries,Updates,Count;
    public double Elapsed,Progress;
    public V Bias,Initial;
    V fast,anchor;
    Q q,center,heading;
    double gravity;
    public void Center(){
        if(!Ready)return;
        center=q;double h=q.Angles().x*Math.PI/360;
        heading=new Q(Math.Cos(h),V.Up*Math.Sin(h));
    }
    public V Pose(){return Ready?(heading.Conj*(q*center.Conj)*heading).Angles():new V();}
    class Block {
        public double[] sum=new double[6],sq=new double[6];
        public double time;
        public int n;
        public void Add(int i,double x){sum[i]+=x;sq[i]+=x*x;}
    }
    Block current=new Block();
    List<Block> history=new List<Block>();
    void ResetWindow(){history.Clear();current=new Block();Still=false;Progress=0;}
    // 50 samples per block. Test both within-block noise and motion across blocks.
    void Measure(V a,V g,double dt){
        Block b=current;
        b.Add(0,a.x);b.Add(1,a.y);b.Add(2,a.z);
        b.Add(3,g.x);b.Add(4,g.y);b.Add(5,g.z);
        b.time+=dt;
        if(++b.n<50)return;
        history.Add(b);current=new Block();
        if(history.Count>40)history.RemoveAt(0);
        int n=Ready?8:40;
        if(history.Count<n)return;
        double[] avg=new double[6];double accSd=0,gyroSd=0,spread=0;
        for(int i=0;i<6;i++){
            double sum=0,sq=0,min=double.MaxValue,max=double.MinValue;
            for(int j=history.Count-n;j<history.Count;j++){
                Block t=history[j];sum+=t.sum[i];sq+=t.sq[i];
                min=Math.Min(min,t.sum[i]);max=Math.Max(max,t.sum[i]);
            }
            avg[i]=sum/(n*50);
            double sd=Math.Sqrt(Math.Max(0,sq/(n*50)-avg[i]*avg[i]));
            if(i<3)accSd=Math.Max(accSd,sd);
            else{gyroSd=Math.Max(gyroSd,sd);spread=Math.Max(spread,(max-min)/50);}
        }
        V A=new V(avg[0],avg[1],avg[2]),G=new V(avg[3],avg[4],avg[5]);
        if(!Ready){
            if(gyroSd>13||accSd>32||G.Len>55||A.Len<=3600||A.Len>=4600)return;
            Initial=Bias=fast=G;gravity=A.Len;q=Q.Align(A);Ready=true;
            Center();Still=gyroSd<7;anchor=A;return;
        }
        bool quiet=gyroSd<7&&spread<7&&accSd<32&&Math.Abs(A.Len-gravity)<110;
        double delta=(G-Bias).Len;
        if(quiet&&delta<8&&(!Still||(A-anchor).Len<18)){
            if(!Still)anchor=A;
            Still=true;Bias=Bias+(G-Bias)*.08;Updates++;
        }else Still=false;
        Recovery(quiet&&delta>=8&&G.Len<=55&&gyroSd<6&&accSd<26,A,G,b);
    }
    V startA,startG,total;
    double seconds;
    int blocks;
    void CancelRecovery(){blocks=0;seconds=Progress=0;total=new V();}
    // Never relax the normal 8 LSB gate. A separate, continuous window is
    // required for a larger offset. Constant yaw is unobservable by an IMU alone.
    void Recovery(bool eligible,V a,V g,Block b){
        if(!eligible||b.time<.035||b.time>.065){CancelRecovery();return;}
        if(blocks==0){startA=a;startG=g;}
        if((a-startA).Len>12||(g-startG).Len>3){CancelRecovery();return;}
        total+=new V(b.sum[3],b.sum[4],b.sum[5]);blocks++;seconds+=b.time;
        Progress=Math.Min(1,seconds/4);
        if(seconds<4||blocks<76)return;
        Bias=fast=total*(1.0/(50*blocks));Still=true;anchor=a;
        Recoveries++;CancelRecovery();
    }
    public void Update(V a,V g,double dt){
        Count++;Elapsed+=dt;
        if(dt>=.025){ResetWindow();CancelRecovery();dt=0;}
        Measure(a,g,dt);
        if(!Ready||dt<=0)return;
        fast+=(g-fast)*.08;
        if(Still){
            if((fast-Bias).Len<10&&(g-Bias).Len<36)return;
            ResetWindow();
        }
        V omega=(g-Bias)*(Math.PI/180*2000/32768);
        if(a.Len>gravity*.9&&a.Len<gravity*1.1){
            V expected=(q.Conj*new Q(0,V.Up)*q).v;
            omega+=a.Unit.Cross(expected)*.65;
        }
        double speed=omega.Len;
        if(speed>0){
            double h=speed*dt/2;
            q=(q*new Q(Math.Cos(h),omega*(Math.Sin(h)/speed))).Unit;
        }
    }
    // Watchman 0x20, overlapping slots and 32-bit tick rollover.
    bool seen;uint last;
    int[] slots=new int[3];uint[] age=new uint[3];
    static V Vector(byte[] p,int i){
        return new V(BitConverter.ToInt16(p,i),BitConverter.ToInt16(p,i+2),BitConverter.ToInt16(p,i+4));
    }
    public int Report(byte[] p,int size){
        if(size<52||p[0]!=32)return 0;
        int before=Count;
        uint origin=seen?last:unchecked(BitConverter.ToUInt32(p,13)-1000000u);
        for(int k=0;k<3;k++){
            int i=1+17*k,j=k;uint d=unchecked(BitConverter.ToUInt32(p,i+12)-origin);
            while(j>0&&age[j-1]>d){slots[j]=slots[j-1];age[j]=age[j-1];j--;}
            slots[j]=i;age[j]=d;
        }
        foreach(int i in slots){
            uint tick=BitConverter.ToUInt32(p,i+12),d=unchecked(tick-last);
            if(seen&&(d==0||d>0x7fffffff))continue;
            Update(Vector(p,i),Vector(p,i+6),seen?d/48000000.0:0);
            seen=true;last=tick;
        }
        return Count-before;
    }
    public static void Packet(V pose,byte[] data){
        Buffer.BlockCopy(BitConverter.GetBytes(pose.x),0,data,24,8);
        Buffer.BlockCopy(BitConverter.GetBytes(pose.y),0,data,32,8);
        Buffer.BlockCopy(BitConverter.GetBytes(pose.z),0,data,40,8);
    }
}
