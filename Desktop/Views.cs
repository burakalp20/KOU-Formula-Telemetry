using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

partial class Dashboard {
    // Takım logosunu tek kez gömülü kaynaktan yükle.
    static Bitmap LoadTeamLogo(){
        using(var stream=typeof(Dashboard).Assembly.GetManifestResourceStream("TeamLogo"))
        using(var original=Image.FromStream(stream)) return new Bitmap(original);
    }
    readonly Bitmap teamLogo=LoadTeamLogo();
    readonly Button[] tabs={new Button(),new Button(),new Button()};
    readonly Button theme=new Button();
    Color blue,grid,red;
    bool light;
    int page;
    long testTime=-1,lastFlush,lastSample,lastRate,baseline,rate;
    long Now {get{return testTime<0?clock.ElapsedMilliseconds:testTime;}}
    long[] counts,interval;
    byte[][] frames;
    string[] stamp;
    class PointSet {
        public long time;
        public double[] y;
    }
    readonly List<PointSet> plot=new List<PointSet>();

    void SetupTabs(){
        int x=290;
        foreach(Button b in new[]{tabs[0],tabs[1],tabs[2],theme}) {
            b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=0;
            b.Cursor=Cursors.Hand;
            b.SetBounds(x,13,138,36); x+=144; Controls.Add(b);
        }
        tabs[0].Text="Gösterge"; tabs[1].Text="CAN izleme"; tabs[2].Text="LoRa analizi";
        foreach(Button b in tabs) b.Click+=(s,e)=>{page=Array.IndexOf(tabs,b); Palette();};
        theme.Click+=(s,e)=>{light=!light; Palette();};
        Palette();
    }
    void Palette(){
        bg=light?Color.FromArgb(231,237,242):Color.FromArgb(10,16,24);
        panel=light?Color.White:Color.FromArgb(22,32,45);
        grid=light?Color.FromArgb(214,224,233):Color.FromArgb(43,58,74);
        white=light?Color.FromArgb(16,35,54):Color.FromArgb(240,246,252);
        dim=light?Color.FromArgb(67,88,108):Color.FromArgb(163,183,203);
        mint=light?Color.FromArgb(0,114,86):Color.FromArgb(61,230,178);
        blue=light?Color.FromArgb(0,95,180):Color.FromArgb(90,185,255);
        gold=light?Color.FromArgb(164,83,0):Color.FromArgb(255,183,82);
        red=light?Color.Firebrick:Color.Salmon;
        BackColor=bg;
        foreach(Control c in Controls){c.BackColor=panel;c.ForeColor=white;}
        toggle.BackColor=mint; toggle.ForeColor=bg;
        csv.FlatAppearance.BorderColor=grid; theme.Text=light?"Koyu tema":"Açık tema";
        foreach(Button b in tabs){b.BackColor=bg;b.ForeColor=dim;}
        tabs[page].BackColor=grid; tabs[page].ForeColor=mint;
        Invalidate();
    }
    void ResetStats(){
        plot.Clear(); counts=new long[20]; interval=new long[20];
        frames=new byte[20][]; stamp=new string[20];
        lastSample=lastFlush=lastRate=baseline=rate=0;
    }
    bool Live(int k){return updated[k]>0 && Now-updated[k]<=5000;}
    int Active(){int a=0;for(int k=0;k<20;k++)if(Live(k))a++;return a;}
    void Track(int k,byte[] p){
        long now=Now+1;
        if(updated[k]>0)interval[k]=now-updated[k];
        updated[k]=now; counts[k]++; frames[k]=p;
        stamp[k]=DateTime.Now.ToString("HH:mm:ss.fff");
    }
    // Son 30 saniyeyi sabit zaman ekseninde çiz. Veri kesilince çizgiyi de kes.
    void Sample(){
        long t=Now;
        if(t-lastRate>=1000){
            rate=(wire.Good-baseline)*1000/(t-lastRate);
            baseline=wire.Good; lastRate=t;
        }
        if(t-lastSample<100)return;
        lastSample=t;
        var row=new PointSet{time=t,y=new double[5]};
        int j=0;
        foreach(int k in new[]{1,0,11,18})row.y[j++]=Live(k)?values[k]:double.NaN;
        row.y[4]=lastRate==0?double.NaN:rate;
        plot.Add(row);
        while(plot.Count>0 && t-plot[0].time>30000)plot.RemoveAt(0);
    }
    void Card(Graphics g,int x,int y,int w,int h){
        using(var path=new GraphicsPath()){
            path.AddArc(x,y,20,20,180,90);path.AddArc(x+w-20,y,20,20,270,90);
            path.AddArc(x+w-20,y+h-20,20,20,0,90); path.AddArc(x,y+h-20,20,20,90,90);
            path.CloseFigure();using(var b=new SolidBrush(panel))g.FillPath(b,path);
        }
    }
    void Center(Graphics g,string s,int x,int y,int size,Color c){
        using(var f=new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(c))
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center})g.DrawString(s,f,b,x,y,fmt);
    }
    void Gauge(Graphics g,int x,int k,int max,Color c){
        Card(g,x,0,247,238);
        Center(g,names[k].ToUpper(),x+123,11,15,dim);
        using(var pen=new Pen(grid,12)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawArc(pen,x+36,52,174,174,145,250);
            pen.Color=c;
            if(Live(k)&&values[k]>0)g.DrawArc(pen,x+36,52,174,174,145,(float)Math.Min(250,250*values[k]/max));
        }
        for(int i=0;i<=20;i++){
            double a=(145+i*12.5)*Math.PI/180;
            float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
            using(var p=new Pen(i%5==0?dim:grid,2))g.DrawLine(p,x+123+dx*74,139+dy*74,x+123+dx*68,139+dy*68);
        }
        Center(g,Value(k),x+123,102,42,white);
        Center(g,units[k],x+123,157,16,c);
        LabelAt(g,"0",x+44,201,14,dim);
        LabelAt(g,max.ToString(),x+207,201,14,dim,false,true);
    }
    void Bar(Graphics g,int k,int y,Color color){
        LabelAt(g,names[k],544,y,16,dim);
        LabelAt(g,Value(k)+" %",764,y,16,white,true,true);
        Box(g,grid,546,y+28,216,8);
        if(Live(k))Box(g,color,546,y+28,(float)Math.Max(0,Math.Min(216,2.16*values[k])),8);
    }
    void Metric(Graphics g,int x,int y,int w,int h,string title,string value,Color c){
        Card(g,x,y,w,h); LabelAt(g,title,x+14,y+12,15,dim);
        LabelAt(g,value,x+12,y+h/2-6,h>100?29:23,c,true);
    }
    // Hız ve devir ayrı ölçek kullanır. Isı eğrilerinin ölçeği ortaktır.
    void Chart(Graphics g,int x,int y,int w,int h,int mode){
        Card(g,x,y,w,h);
        LabelAt(g,new[]{"Araç dinamiği","Sıcaklıklar","Geçerli paket / sn"}[mode],x+16,y+15,19,white,true);
        Color a=mode==1?gold:mint,b=blue;
        if(mode!=2){
            LabelAt(g,mode==0?"Hız  km/h":"Yağ  °C",x+w-146,y+19,14,a,true,true);
            LabelAt(g,mode==0?"Devir  rpm":"Su  °C",x+w-19,y+19,14,b,true,true);
        }
        int top=y+62,bottom=y+h-38,left=x+53,right=x+w-(mode==0?61:25);
        double lo=mode==1?50:0,hi=mode==0?160:mode==1?110:10;
        foreach(var r in plot){
            double val=r.y[2*mode];
            if(!double.IsNaN(val))hi=Math.Max(hi,Math.Ceiling(val/10)*10);
            if(mode==1)foreach(int z in new[]{2,3})if(!double.IsNaN(r.y[z])){
                lo=Math.Min(lo,Math.Floor(r.y[z]/10)*10);hi=Math.Max(hi,Math.Ceiling(r.y[z]/10)*10);
            }
        }
        for(int i=0;i<=4;i++){
            int yy=bottom-(bottom-top)*i/4;
            Box(g,grid,left,yy,right-left,1);
            LabelAt(g,(lo+(hi-lo)*i/4).ToString("0.#"),left-8,yy-9,13,dim,false,true);
            if(mode==0)LabelAt(g,(i*3000).ToString(),right+6,yy-9,13,blue);
        }
        for(int i=0;i<=5;i++){
            int xx=left+(right-left)*i/5;
            LabelAt(g,i==5?"Şimdi":(6*i-30)+" sn",xx-20,bottom+9,13,dim);
        }
        long now=Now;
        for(int j=0;j<(mode==2?1:2);j++){
            using(var pen=new Pen(j==0?a:b,2.6f)){
                PointF? prev=null;
                foreach(var r in plot){
                    double v=r.y[mode*2+j];
                    if(double.IsNaN(v)||now-r.time>30000){prev=null;continue;}
                    float xx=right-(right-left)*(now-r.time)/30000f;
                    float yy=bottom-(float)Math.Min(1,Math.Max(0,(v-lo)/((mode==0&&j==1?12000:hi)-lo)))*(bottom-top);
                    var pt=new PointF(xx,yy);
                    if(prev.HasValue)g.DrawLine(pen,prev.Value,pt);
                    prev=pt;
                }
            }
        }
    }
    void Overview(Graphics g){
        Gauge(g,20,1,160,mint);Gauge(g,279,0,12000,blue);
        Card(g,538,0,240,238);
        LabelAt(g,"Vites",550,19,17,dim);
        LabelAt(g,Value(14),762,3,44,white,true,true);
        Bar(g,4,76,mint);Bar(g,5,130,red);
        LabelAt(g,"Direksiyon",545,195,16,dim);
        LabelAt(g,Value(6)+" °",764,193,19,white,true,true);
        int i=0;
        foreach(int k in new[]{18,11,12,13}){
            Metric(g,790+221*(i%2),125*(i/2),209,113,names[k],Value(k)+" "+units[k],i==0?blue:i==1?gold:white);i++;
        }
        Chart(g,20,251,594,267,0);Chart(g,626,251,594,267,1);
        Metric(g,20,530,291,88,"Motor sıcaklığı",Value(2)+" °C",white);
        Metric(g,323,530,291,88,"Akü",Value(3)+" V",white);
        Metric(g,626,530,291,88,"Aktif CAN kanalı",Active()+" / 20",mint);
        Metric(g,929,530,291,88,"Geçerli paket / sn",lastRate==0?"—":rate.ToString(),blue);
    }
    void CanView(Graphics g){
        Card(g,20,0,1200,618);
        int[] x={34,125,323,461,524,644,738,866,960,1100};
        string[] head={"CAN ID","Kanal","Değer","DLC","Veri (HEX)","Paket","Son aralık","Hz","Son alım","Durum"};
        for(int j=0;j<x.Length;j++)LabelAt(g,head[j],x[j],12,15,dim,true);
        for(int k=0;k<20;k++){
            int y=44+k*28;
            if(k%2==0)Box(g,grid,28,y-2,1184,27);
            byte[] p=frames[k];
            string[] row={"0x"+(257+k).ToString("X3"),names[k],Value(k)+" "+units[k],
                p==null?"—":p[6].ToString(),p==null?"—":BitConverter.ToString(p,7,p[6]).Replace('-',' '),
                counts[k].ToString(),counts[k]<2?"—":interval[k]+" ms",!Live(k)||interval[k]==0?"—":(1000.0/interval[k]).ToString("0.##"),stamp[k]??"—",
                p==null?"Bekliyor":!timer.Enabled?"Durdu":Live(k)?"Aktif":"Gecikmiş"};
            for(int j=0;j<x.Length;j++)LabelAt(g,row[j],x[j],y,15,j==0?blue:j==9?(Live(k)&&timer.Enabled?mint:gold):white,j==0||j==9);
        }
    }
    void Diagnostics(Graphics g){
        long total=wire.Good+wire.Gaps;
        string[] titles={"Geçerli paket","Sayaç boşluğu","CRC hatası","Biçim / ID hatası","Eski / tekrar","Kayıp oranı"};
        string[] data={wire.Good.ToString(),wire.Gaps.ToString(),wire.Bad.ToString(),wire.Invalid.ToString(),wire.Old.ToString(),total==0?"—":(100.0*wire.Gaps/total).ToString("0.00")+" %"};
        for(int i=0;i<6;i++)Metric(g,20+i*202,0,190,100,titles[i],data[i],i==0?mint:i<5&&data[i]!="0"?gold:white);
        Chart(g,20,112,790,316,2);
        Card(g,822,112,398,316);
        LabelAt(g,"Bağlantı",840,128,19,white,true);
        string[] labels={"Kaynak","Aktif kanal","Son sayaç","Paket / sn","Başarı","RSSI"};
        string[] vals={status,Active()+" / 20",wire.Last<0?"—":wire.Last.ToString(),lastRate==0?"—":rate.ToString(),total==0?"—":(100.0*wire.Good/total).ToString("0.00")+" %","Veri yok"};
        for(int i=0;i<6;i++){
            LabelAt(g,labels[i],840,170+i*41,16,dim);
            LabelAt(g,vals[i],1200,170+i*41,16,i==4?mint:white,true,true);
        }
        Card(g,20,440,1200,178);
        LabelAt(g,"Son geçerli paket",37,455,18,white,true);
        LabelAt(g,hex,36,488,21,blue,true);
        LabelAt(g,"19 bayt    /    AA 55    ·    Sayaç    ·    CAN ID    ·    DLC    ·    8 bayt veri    ·    CRC-16    ·    55 AA",37,531,16,dim);
        LabelAt(g,"Sayaç boşluğu bozuk paketleri de içerebilir. CRC hataları kayıp oranına ikinci kez eklenmez.",37,575,16,dim);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        Graphics g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var saved=g.Save();
        // Küçük başlıkta yalnızca amblemi göster. Yazı ayrı çizildiği için okunaklı kalır.
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.ExcludeClip(new Rectangle(19,36,10,13));
        using(var style=new System.Drawing.Imaging.ImageAttributes()){
            if(!light){
                // Koyu zeminde siyah ayrıntıları aydınlat, saydamlığı koru.
                var m=new System.Drawing.Imaging.ColorMatrix();
                m.Matrix00=0; m.Matrix01=-1.25f; m.Matrix02=-1.12f;
                m.Matrix40=1; m.Matrix41=1; m.Matrix42=1;
                style.SetColorMatrix(m);
            }
            g.DrawImage(teamLogo,new Rectangle(19,14,56,33),138,49,282,166,GraphicsUnit.Pixel,style);
        }
        g.Restore(saved);
        LabelAt(g,"KOÜ FORMULA",82,15,21,white,true);
        LabelAt(g,status,ClientSize.Width-22,20,15,timer.Enabled?mint:gold,true,true);
        Box(g,grid,20,59,ClientSize.Width-40,1);
        LabelAt(g,writer!=null?"●  KAYITTA":!timer.Enabled?"DURDU":sim?"SANAL VERİ":Active()==0?"VERİ BEKLENİYOR":"VERİ ALINIYOR",ClientSize.Width-22,76,14,writer!=null?red:dim,true,true);
        g.TranslateTransform(0,120);
        g.ScaleTransform(ClientSize.Width/1240f,(ClientSize.Height-120)/670f);
        if(page==0) Overview(g); else if(page==1) CanView(g); else Diagnostics(g);
        LabelAt(g,"TELEMETRİ    /    03.2",21,635,14,dim,true);
        LabelAt(g,sim?"Simülasyon hızı, LoRa bağlantı hızını göstermez.":"UART   •   "+baud.Text+"   /   8N1",212,635,14,dim);
        LabelAt(g,"CRC   "+wire.Bad+"      /      BOŞLUK   "+wire.Gaps+"      /      "+TimeSpan.FromMilliseconds(Now).ToString(@"hh\:mm\:ss"),1220,635,14,wire.Bad+wire.Gaps==0?dim:gold,true,true);
    }
}
