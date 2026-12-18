// STM32F407VGT6 • E220 şeffaf UART aktarımı. ROLE_TX, ROLE_RX veya ROLE_PC.
#include "stm32f407xx.h"
#include "kou.h"
#include <string.h>
#if (defined(ROLE_TX)+defined(ROLE_RX)+defined(ROLE_PC)) != 1
#error Select exactly one role
#endif

// Reset sonrası dahili 16 MHz HSI kullanılır. Harici kristale ihtiyaç yoktur.
// Başlangıç dosyası C çalışma ortamını çağırır. Bu projede ek kurucu yoktur.
void _init(void) {}
static volatile uint32_t ms;
void SysTick_Handler(void) { ms++; }

// AF7, bu projede USART2 ve USART3 pinlerini seçer.
static void uart_pin(GPIO_TypeDef *g, unsigned pin) {
    unsigned shift=(pin%8)*4;
    g->AFR[pin/8]=(g->AFR[pin/8]&~(15u<<shift))|(7u<<shift);
    g->MODER=(g->MODER&~(3u<<(2*pin)))|(2u<<(2*pin));
}
static void init(void) {
    RCC->AHB1ENR |= RCC_AHB1ENR_GPIOAEN | RCC_AHB1ENR_GPIOBEN;
    RCC->APB1ENR |= RCC_APB1ENR_USART2EN | RCC_APB1ENR_USART3EN;
    (void)RCC->APB1ENR;
#ifndef ROLE_PC
    uart_pin(GPIOA,2); // PA2 TX -> E220 RXD
    uart_pin(GPIOA,3); // PA3 RX <- E220 TXD
    GPIOA->PUPDR=(GPIOA->PUPDR&~(3u<<6))|(1u<<6);
    USART2->BRR=(16000000u+4800u)/9600u;
    USART2->CR1=USART_CR1_UE|USART_CR1_TE|USART_CR1_RE;
#endif
#ifndef ROLE_TX
    uart_pin(GPIOB,10); // PB10 TX -> USB-TTL RX (3,3 V lojik)
    USART3->BRR=(16000000u+57600u)/115200u;
    USART3->CR1=USART_CR1_UE|USART_CR1_TE;
#else
    GPIOB->MODER &= ~3u; // PB0 giriş. AUX yüksekse modül hazır, bu bir alıcı onayı değildir.
#endif
    SysTick_Config(16000u);
}
static void send_bytes(USART_TypeDef *u,const uint8_t *p,unsigned n) {
    while(n--) {
        while(!(u->SR & USART_SR_TXE)) {}
        u->DR=*p++;
    }
}

#ifdef ROLE_RX
// Debugger üzerinden izlenebilir. Hatalı çerçeveler PC'deki CRC sayacına da ulaşır.
volatile uint32_t valid_frames, rejected_frames, uart_errors;
volatile KouFrame latest;
static void receive(void) {
    static uint8_t buf[KOU_SIZE];
    static unsigned n;
    uint32_t sr=USART2->SR;
    if(!(sr & (USART_SR_RXNE|USART_SR_ORE|USART_SR_FE|USART_SR_NE))) return;
    uint8_t b=(uint8_t)USART2->DR;
    if(sr & (USART_SR_ORE|USART_SR_FE|USART_SR_NE)) { uart_errors++; n=0; return; }
    // PC hattı daha hızlıdır. Ham akışı ilet, paket sınırını ayrıca kartta ara.
    send_bytes(USART3,&b,1);
    buf[n++]=b;
    while(n>=2 && (buf[0]!=0xaa || buf[1]!=0x55)) {
        n--; memmove(buf,buf+1,n);
    }
    if(n<KOU_SIZE) return;
    KouFrame f;
    if(kou_decode(buf,n,&f) && f.id>=0x101 && f.id<=0x114 && f.dlc==2) {
        latest=f; valid_frames++; n=0;
    } else {
        // Bir bayt kaydır. Eksik paketten sonraki başlığı kaybetme.
        rejected_frames++; n--; memmove(buf,buf+1,n);
    }
}
#endif

int main(void) {
    init();
#ifdef ROLE_RX
    for(;;) receive();
#else
    uint16_t seq=0;
    unsigned channel=0;
    uint32_t last=0;
    for(;;) {
        uint32_t now=ms;
        // 200 ms başlangıç aralığı ile 20 ID yaklaşık 4 saniyede taranır.
        if(now-last<200u) continue;
#ifdef ROLE_TX
        if(!(GPIOB->IDR & 1u)) continue;
#endif
        KouFrame f;
        uint8_t packet[KOU_SIZE];
        kou_virtual(seq,channel,now,&f);
        if(!kou_encode(&f,packet)) continue;
#ifdef ROLE_TX
        send_bytes(USART2,packet,KOU_SIZE);
#else
        send_bytes(USART3,packet,KOU_SIZE); // Tek kart testi, LoRa devrede değil.
#endif
        seq++; channel=(channel+1)%20; last=now;
    }
#endif
}
