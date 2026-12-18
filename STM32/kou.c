#include "kou.h"
#include <string.h>

// Bellekteki struct doğrudan gönderilmez. İki baytlı alanlar yüksek bayttan başlar.
static void put(uint8_t *p, uint16_t x) { p[0]=x>>8; p[1]=(uint8_t)x; }
static uint16_t get(const uint8_t *p) { return ((uint16_t)p[0]<<8)|p[1]; }

// CRC-16/CCITT-FALSE. 123456789 test dizisi için 0x29B1 beklenir.
uint16_t kou_crc(const uint8_t *p, size_t n) {
    uint16_t c=0xffff;
    while(n--) {
        c ^= (uint16_t)*p++ << 8;
        for(int i=0;i<8;i++) c=(c<<1)^((c&0x8000)?0x1021:0);
    }
    return c;
}

// 11 bit CAN ID ve en fazla 8 veri baytı. Kullanılmayan alanı sıfırla.
int kou_encode(const KouFrame *f, uint8_t p[KOU_SIZE]) {
    if(!p || !f || f->id>0x7ff || f->dlc>8) return 0;
    put(p,0xaa55); put(p+2,f->seq); put(p+4,f->id);
    p[6]=f->dlc;
    memset(p+7,0,8);
    memcpy(p+7,f->data,f->dlc);
    // CRC, sayaçtan veri alanı sonuna kadar 13 baytı kapsar.
    put(p+15,kou_crc(p+2,13)); put(p+17,0x55aa);
    return 1;
}

// Başlık, son işareti, CRC ve sınırlar geçerliyse çıkış nesnesini doldur.
int kou_decode(const uint8_t *p, size_t n, KouFrame *f) {
    if(!p || !f || n!=KOU_SIZE || get(p)!=0xaa55 || get(p+17)!=0x55aa ||
       get(p+15)!=kou_crc(p+2,13) || p[6]>8 || get(p+4)>0x7ff) return 0;
    f->seq=get(p+2); f->id=get(p+4); f->dlc=p[6];
    memcpy(f->data,p+7,8);
    return 1;
}

// 20 saniyelik hızlanma ve yavaşlama döngüsü. Kanal, sayaç taşmasından bağımsız ilerler.
void kou_virtual(uint16_t seq, unsigned channel, uint32_t tick_ms, KouFrame *f) {
    int t=(tick_ms/100)%200, v=t<100?t:200-t;
    int speed=20+v, gear=1+speed/25;
    int values[20]={3000+speed%25*240,speed,70+v/5,1260+v,
        t<100?85:10,t<100?0:40,v-50,speed-2,speed+1,speed,speed+2,
        78+v/8,350+v,80-v/10,gear,t<100?30:-30,v-50,100,75+v/10,25};
    channel%=20;
    memset(f,0,sizeof *f);
    f->seq=seq; f->id=0x101+channel; f->dlc=2;
    put(f->data,(uint16_t)values[channel]);
}

