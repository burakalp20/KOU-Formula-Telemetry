#include "../STM32/kou.h"
#include <stdio.h>
#include <assert.h>
#include <string.h>
int main(void) {
    assert(kou_crc((const uint8_t*)"123456789",9)==0x29b1);
    FILE *out=fopen("vectors.bin","wb");
    assert(out);
    for(unsigned i=0;i<200;i++) {
        KouFrame f,g;
        uint8_t p[19];
        kou_virtual((uint16_t)(65530+i),i%20,i*100,&f);
        assert(kou_encode(&f,p) && kou_decode(p,19,&g));
        assert(g.seq==f.seq && g.id==f.id && g.dlc==2 && !memcmp(g.data,f.data,8));
        assert(fwrite(p,1,19,out)==19);
        // Her biti ayrı ayrı ters çevir, reddedildiğini doğrula ve geri al.
        for(int b=0;b<152;b++) {
            p[b/8]^=1<<(b%8);
            assert(!kou_decode(p,19,&g));
            p[b/8]^=1<<(b%8);
        }
    }
    fclose(out);
    puts("C OK: 200 frames, 30400 bit flips");
}
