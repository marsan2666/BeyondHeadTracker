using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
[assembly:System.Reflection.AssemblyVersion("0.9.0.0")]
[assembly:System.Reflection.AssemblyProduct("Beyond Head Tracker")]
class Window:Form {
    [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    static readonly Color bg=Color.FromArgb(16,24,36),panel=Color.FromArgb(26,39,55),muted=Color.FromArgb(171,192,214),mint=Color.FromArgb(86,230,193);
    readonly Button center=new Button(),lang=new Button(),trayButton=new Button();
    readonly ComboBox keys=new ComboBox();
    readonly NotifyIcon tray=new NotifyIcon();
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    readonly string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BeyondHeadTracker","prefs.txt");
    bool jp=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ja",saveFailed;
    float scale;
    int[] codes={191,120,121,122,123,36,19,0};
    string L(string j,string e){return jp?j:e;}
    void Save(){
        try{Directory.CreateDirectory(Path.GetDirectoryName(prefs));File.WriteAllLines(prefs,new[]{jp?"ja":"en",keys.SelectedIndex.ToString()});saveFailed=false;}
        catch{saveFailed=true;}
    }
    int S(int n){return (int)Math.Round(n*scale);}
    void ButtonAt(Button b,int x,int y,int w,bool primary){
        b.SetBounds(S(x),S(y),S(w),S(36));b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        b.ForeColor=primary?bg:Color.White;b.BackColor=primary?mint:panel;b.Cursor=Cursors.Hand;
        b.Font=new Font("Meiryo UI",S(14),FontStyle.Bold,GraphicsUnit.Pixel);Controls.Add(b);
    }
    void Labels(){
        center.Text=L("正面に戻す","Recenter");lang.Text=jp?"English":"日本語";
        trayButton.Text=L("トレイに格納","Hide to tray");Invalidate();
    }
    void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();tray.Visible=false;}
    public Window(){
        using(Graphics g=CreateGraphics())scale=g.DpiX/96f;
        Text="Beyond Head Tracker   •   0.9 beta";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(S(600),S(454));
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        BackColor=bg;DoubleBuffered=true;
        int i=0;
        try{string[] p=File.ReadAllLines(prefs);int k=int.Parse(p[1]);if(k>=0&&k<codes.Length)i=k;jp=p[0]=="ja";}catch{}
        ButtonAt(center,28,390,156,true);ButtonAt(lang,476,18,96,false);ButtonAt(trayButton,416,390,156,false);
        keys.DropDownStyle=ComboBoxStyle.DropDownList;
        keys.Font=new Font("Segoe UI",S(15),FontStyle.Regular,GraphicsUnit.Pixel);
        keys.Items.AddRange(new object[]{"/   (?)","F9","F10","F11","F12","Home","Pause","OFF"});
        keys.SetBounds(S(285),S(394),S(106),S(30));keys.SelectedIndex=i;Device.Key=codes[i];Controls.Add(keys);
        keys.SelectedIndexChanged+=delegate{Device.Key=codes[keys.SelectedIndex];Save();};
        center.Click+=delegate{Interlocked.Exchange(ref Device.CenterRequest,1);};
        lang.Click+=delegate{jp=!jp;Labels();Save();};
        tray.Icon=Icon;tray.Text="Beyond Head Tracker";tray.DoubleClick+=delegate{Reveal();};
        var menu=new ContextMenuStrip();
        menu.Items.Add("Open / 表示",null,delegate{Reveal();});
        menu.Items.Add("Exit / 終了",null,delegate{Close();});tray.ContextMenuStrip=menu;
        trayButton.Click+=delegate{tray.Visible=true;Hide();};
        Labels();timer.Interval=100;
        timer.Tick+=delegate{if(Visible&&WindowState!=FormWindowState.Minimized)Invalidate();};
        timer.Start();
        FormClosed+=delegate{Device.Stop=true;timer.Dispose();tray.Visible=false;tray.Dispose();menu.Dispose();};
    }
    void Write(Graphics g,string value,int x,int y,int width,int size,Color color,bool bold=false,bool right=false){
        using(var f=new Font(jp?"Meiryo UI":"Segoe UI",S(size),bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel)){
            TextRenderer.DrawText(g,value,f,new Rectangle(S(x),S(y),S(width),S(size+10)),color,
                TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|
                (right?TextFormatFlags.Right:TextFormatFlags.Left));
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);Graphics g=e.Graphics;var f=Device.Latest;
        bool ready=f.State!="search"&&f.State!="cal";
        string state,hint;
        switch(f.State){
            case "cal":state=L("初期校正中","Calibrating");hint=L("安定した机に置き、約2秒間動かさないでください。","Leave the headset still on a stable desk for about 2 seconds.");break;
            case "track":state=L("追跡中","Tracking");hint=L("装着後、正面を向いてセンタリングしてください。","Look straight ahead and recenter after putting on the headset.");break;
            case "still":state=L("静止中 ・ 自動校正","Still   /   Auto calibration");hint=L("静止を検出しました。校正値を自動調整しています。","Stationary. Gyro bias is being updated.");break;
            case "recover":state=L("再校正の確認中","Checking stability")+"   "+(int)(100*f.Progress)+"%";hint=L("大きな差を検出しました。机の上で静止させてください。","Large offset detected. Keep the headset still on the desk.");break;
            default:state=L("ヘッドセットを検索中","Looking for headset");hint=L("USB接続と3DoFの起動を確認してください。","Check USB and start 3DoF mode.")+"  "+f.Error;break;
        }
        Write(g,"Beyond Head Tracker",24,13,440,23,Color.White,true);
        Write(g,"BSB2    /    3DoF                                    v0.9   BETA",26,47,430,12,muted);
        using(var brush=new SolidBrush(panel))g.FillRectangle(brush,S(26),S(84),S(548),S(85));
        Color status=ready&&f.State!="recover"?mint:Color.FromArgb(255,201,105);
        Write(g,state,39,93,390,19,status,true);
        Write(g,f.Hz+" Hz",433,93,125,18,muted,false,true);
        Write(g,hint,39,129,519,14,Color.White);
        string[] names={"YAW","PITCH","ROLL"};
        double[] angles={f.Pose.x,f.Pose.y,f.Pose.z},bias={f.Bias.x,f.Bias.y,f.Bias.z};
        for(int i=0;i<3;i++){
            int x=26+185*i;
            Write(g,names[i],x,184,176,13,muted,true);
            Write(g,ready?angles[i].ToString("+0.0;-0.0;0.0")+"°":"—",x,205,178,31,Color.White,true);
            Write(g,"XYZ"[i]+"   "+(ready?bias[i].ToString("F3"):"—"),x,284,172,16,Color.White);
        }
        Write(g,L("ジャイロ校正値   /   LSB","GYRO BIAS   /   LSB"),26,260,300,13,muted,true);
        Write(g,L("復帰 ","Recoveries ")+f.Recoveries+L(" 回    センター ","    Centers ")+f.Centers,295,260,278,13,mint,false,true);
        Write(g,"OpenTrack    UDP    127.0.0.1 : 4242",26,325,355,15,muted);
        Write(g,!ready?L("待機中","Waiting"):f.Sent?L("送信中","Sending"):L("送信エラー","Send error"),390,325,183,15,status,true,true);
        Write(g,L("キー","Key"),191,396,83,14,muted,false,true);
        if(saveFailed)Write(g,L("設定を保存できません","Cannot save preferences"),28,352,538,13,Color.Orange);
    }
    [STAThread]static void Main(){
        SetProcessDPIAware();bool created;
        using(var m=new Mutex(true,@"Local\BeyondHeadTracker_UDP4242",out created)){
            if(!created){MessageBox.Show("Already running / 既に起動しています。トレイも確認してください。");return;}
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            using(var app=new Window()){
                Thread worker=new Thread(Device.Run);worker.IsBackground=true;worker.Start();
                Application.Run(app);Device.Stop=true;worker.Join(1800);
            }
        }
    }
}
