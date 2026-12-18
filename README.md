<div align="center">

<img src="Desktop/logo.png" width="160" alt="Kocaeli Formula Student">

# KOÜ Formula · Telemetri

**20 sanal CAN kanalını izle, paket kayıplarını incele, test verilerini kaydet.**

![Windows](https://img.shields.io/badge/Windows-WinForms-0078D4?style=flat-square)
![C Sharp](https://img.shields.io/badge/C%23-.NET_Framework_4.8-512BD4?style=flat-square)
![UART](https://img.shields.io/badge/UART-115200_8N1-036B78?style=flat-square)
![CRC](https://img.shields.io/badge/CRC--16-CCITT--FALSE-B42637?style=flat-square)

[**Uygulamayı indir**](https://github.com/burakalp20/KOU-Formula-Telemetry/raw/refs/heads/main/KouFormula.exe) · [İlk paket](#ilk) · [CAN tablosu](#kanallar) · [STM32 örnekleri](#ornek) · [Kod rehberi](#kod)

</div>

![KOÜ Formula gösterge paneli](Tests/preview.png)

| [CAN izleme](Tests/can.png) | [LoRa analizi](Tests/lora.png) | [Açık tema](Tests/light.png) |
|:---:|:---:|:---:|
| [![Kanal tablosu](Tests/can.png)](Tests/can.png) | [![Paket istatistikleri](Tests/lora.png)](Tests/lora.png) | [![Açık temada göstergeler](Tests/light.png)](Tests/light.png) |
| ID, ham veri ve frekans | CRC, kayıp ve paket hızı | Aynı veriler, açık zemin |

> [!NOTE]
> Görseller hata simülasyonu açıkken alındı. Paket testleri bilgisayarda geçti. Fiziksel LoRa bağlantısı henüz doğrulanmadı.

## 🏁 Nereden başlamalıyım?

| Hedef | İlk adım | Beklenen sonuç |
|---|---|---|
| Kart olmadan denemek | [Simülasyon](#ilk) | 20 aktif kanal |
| UART bağlantısını doğrulamak | [19 baytlık test paketi](#ilk) | 85 km/h |
| Kart yazılımını bağlamak | [Paket biçimi](#paket) → [C örnekleri](#ornek) | Doğru ID ve ölçüm |
| Paket kaybını incelemek | [Test senaryoları](#test) → [Sorun giderme](#sorun) | Hata türünü ayırt etme |
| Uygulamayı geliştirmek | [Derleme](#derleme) → [Kod rehberi](#kod) | Yerel WinForms uygulaması |

---

<a name="ilk"></a>

## 🚦 1. İlk test

### Kart olmadan

1. Windows'ta arşivi çıkarın ve `KouFormula.exe` dosyasını çalıştırın. Kaynak koddan başlıyorsanız [derleme adımlarını](#derleme) izleyin.
2. **Gösterge** ekranında hız ve devir değişmeli. **CAN izleme** ekranında 20 kanal aktif olmalı.
3. **LoRa analizi** sekmesinde hata simülasyonu kapalıyken CRC hatası ve sayaç boşluğu sıfır kalmalı.
4. **Hata simüle et** seçeneğini açın. Uygulama bazı paketleri atlar ve bazı paketlerde CRC hesaplandıktan sonra bir biti değiştirir. Sayaçların yükselmesi beklenir. Seçeneği kapatmak birikmiş sayıları silmez. Sıfırlamak için **Durdur → Başlat** kullanın.

### Karttan arayüze tek paket gönderme

İlk denemede LoRa'yı aradan çıkarıp doğrudan kartın PC'ye bağlı UART çıkışını kullanabilirsiniz. Böylece seri port ve paket biçimini kablosuz bağlantıdan bağımsız doğrularsınız.

| Ayar | İlk denemede kullanılacak değer |
|---|---|
| Kartın PC'ye bağlı UART çıkışı | 115200 baud |
| Veri, parite, durdurma | 8 veri biti, parite yok, 1 durdurma biti (8N1) |
| Akış kontrolü | Yok |
| Bağlantı | Kartın UART TX çıkışı → uyumlu USB–UART adaptörünün RX girişi, ortak GND |
| Uygulamada kaynak | Adaptörün Windows'taki COM portu |
| Gönderim | 19 ham bayt, tek sefer, satır sonu yok |
| Başlangıç sayacı | 0 |
| CAN ID ve değer | `0x102` hız, 85 km/h |

1. Aynı portu kullanan PuTTY veya seri terminali kapatın. Windows Aygıt Yöneticisi'nden adaptörün COM numarasını bulun.
2. Arayüzde **Durdur**'a basın. **Simülasyon** listesini açıp COM portunu seçin. Hızı **115200** yapıp **Başlat**'a basın.
3. **Portu açtıktan sonra** aşağıdaki 19 baytı karttan gönderin. HEX gönderme özelliği olan bir araç kullanıyorsanız aracın karşı uçta olduğundan ve HEX modunda çalıştığından emin olun.

```text
AA 55 00 00 01 02 02 00 55 00 00 00 00 00 00 7B 98 55 AA
```

4. **Gösterge** ekranında **85 km/h**, **CAN izleme** ekranında `0x102` satırında **00 55**, **LoRa analizi** ekranında **1 geçerli paket**, **son sayaç 0** ve **0 CRC hatası** beklenir. Yalnızca hız kanalı aktif olur.
5. Beş saniye boyunca yeni hız paketi gelmezse değer `—` olur. Son HEX ve alım saati tabloda kalır. Aynı paketi yeniden denemek için oturumu yeniden başlatın veya aşağıdaki sıradaki paketi kullanın.

> [!WARNING]
> **En sık yapılan hata** HEX dizisini metin olarak göndermektir. İlk iki bayt `0xAA` ve `0x55` olmalı. `printf("AA 55 ...")` ifadesi bunun yerine A, A, boşluk, 5, 5 karakterlerini gönderir. Paket sıfır baytları da içerdiğinden uzunluğu `strlen` ile hesaplamayın.

---

## 📡 2. Kart ve LoRa arasındaki görev dağılımı

| Aşama | Yapılacak işlem |
|---|---|
| Gönderici STM32 | Ölçümü üretir, ölçekler, ID ve ortak sayacı ekler, CRC'yi hesaplar. |
| LoRa bağlantısı | Çerçeveyi iki modül arasında taşır. Modüllerin çalışma ayarlarını kart ekibi yapar. |
| Alıcı STM32 | Uygulama çerçevesini PC'ye aynı sıra ve içerikle aktarır. İlk göndericinin sayacını ve CRC'sini korur. |
| Windows uygulaması | Bayt akışından çerçeveleri ayırır, doğrular, fiziksel birime çevirir ve gösterir. |

**PC bağlantısı ve LoRa bağlantısı ayrı ayarlanır.** Örneğin STM32F407VGT6 üzerinde USART2 modüle, USART3 PC'ye ayrılabilir. Modül UART'ı 9600'e ayarlanmışsa o bağlantıda 9600 kullanın. PC çıkışı 115200 ise arayüzde 115200 seçin. Uygulama karttaki pin adını veya UART numarasını bilmez.

E220-900T22D kullanılıyorsa iki modülün adres, kanal, hava veri hızı ve şeffaf aktarım ayarlarını karşılıklı uyumlu hale getirin. Yazılım modülü yapılandırmaz. Modülün eklediği adres veya RSSI baytlarını uygulama çerçevesine katmayın. PC'ye ayrılan UART'a tanılama metni eklemeyin.

Alıcı her paketi yeniden numaralandırırsa kablosuz bağlantıdaki kayıplar görünmez. Alıcı bozuk paketleri kendisi elerse PC'de CRC sayacı artmayabilir. Sonraki geçerli paket geldiğinde sayaç boşluğu görülebilir. Uygulama göndericiye ACK dönmez.

---

<a name="paket"></a>

## 📦 3. Paket biçimi

Bu 19 baytlık yapı, sanal CAN verisini taşımak için kullanılan uygulama protokolüdür. Fiziksel CAN denetleyicisinin hat üzerinde ürettiği bit dizisi farklıdır. İndeksler sıfırdan başlar. Çok baytlı alanlarda yüksek bayt önce gelir (**big-endian**).

| İndeks | Boyut | Alan | 85 km/h örneği |
|---|---:|---|---|
| 0–1 | 2 | Başlangıç işareti | `AA 55` |
| 2–3 | 2 | Ortak sayaç, uint16 | `00 00` |
| 4–5 | 2 | CAN ID, 0x101–0x114 | `01 02` |
| 6 | 1 | DLC, geçerli veri uzunluğu | `02` |
| 7–8 | 2 | İşaretli ham değer, int16 | `00 55` |
| 9–14 | 6 | Kullanılmayan veri alanı, sıfırla doldurun | `00 00 00 00 00 00` |
| 15–16 | 2 | CRC-16 | `7B 98` |
| 17–18 | 2 | Bitiş işareti | `55 AA` |

DLC 2 olsa da toplam uzunluk **19 bayt** kalır. Arayüz dolgu baytlarını ölçüme katmaz fakat CRC hesabında kullanır.

### CRC nasıl hesaplanır?

| Parametre | Değer |
|---|---|
| Algoritma | CRC-16/CCITT-FALSE |
| Polinom | `0x1021` |
| Başlangıç | `0xFFFF` |
| RefIn / RefOut | false / false |
| Son XOR | `0x0000` |
| Girdi | İndeks 2–14 dahil, toplam 13 bayt |
| Kontrol dizisi | ASCII `123456789` → `0x29B1` |

İlk örnekte CRC girdisi `00 00 01 02 02 00 55 00 00 00 00 00 00` olur. Sonuç `0x7B98` olduğu için önce `7B`, sonra `98` yazılır. **Yalnızca sayaç değişse bile CRC yeniden hesaplanır.**

<a name="surekli"></a>

### Sürekli gönderim

- Bütün ID'ler için **tek** bir `uint16_t` sayaç tutun. Her yeni çerçevede bir artırın. 65535'ten sonra 0 gelir. Her ID için ayrı sayaç açmayın.
- Tek bir kanalı sürekli göndermek serbesttir. Örneğin hız sabit 85 kalsa da sayaç ilerlemelidir.
- İlk denemede bir paketi 200 ms aralıkla göndermeyi deneyin. 20 farklı ID sırayla gönderilirse toplam hız 5 paket/sn, kanal başına güncelleme yaklaşık 4 saniyede birdir. Bu aralık radyo performansı garantisi değildir.
- 20 ID için 250 ms aralık tam 5 saniyeye denk gelir. Gecikme olduğunda satırlar kısa süreliğine **Gecikmiş** olabilir. Önce gerçek kanal aralığını ölçün.
- Kart yeniden başlar ve sayaç sıfırlanırsa PC oturumunu da **Durdur → Başlat** ile sıfırlayın.

---

<a name="kanallar"></a>

## 📋 4. CAN ID ve değer eşleştirmeleri

**Karttan gönderilecek tam sayı = fiziksel değer × çarpan.** Kesirli sonuç varsa en yakın tam sayıya yuvarlayın. Sonuç −32768 ile 32767 arasında olmalı. Arayüz ham değeri aynı çarpana böler. Aşağıdaki örneklerin HEX sütunu yalnızca 7. ve 8. baytları gösterir.

| ID | Ölçüm | Çarpan | Ekran örneği | Ham sayı | HEX |
|---|---|---:|---|---:|---|
| 0x101 | Motor devri | 1 | 6500 rpm | 6500 | 19 64 |
| 0x102 | Hız | 1 | 85 km/h | 85 | 00 55 |
| 0x103 | Motor sıcaklığı | 1 | 78 °C | 78 | 00 4E |
| 0x104 | Akü | 100 | 12,65 V | 1265 | 04 F1 |
| 0x105 | Gaz | 1 | %65 | 65 | 00 41 |
| 0x106 | Fren | 1 | %20 | 20 | 00 14 |
| 0x107 | Direksiyon açısı | 1 | −15° | -15 | FF F1 |
| 0x108 | Ön sol tekerlek | 1 | 82 km/h | 82 | 00 52 |
| 0x109 | Ön sağ tekerlek | 1 | 84 km/h | 84 | 00 54 |
| 0x10A | Arka sol tekerlek | 1 | 85 km/h | 85 | 00 55 |
| 0x10B | Arka sağ tekerlek | 1 | 86 km/h | 86 | 00 56 |
| 0x10C | Yağ sıcaklığı | 1 | 90 °C | 90 | 00 5A |
| 0x10D | Yağ basıncı | 100 | 4,2 bar | 420 | 01 A4 |
| 0x10E | Yakıt | 1 | %75 | 75 | 00 4B |
| 0x10F | Vites | 1 | 3 | 3 | 00 03 |
| 0x110 | X ivmesi | 100 | 1,2 g | 120 | 00 78 |
| 0x111 | Y ivmesi | 100 | −0,8 g | -80 | FF B0 |
| 0x112 | Z ivmesi | 100 | 1 g | 100 | 00 64 |
| 0x113 | Soğutma suyu | 1 | 82 °C | 82 | 00 52 |
| 0x114 | Ortam sıcaklığı | 1 | 25 °C | 25 | 00 19 |

Negatif sayılar 16 bit ikinin tümleyeniyle gönderilir. Örneğin `FF F1` işaretli okunduğunda −15'tir. Voltajı IEEE 754 float veya `"12.65"` metni olarak göndermeyin.

---

<a name="ornek"></a>

## 🛠️ 5. Kart yazılımı için C örneği

Aşağıdaki fonksiyonlar donanımdan bağımsızdır. İlk parametre çıkış tamponudur. `raw` parametresine tablodaki **ham sayıyı** verin. Fonksiyon ölçekleme yapmaz.

```c
#include <stdint.h>
#include <stddef.h>
#include <string.h>

static uint16_t crc16_ccitt_false(const uint8_t *p, size_t n)
{
    uint16_t crc = 0xFFFF;
    for (size_t i = 0; i < n; ++i) {
        crc ^= (uint16_t)p[i] << 8;
        for (int bit = 0; bit < 8; ++bit) {
            uint16_t mask = (crc & 0x8000) ? 0x1021 : 0;
            crc = (uint16_t)((crc << 1) ^ mask);
        }
    }
    return crc;
}

static void put16(uint8_t *p, uint16_t value)
{
    p[0] = (uint8_t)(value >> 8);
    p[1] = (uint8_t)value;
}

static int make_frame(uint8_t out[19], uint16_t seq, uint16_t id, int16_t raw)
{
    if (!out || id < 0x101 || id > 0x114) return 0;
    memset(out, 0, 19);
    put16(out, 0xAA55);
    put16(out + 2, seq);
    put16(out + 4, id);
    out[6] = 2;
    put16(out + 7, (uint16_t)raw);
    put16(out + 15, crc16_ccitt_false(out + 2, 13));
    put16(out + 17, 0x55AA);
    return 1;
}
```

<details>
<summary><strong>Tek kanal · STM32 HAL ile hız gönderimi</strong></summary>

### STM32 HAL ile doğrudan PC testi

Bu bölüm, kart projesinde `huart3` tanımlanmış ve 115200 8N1 olarak başlatılmışsa kullanılabilir. Başka bir UART seçtiyseniz yalnızca ilgili tanıtıcıyı değiştirin. Fonksiyonu ana döngüde yaklaşık 200 ms'de bir çağırın. Bloklayan gönderimi kesme içinde çalıştırmayın.

```c
static uint16_t seq = 0;

void send_speed(void)
{
    uint8_t packet[19];
    if (make_frame(packet, seq, 0x102, 85)) {
        if (HAL_UART_Transmit(&huart3, packet, sizeof packet, 100) == HAL_OK) {
            ++seq;
        }
    }
}
```

- Hız yerine akü göstermek için `0x102, 85` bölümünü `0x104, 1265` yapın. Beklenen sonuç 12,65 V.
- Direksiyon açısı için `0x107, -15` kullanın. Beklenen sonuç −15°.
- LoRa'yı devreye aldığınızda gönderici kartta aynı 19 baytı modüle iletin. Alıcı kartta `send_speed()` çağırmayın. Modülden gelen veriyi PC'ye aktarın. UART okumasının her seferinde tam 19 bayt döneceğini varsaymayın.
- `HAL_OK` yerel UART işleminin sonucudur. Karşı uçta alımı doğrulamak için CAN tablosuna ve sayaçlara bakın.

</details>

<details>
<summary><strong>20 kanal · Döngüsel gönderim</strong></summary>

### 20 ID'yi sırayla deneme

Tek kanal örneği yerine aşağıdaki fonksiyonu aynı ortak `seq` ile çağırabilirsiniz. Değerler sabittir. Böylece her satırı tabloda verilen örnekle karşılaştırabilirsiniz. Tüm kanalları gördükten sonra sabit değerleri kendi sanal veri üreticinizle değiştirin.

```c
void send_next_channel(void)
{
    static const int16_t raw[20] = {
        6500, 85, 78, 1265, 65, 20, -15, 82, 84, 85,
        86, 90, 420, 75, 3, 120, -80, 100, 82, 25
    };
    static unsigned channel = 0;
    uint8_t packet[19];
    if (make_frame(packet, seq, (uint16_t)(0x101 + channel), raw[channel]) &&
        HAL_UART_Transmit(&huart3, packet, sizeof packet, 100) == HAL_OK) {
        ++seq;
        channel = (channel + 1) % 20;
    }
}
```

</details>


---

<a name="test"></a>

## 🧪 6. Doğrulama senaryoları

Yeni oturum açıp aşağıdaki **dört satırı sırayla** gönderin. İlk satır, bölüm 1'deki paketin aynısıdır. Her satır ayrı bir 19 baytlık pakettir. Satır sonlarını göndermeyin.

```text
AA 55 00 00 01 02 02 00 55 00 00 00 00 00 00 7B 98 55 AA
AA 55 00 01 01 01 02 19 64 00 00 00 00 00 00 4C 73 55 AA
AA 55 00 02 01 04 02 04 F1 00 00 00 00 00 00 05 69 55 AA
AA 55 00 03 01 07 02 FF F1 00 00 00 00 00 00 2C F1 55 AA
```

| Sayaç | Beklenen sonuç |
|---:|---|
| 0 | Hız 85 km/h |
| 1 | Motor devri 6500 rpm |
| 2 | Akü 12,65 V |
| 3 | Direksiyon −15° |

Dört paket sonunda 4 geçerli paket, 0 sayaç boşluğu ve 0 CRC hatası beklenir. Hepsinin aynı anda görünmesi için dört satırı beş saniye içinde gönderin.

Her hata testine **yeni oturumda** başlayın.

| Deneme | Gönderim | Beklenen davranış |
|---|---|---|
| Tekrar | İlk satırı iki kez gönderin. | 1 geçerli, 1 eski/tekrar. |
| Kayıp | İlk satırdan sonra doğrudan üçüncüyü gönderin. | 2 geçerli, 1 boşluk, yaklaşık %33,33 kayıp. |
| CRC | İlk satırda yalnızca 8. indeksin `55` değerini `56` yapın. CRC'yi koruyun. | 1 CRC hatası, hız güncellenmez. |
| Zaman aşımı | Bir geçerli paket gönderip 5 saniyeden uzun bekleyin. | Kanal gecikmiş görünür. Kayıp sayısı yalnızca beklemekle artmaz. |
| Parçalı okuma | İlk satırın ilk 7 baytını, ardından kalan 12 baytını gönderin. | Son parça gelince bir paket kabul edilir. |

### Sonuçları yorumlama

- **Geçerli** başlık, bitiş, CRC, ID, DLC ve sayaç kontrollerini geçen çerçevelerdir.
- **Sayaç boşluğu** iki kabul edilmiş sayaç arasındaki eksik sıra numaralarının toplamıdır. İlk paketten önceki ve son paketten sonraki kayıplar bilinmez.
- **Kayıp oranı** = boşluk / (geçerli + boşluk) × 100. **Başarı** = geçerli / (geçerli + boşluk) × 100. CRC sayısını ikinci kez eklemeyin.
- **Eski / tekrar** sayacı aynı sıra numarası veya 16 bit modüler farkı 32768 ve üzeri olan paketler için artar. 65535 → 0 normal geçiştir.
- **Biçim / ID** yanlış bitiş, desteklenmeyen ID veya DLC durumunda artar. Başlık bulunmadan atılan her bayt ayrı hata sayılmaz.
- **RSSI** alanında “Veri yok” beklenir. Bu sürümde sinyal gücü taşınmaz. Hata oranları yalnızca PC'ye ulaşan akıştan hesaplanır.

---

## 📊 7. Ekranlar ve kayıt

| Ekran | Ne için kullanılır? |
|---|---|
| Gösterge | Hız, motor devri, vites, pedallar, direksiyon, sıcaklıklar, basınç, yakıt ve akü. Grafikler son 30 saniyeyi kapsar. Hız sol, devir sağ eksendedir. |
| [CAN izleme](Tests/can.png) | Kanalın son değeri, DLC, iki veri baytı, paket adedi, son alım aralığı, Hz ve yerel alım saati. |
| [LoRa analizi](Tests/lora.png) | Geçerli paket/sn, hata türleri, başarı oranı ve son geçerli paketin 19 baytı. |
| [Açık tema](Tests/light.png) | Renkleri değiştirir. Bağlantı ve kayıt sürer. |

**Hz** son iki kabul arasındaki milisaniye farkından hesaplanır. PC'ye birlikte ulaşan iki ölçümün aralığı 0 ms ise Hz alanı boş kalır. Bu değer kartın kesin örnekleme frekansı değildir.

**CSV kaydet** ile bir konum seçin. Yalnızca kayıt başladıktan sonra kabul edilen paketler yazılır. **Kaydı bitir** dosyayı kapatır. **Durdur** hem kaydı hem bağlantıyı kapatır. Yeniden başlatma kanal geçmişini ve sayaçları temizler.

```text
UTC;Kaynak;Sayaç;CAN_ID;Kanal;Değer;Birim;HEX
```

Dosya UTF-8 ve noktalı virgül ayraçlıdır. Zaman UTC, sayıların ondalık işareti Windows bölge ayarına bağlıdır. Hata istatistikleri için ayrıca LoRa analizi ekranını kaydedin.

---

<a name="kod"></a>

## 🧭 8. Kod nerede, hangi değişiklik neyi etkiler?

### Veri akışı

```mermaid
flowchart TD
    A["Dashboard.Pump"] --> B["Simülasyon ve Wire.Make"]
    A --> C["COM portundan ham baytlar"]
    B --> D["Wire.Feed"]
    C --> D
    D --> E{"Çerçeve geçerli mi?"}
    E -->|Hayır| F["Reddet ve akışı tara"]
    E -->|Evet| G["Dashboard.Accept"]
    G --> H["Track ile kanal bilgisini güncelle"]
    G --> I["Kayıt açıksa CSV satırı yaz"]
    H --> J["Sample ve OnPaint ile ekranı güncelle"]
```

### Dosya haritası

| Dosya | İlgili bölüm | Görevi |
|---|---|---|
| [Dashboard.cs](Desktop/Dashboard.cs) | `Main`, `Dashboard` | Uygulamayı açar, port ve baud listelerini hazırlar, simülasyonu başlatır. |
| Dashboard.cs | `Start`, `Stop` | Seçilen kaynağı açar, yeni oturum oluşturur, durdururken port ve kaydı kapatır. |
| Dashboard.cs | `Pump` | Zamanlayıcı çalıştığında 20 sanal değer üretir veya seri port tamponunu okur. İki yol da aynı okuyucuya gider. |
| Dashboard.cs | `Accept`, `Value` | CAN ID'den dizi indeksini bulur, işaretli ham sayıyı birime çevirir. Eski ölçümün yerine çizgi gösterir. |
| Dashboard.cs | `Record`, `CloseLog`, `Accept` | Kayıt dosyasını açar, başlığı ve satırları yazar, kaydı kapatır. |
| [Wire.cs](Desktop/Wire.cs) | `Get`, `Put`, `Make`, `Crc` | İki baytlı alanları okur ve yazar, simülasyon çerçevesini oluşturur, CRC hesaplar. |
| Wire.cs | `Feed` | Parçalı ve birleşik veriyi işler. Başlığı arar, 19 bayt bekler, bitişi, CRC'yi, ID'yi, DLC'yi ve sayacı kontrol eder. Kabulde `Receive` üzerinden `Accept` çağrılır. |
| [Views.cs](Desktop/Views.cs) | `Track`, `Live`, `Active`, `Sample` | Kanal bazında son veriyi, zamanı, sayımı, grafikleri ve saniyelik paket hızını yönetir. |
| Views.cs | `Overview`, `CanView`, `Diagnostics`, `OnPaint` | Üç ekranı ve ortak başlığı çizer. |
| Views.cs | `Palette`, `LoadTeamLogo` | Tema renklerini belirler ve [takım logosunu](Desktop/logo.png) gömülü kaynaktan yükler. |
| [KouFormula.csproj](Desktop/KouFormula.csproj) | Kaynak listesi ve `TeamLogo` | .NET Framework hedefini, derlenen dosyaları ve gömülü PNG kaynağını tanımlar. |

<details>
<summary><strong>Değişiklik rehberi · Hangi ayar neyi etkiler?</strong></summary>

### Değişiklik rehberi

| İstenen değişiklik | Nerede yapılır? | Sonucu ve dikkat edilecek nokta |
|---|---|---|
| Portu veya PC baud hızını değiştirmek | **Durdur** → kaynak ve hız listeleri | Kod değişmez. Kartın PC çıkışı seçilen hızla eşleşmelidir. |
| Listeye yeni hız eklemek | Dashboard.cs → `baud.Items.AddRange` | Varsayılan seçim `SelectedIndex=4` ile yapılır. Listenin sırasını değiştirirseniz başlangıç seçimini de kontrol edin. |
| Hız, sıcaklık veya voltajı değiştirmek | Kartın gönderdiği ham değer | ID ve çarpan sabitse uygulamayı yeniden derlemeye gerek yoktur. |
| Simülasyondaki hareketi değiştirmek | Dashboard.cs → `Pump` içindeki `t`, `v` ve `data` | Yalnızca sanal veriler değişir. Dizi sırası ID sırasıyla eşleşmelidir. |
| Simülasyonu yavaşlatmak | Dashboard.cs → `timer.Interval` | 50 ms'de 20 paket, ideal olarak 400 paket/sn eder. 100 ms'de yaklaşık 200 olur. Aynı zamanlayıcı seri port okumayı ve ekran yenilemeyi de etkiler. Kartın yayın hızını değiştirmez. |
| Hata sıklığını değiştirmek | Dashboard.cs → `n%101==9` ve `n%137==13` | İlki paket atlar, ikincisi CRC oluşturulduktan sonra veri bitini değiştirir. Yalnızca hata simülasyonunda etkilidir. |
| Kanal adını veya birimini değiştirmek | Dashboard.cs → `names` ve `units` | Ekran ve CSV etiketi değişir. Birim yazısını değiştirmek sayıyı dönüştürmez. |
| Çarpanı değiştirmek | Dashboard.cs → `Accept`, karttaki veri üreticisi ve `Pump` | Örneğin akü çarpanını 100'den 1000'e çıkarırsanız iki uçta da güncelleyin. int16 sınırlarını yeniden hesaplayın. |
| Gecikme eşiğini değiştirmek | Dashboard.cs → `Value` ve Views.cs → `Live` | İki yerdeki 5000 ms değerini birlikte değiştirin. Aksi halde tabloda aktif görünen bir kanalın değeri kaybolabilir. |
| Gösterge sınırını değiştirmek | Views.cs → `Overview` içindeki `Gauge` çağrıları ve `Chart` | Kadran sınırları 160 km/h ve 12000 rpm. Sınırın üzerindeki değer kadranı doldurur. Ölçüm ve CSV değişmez. |
| Grafik süresini değiştirmek | Views.cs → `Sample` ve `Chart` | Saklama süresi, çizim ölçeği, 30000 ms kontrolleri ve zaman etiketleri birlikte değişmelidir. |
| Yeni ID eklemek | Wire.cs → `Feed`, Dashboard.cs ve Views.cs | Yalnızca ID üst sınırını büyütmek yetmez. 20 elemanlı dizileri, döngüleri, etiketleri, simülasyonu, tablo yerleşimini ve testleri uyarlayın. |
| DLC, paket boyu, CRC veya bayt sırasını değiştirmek | Wire.cs, Dashboard.cs → `Accept`, kart kodu ve testler | Yeni bir protokol oluşur. `Feed` içinde uzunluk kontrolünü gevşetmek tek başına ek veri alanlarını çözmez. |
| CSV'ye yeni sütun eklemek | Dashboard.cs → `Record` ve `Accept` | Başlık ve veri satırına aynı sırada ekleyin. |
| Renk veya logoyu değiştirmek | Views.cs → `Palette`, `OnPaint` ve Desktop/logo.png | PNG derleme sırasında gömülür. Yeni logonun oranı farklıysa çizim alanını da değiştirip yeniden derleyin. |

</details>


---

<a name="derleme"></a>

## 💻 9. Kaynak koddan çalıştırma

Windows'ta Visual Studio 2022, .NET masaüstü geliştirme bileşenleri ve .NET Framework 4.8 hedefleme paketiyle `Desktop/KouFormula.csproj` dosyasını açın. **F5** ile çalıştırın. Proje çıktısı `Desktop/bin/KouFormula.exe` altına yazılır.

Alternatif olarak proje kökünde PowerShell ile aşağıdaki komutları kullanın. Çalışan kopyayı önceden kapatın. Bu yöntem kökteki EXE'yi yeniden oluşturur.

```powershell
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /resource:Desktop\logo.png,TeamLogo /out:KouFormula.exe Desktop\*.cs
if ($LASTEXITCODE -ne 0) { throw "Derleme başarısız" }
.\KouFormula.exe
```

<details>
<summary><strong>Otomatik testleri çalıştırma</strong></summary>

### Otomatik testler

`Dashboard.cs` içindeki `Test` metodu `--test` seçeneğiyle çalışır. C tarafındaki referans paketleri için GCC, `Tests/check.c`, `STM32/kou.c` ve `STM32/kou.h` gerekir. Bunlar normal kullanım için gerekli değildir.

```powershell
Set-Location Tests
gcc -std=c11 -Wall -Wextra -Werror check.c ..\STM32\kou.c -o check.exe
if ($LASTEXITCODE -ne 0) { throw "C testi derlenemedi" }
.\check.exe
if ($LASTEXITCODE -ne 0) { throw "C testi başarısız" }
& ..\KouFormula.exe --test | Out-String
if ($LASTEXITCODE -ne 0) { throw "Arayüz testi başarısız" }
Set-Location ..
```

C testi `vectors.bin` dosyasını oluşturur. Arayüz testi bunu 7 baytlık parçalarla okur. Sayaç taşması, bozuk ve eksik paketler, tekrarlar, kanal zaman aşımı, oturum sıfırlama, CSV satır sayısı ve sekme geçişleri kontrol edilir. Test ekran görüntülerini yeniden oluşturur.

</details>

**Doğrulama kapsamı** Paket örnekleri ve arayüz bilgisayarda sınandı. HAL örnekleri PC'de UART işlevi taklit edilerek kontrol edildi. Bu sonuçlar ARM derlemesini, kart bağlantılarını veya gerçek LoRa menzilini doğrulamaz. Kartın nihai yazılımı ve kablosuz testler kart ekibinin sorumluluğundadır.

---

<a name="sorun"></a>

## 🔎 10. Sorun giderme

| Belirti | İlk kontrol |
|---|---|
| COM seçimi kapalı | Önce **Durdur**'a basın. Adaptörü bağladıktan sonra listeyi yeniden açın. |
| Port açılamıyor | PuTTY, başka bir terminal veya ikinci bir uygulama örneği aynı portu kullanıyor olabilir. |
| Port açık, geçerli paket sayısı 0 | Doğru port, UART hızı, TX → RX, ortak GND ve binary gönderimi kontrol edin. İlk denemeyi kabloyla yapın. |
| İlk paket geldi, diğerleri gelmiyor | Her çerçevede aynı sayacı kullanıp kullanmadığınızı kontrol edin. Kart yeniden başladıysa oturumu sıfırlayın. |
| CRC hatası artıyor | İndeks 2'den başlayan 13 baytı ve altı dolgu baytını kontrol edin. İlk pakette sonuç `7B 98` olmalı. |
| Biçim / ID hatası artıyor | Son iki bayt `55 AA`, ID `0x101–0x114`, DLC `02` olmalı. |
| Hız yerine devir değişiyor | Bu sürümde `0x101` devir, `0x102` hızdır. ID tablosunu iki uçta karşılaştırın. |
| Akü 12,65 yerine 0,13 V görünüyor | 13 yerine 1265 gönderin. `04 F1` beklenir. |
| Bazı satırlar sırayla gecikiyor | Tek paket aralığını değil, aynı ID'nin iki gelişi arasındaki süreyi ölçün. Beş saniye sınırını kontrol edin. |
| Kablolu test geçiyor, LoRa'da veri yok | İki modülün UART ve radyo ayarlarını, alıcının PC'ye aktardığı ham baytları ve modülün hazır olma durumunu kontrol edin. |

### Saha testinde kaydedilecekler

Hata simülasyonu kapalıyken en az bir dakika kayıt alın. Kullanılan kart ve modül modelini, UART hızlarını, paket aralığını, mesafeyi ve test süresini not edin. CAN izleme ve LoRa analizi ekran görüntülerini CSV ile birlikte saklayın. Kablo ve LoRa sonuçlarını ayrı oturumlarda toplamak, hatanın hangi aşamada ortaya çıktığını bulmayı kolaylaştırır.

---

[↑ Başlangıca dön](#ilk) · [Takım logosunun kaynağı](https://www.formulastudent.de/teams/fsc/details/tid/1131)
