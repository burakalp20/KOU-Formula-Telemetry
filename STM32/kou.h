#ifndef KOU_H
#define KOU_H
#include <stdint.h>
#include <stddef.h>
#define KOU_SIZE 19
// RAM içindeki gösterim. Hat üzerindeki uzunluk daima KOU_SIZE bayttır.
typedef struct {
    uint16_t seq, id;
    uint8_t dlc, data[8];
} KouFrame;
uint16_t kou_crc(const uint8_t *p, size_t n);
int kou_encode(const KouFrame *f, uint8_t out[KOU_SIZE]);
int kou_decode(const uint8_t *p, size_t n, KouFrame *f);
void kou_virtual(uint16_t seq, unsigned channel, uint32_t tick_ms, KouFrame *f);
#endif
