using System;
using System.Collections.Generic;

class Wire {
    // Çok baytlı alanlarda önce yüksek bayt gelir. Bu sıra STM32 ile aynıdır.
    public static int Get(byte[] p,int i) { return p[i]*256+p[i+1]; }
    static void Put(byte[] p,int i,int x) { p[i]=(byte)(x>>8); p[i+1]=(byte)x; }
    // CCITT-FALSE: başlangıç FFFF, polinom 1021. Sonuç 16 bit ile sınırlandırılır.
    public static int Crc(byte[] p,int start,int n) {
        int c=65535;
        for(int j=start;j<start+n;j++) {
            c^=p[j]<<8;
            for(int b=0;b<8;b++) c=((c<<1)^((c&32768)!=0?0x1021:0))&65535;
        }
        return c;
    }
    // Simülasyon gerçek kartla aynı 19 baytlık çerçeveyi üretir. DLC=2, kalan altı bayt sıfır.
    public static byte[] Make(int seq,int index,int raw) {
        var p=new byte[19];
        Put(p,0,0xaa55); Put(p,2,seq); Put(p,4,0x101+index);
        p[6]=2; Put(p,7,raw); Put(p,15,Crc(p,2,13)); Put(p,17,0x55aa);
        return p;
    }

    readonly List<byte> buffer=new List<byte>();
    public long Good, Bad, Gaps, Old, Invalid;
    public int Last=-1;
    public Action<byte[]> Receive;
    // Seri port bir okumada yarım paket veya birden çok paket getirebilir.
    // Hatalı hizalanmada tek bayt atarak AA 55 başlığını yeniden arıyoruz.
    public void Feed(byte[] data,int n) {
        for(int i=0;i<n;i++) {
            buffer.Add(data[i]);
            while(buffer.Count>=2 && (buffer[0]!=170 || buffer[1]!=85)) buffer.RemoveAt(0);
            if(buffer.Count<19) continue;
            var p=buffer.ToArray();
            if(Get(p,17)!=0x55aa) { Invalid++; buffer.RemoveAt(0); continue; }
            if(Crc(p,2,13)!=Get(p,15)) { Bad++; buffer.RemoveAt(0); continue; }
            buffer.Clear();
            int id=Get(p,4);
            if(id<0x101 || id>0x114 || p[6]!=2) { Invalid++; continue; }
            int seq=Get(p,2);
            if(Last>=0) {
                // 65535 -> 0 geçişi bir adımdır. Yarım aralığı aşan farkı eski paket sayıyoruz.
                int delta=(seq-Last)&65535;
                if(delta==0 || delta>=32768) { Old++; continue; }
                // CRC nedeniyle reddedilen sıra numarası da boşluk oluşturabilir.
                Gaps+=delta-1;
            }
            Good++; Last=seq;
            if(Receive!=null) Receive(p);
        }
    }
}
