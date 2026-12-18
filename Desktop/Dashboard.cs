using System;
using System.IO;
using System.IO.Ports;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;

partial class Dashboard : Form {
    static Color bg=Color.FromArgb(12,17,23), panel=Color.FromArgb(23,31,41),
        dim=Color.FromArgb(161,178,195), white=Color.WhiteSmoke,
        mint=Color.FromArgb(62,234,179), gold=Color.FromArgb(255,189,84);
    static readonly string[] names={"Motor devri","Hız","Motor sıcaklığı","Akü","Gaz","Fren","Direksiyon","Ön sol","Ön sağ","Arka sol","Arka sağ","Yağ sıcaklığı","Yağ basıncı","Yakıt","Vites","İvme X","İvme Y","İvme Z","Soğutma suyu","Ortam"};
    static readonly string[] units={"rpm","km/h","°C","V","%","%","°","km/h","km/h","km/h","km/h","°C","bar","%","","g","g","g","°C","°C"};
    readonly ComboBox source=new ComboBox(), baud=new ComboBox();
    readonly Button toggle=new Button(), csv=new Button();
    readonly CheckBox inject=new CheckBox();
    readonly Timer timer=new Timer();
    readonly Stopwatch clock=new Stopwatch();
    
    readonly double[] values=new double[20];
    readonly long[] updated=new long[20];
    SerialPort port;
    StreamWriter writer;
    Wire wire=new Wire();
    string hex="—", status="Hazır";
    int seq, step;
    bool sim;
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles();
        if(args.Length>0 && args[0]=="--test") { Test(); return; }
        Application.Run(new Dashboard());
    }
    public Dashboard() {
        Text="KOÜ Formula   /   Telemetri";
        Font=new Font("Segoe UI",10); BackColor=bg; DoubleBuffered=true;
        StartPosition=FormStartPosition.CenterScreen;
        MinimumSize=new Size(1060,695); ClientSize=new Size(1240,790);
        source.DropDownStyle=baud.DropDownStyle=ComboBoxStyle.DropDownList;
        source.Items.Add("Simülasyon"); source.SelectedIndex=0;
        source.DropDown+=(s,e)=>{
            string old=source.Text;
            source.Items.Clear(); source.Items.Add("Simülasyon");
            source.Items.AddRange(SerialPort.GetPortNames());
            source.SelectedIndex=Math.Max(0,source.Items.IndexOf(old));
        };
        baud.Items.AddRange(new object[]{"9600","19200","38400","57600","115200","230400","460800","921600"});
        baud.SelectedIndex=4;
        source.SelectedIndexChanged+=(s,e)=>{baud.Enabled=source.SelectedIndex>0; inject.Enabled=source.SelectedIndex==0;};
        int x=22;
        foreach(Control c in new Control[]{source,baud,toggle,inject,csv}) {
            int w=c==source?155:c==baud?104:c==inject?140:124;
            c.SetBounds(x,72,w,31); x+=w+12;
            c.ForeColor=white; c.BackColor=panel;
            Controls.Add(c);
        }
        inject.Text="Hata simüle et";
        toggle.FlatStyle=csv.FlatStyle=FlatStyle.Flat;
        toggle.BackColor=mint; toggle.ForeColor=bg;
        csv.Text="CSV kaydet"; csv.FlatAppearance.BorderColor=dim;
        toggle.Click+=(s,e)=>{if(timer.Enabled) Stop("Durduruldu"); else Start();};
        csv.Click+=(s,e)=>Record();
        timer.Interval=50; timer.Tick+=(s,e)=>Pump();
        FormClosed+=(s,e)=>teamLogo.Dispose();
        FormClosing+=(s,e)=>Stop("Kapalı");
        SetupTabs();
        Start();
    }
    // Yeni bağlantıda önceki oturumun sayacı ve grafik geçmişi temizlenir.
    void Start() {
        try {
            sim=source.SelectedIndex==0;
            if(!sim) {
                port=new SerialPort(source.Text,int.Parse(baud.Text));
                port.ReadTimeout=50; port.Open();
            }
            wire=new Wire(); wire.Receive=Accept;
            seq=step=0; ResetStats(); hex="—"; Array.Clear(updated,0,20);
            source.Enabled=baud.Enabled=false;
            toggle.Text="Durdur"; csv.Enabled=true;
            status=sim?"SİMÜLASYON":source.Text+"  /  UART";
            clock.Restart(); timer.Start(); Invalidate();
        } catch(Exception ex) { Stop("Bağlantı hatası"); MessageBox.Show(ex.Message); }
    }
    void Stop(string state) {
        timer.Stop(); clock.Stop();
        if(port!=null) { try{port.Dispose();}catch(IOException){} port=null; }
        CloseLog(); source.Enabled=true; baud.Enabled=source.SelectedIndex>0;
        toggle.Text="Başlat"; csv.Enabled=false; status=state; Invalidate();
    }
    void CloseLog() {
        var file=writer; writer=null; csv.Text="CSV kaydet";
        if(file!=null) try{file.Dispose();}catch(IOException ex){MessageBox.Show(ex.Message);}
    }
    // Yalnızca doğrulanmış paketler, UTC zamanı ve ham HEX karşılığıyla kaydedilir.
    void Record() {
        if(writer!=null) { CloseLog(); return; }
        using(var d=new SaveFileDialog { Filter="CSV|*.csv",FileName="KOU_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".csv" }) {
            if(d.ShowDialog()!=DialogResult.OK) return;
            try {
                writer=new StreamWriter(d.FileName,false,Encoding.UTF8);
                writer.WriteLine("UTC;Kaynak;Sayaç;CAN_ID;Kanal;Değer;Birim;HEX");
                csv.Text="Kaydı bitir";
            } catch(Exception ex) { CloseLog(); MessageBox.Show(ex.Message); }
        }
    }
    // ID 0x101 ile başlar. İşaretli okuma negatif ivme ve direksiyon açısını korur.
    // Akü, yağ basıncı ve ivme değerleri yüzde bir birim çözünürlükle kodlanır.
    void Accept(byte[] p) {
        int k=Wire.Get(p,4)-0x101;
        int raw=(short)Wire.Get(p,7);
        values[k]=raw/((k==3||k==12||(k>=15&&k<=17))?100.0:1);
        Track(k,p);
        hex=BitConverter.ToString(p).Replace('-',' ');
        if(writer!=null) writer.WriteLine("{0:O};{1};{2};0x{3:X3};{4};{5};{6};{7}",DateTime.UtcNow,source.Text,wire.Last,k+257,names[k],values[k],units[k],hex);
    }
    // Simülasyon ve COM verisi aynı ayrıştırıcıdan geçer. Simülasyon hızı LoRa ölçümü değildir.
    void Pump() {
        try {
            if(sim) {
                double t=step++*.044;
                int v=(int)(74+46*Math.Sin(t)+9*Math.Sin(3*t));
                int[] data={3100+v%25*240,v,78+v/10,1270+v,(int)(50+45*Math.Cos(t)),(int)Math.Max(0,-60*Math.Cos(t)),(int)(54*Math.Sin(t*2)),v-1,v+1,v,v+2,87+v/10,360+v,76,1+v/25,(int)(60*Math.Cos(t)),(int)(80*Math.Sin(t*2)),100,82+v/12,24};
                for(int k=0;k<20;k++) {
                    int n=seq++ & 65535;
                    var p=Wire.Make(n,k,data[k]);
                    // İlk koşul paket atlar, ikinci koşul CRC hesaplandıktan sonra veriyi bozar.
                    if(inject.Checked && n%101==9) continue;
                    if(inject.Checked && n%137==13) p[8]^=1;
                    wire.Feed(p,19);
                }
            } else {
                var bytes=new byte[8192];
                int n=Math.Min(port.BytesToRead,bytes.Length);
                if(n>0) wire.Feed(bytes,port.Read(bytes,0,n));
            }
            Sample();
            if(writer!=null && Now-lastFlush>=1000) { writer.Flush(); lastFlush=Now; }
            Invalidate();
        } catch(Exception ex) { Stop("Akış kesildi"); MessageBox.Show(ex.Message); }
    }
    // Son güncelleme üzerinden 5 saniye geçince eski değeri canlıymış gibi göstermiyoruz.
    string Value(int k) {
        return updated[k]==0 || Now-updated[k]>5000?"—":values[k].ToString("0.##");
    }
    static void LabelAt(Graphics g,string text,float x,float y,float size,Color color,bool bold=false,bool right=false) {
        using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var format=new StringFormat {Alignment=right?StringAlignment.Far:StringAlignment.Near})
            g.DrawString(text,f,b,x,y,format);
    }
    static void Box(Graphics g,Color c,float x,float y,float w,float h) {
        using(var b=new SolidBrush(c)) g.FillRectangle(b,x,y,w,h);
    }
    // C test programının ürettiği verileri yedişer bayt okuyarak parçalı UART akışını taklit et.
    static void Test() {
        var data=File.ReadAllBytes("vectors.bin");
        var w=new Wire();
        w.Receive=p=>{if(!System.Linq.Enumerable.SequenceEqual(p,Wire.Make(w.Last,(int)(w.Good-1)%20,Wire.Get(p,7)))) throw new Exception("Codec");};
        for(int i=0;i<data.Length;i+=7) {
            int n=Math.Min(7,data.Length-i);
            var a=new byte[n]; Array.Copy(data,i,a,0,n); w.Feed(a,n);
        }
        if(w.Good!=200 || w.Gaps!=0 || w.Last!=193) throw new Exception("Vectors");
        w.Receive=null;
        var bad=Wire.Make(194,0,4); bad[8]^=1;
        w.Feed(bad,19); w.Feed(Wire.Make(195,0,3),9);
        w.Feed(Wire.Make(196,1,2),19); w.Feed(Wire.Make(196,1,2),19);
        if(w.Gaps!=2 || w.Old!=1 || w.Bad!=1 || w.Last!=196) throw new Exception("Stream");
        using(var d=new Dashboard()) {
            d.ShowInTaskbar=false; d.Opacity=0; d.Show();
            d.testTime=0;
            for(int i=0;i<20;i++){d.testTime+=50;d.Pump();}
            if(d.wire.Good!=400 || d.wire.Bad+d.wire.Gaps!=0 || d.rate!=400)throw new Exception("Clean");
            d.Stop("OK"); d.Start(); d.testTime=0; d.inject.Checked=true;
            var stream=new MemoryStream();
            d.writer=new StreamWriter(stream);
            for(int i=0;i<600;i++) {d.testTime+=50; d.Pump();}
            if(d.wire.Bad==0 || d.wire.Gaps==0 || d.Value(0)=="—") throw new Exception("Simulation");
            d.CloseLog();
            if(Encoding.UTF8.GetString(stream.ToArray()).Split((char)10).Length!=d.wire.Good+1) throw new Exception("CSV");
            if(d.Active()!=20 || d.rate<350 || d.rate>400) throw new Exception("Channels");
            for(int i=0;i<4;i++) {
                if(i==3) d.theme.PerformClick();
                d.tabs[i%3].PerformClick();
                if(d.page!=i%3) throw new Exception("Tabs");
                using(var b=new Bitmap(d.Width,d.Height)) {
                    d.DrawToBitmap(b,new Rectangle(0,0,d.Width,d.Height));
                    b.Save(new[]{"preview","can","lora","light"}[i]+".png",System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            d.testTime+=6000;
            if(d.Active()!=0) throw new Exception("Timeout");
            d.Stop("OK"); d.Start();
            if(d.wire.Good!=0 || d.Active()!=0) throw new Exception("Reset");
            d.Stop("OK");
        }
    }
}
