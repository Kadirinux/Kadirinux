# Geri bildirim

Oyuncunun yaptığı ve başına gelen her şeyin animasyonu, sesi ve titreşimi.

| An | Görüntü | Ses | Titreşim |
| --- | --- | --- | --- |
| Düğmeye basma | Yüz tabana çöker | Tahta tıkırtısı | Hafif |
| Satın alma | Paralar keseden çıkar, ürün depoya uçar, sekme zıplar | Para şıkırtısı, tok iniş | Onay |
| İlan açma | Etikete "SATILIK" damgası iner, etiket dükkâna uçar | Damga | Güçlü |
| Kârlı satış, sipariş, telif | Paralar keseye akar, tutar yükselir | Her para yarım ton tizleşir | Onay |
| Küçük zarar | Kese çöker, "Zarar" yazısı düşer | Tek pes vuruş | Onay |
| Büyük zarar | 70 ms durgunluk, sarsıntı, ipi kopan etiket | Pes, iki vuruş | Güçlü |
| Vergi | Fiş çıkar, satırı kalemle yazılır | Kağıt ve kalem | Hafif |
| Takip edilme | Çarşılı yürür, el sallar, sayaca atlar | Kapı zili | Hafif |
| Birini takip etme | Onay işareti çizilir | İki tel | Onay |
| Marka kurma | Mühür iner, tabela açılır, bayraklar düşer | Mühür ve saz | Güçlü |
| Sezon sonu | Tabela iplerle iner, sallanır | Saz | Onay |
| Geri çevrilen işlem | Basılan düğme sallanır | Boğuk iki vuruş | Ret |

Zarar anında para yağmuru, neşeli ses ya da kutlama rengi yoktur; bunu bir test denetler.

## Kurallar

- Hiçbir efekt dokunmayı kilitlemez. Tören (marka, sezon) ilk dokunuşta kalkar.
- "Hareketli efektler" kapalıysa ya da telefonda animasyonlar kaldırılmışsa yalnızca kısa yazılar görünür. Ses ve titreşim kalır.
- Ekranlar bu özelliği tanımaz. `FeedbackHost`, oyuncunun yaptıklarını `GameEvents`'ten, haberleri `IGameSession.NoticeRaised`'dan dinler.

## Yapı

- `Core/`: Unity'ye bağlı olmayan zaman çizgisi (`FeedbackStage`), çizimler (`Effects/`) ve ses tarifleri (`Sound/SoundBank`).
- `View/`: UI Toolkit katmanı, ses çalar ve Android titreşim köprüsü.
- `Preview~/`: Unity'nin yok saydığı araçlar.

Yeni bir an eklemek için: `FeedbackCue`'ya ad ver, `FeedbackStage.Play` içinde sahnele, `FeedbackHost.GetCue` ya da `NoticeFeedback` içinde bağla.

```bash
cd Preview~/Tests && dotnet test
cd Preview~/Web && dotnet publish -c Release -o /tmp/pub && node pack.mjs /tmp/pub /tmp/onizleme
```

Önizleme, ekonomiyi, eşlikçileri ve bu klasörü tarayıcıda çalıştırır; ekranlar HTML ile yeniden kurulmuştur.

## Henüz doğrulanmayanlar

Unity 6.7'de ve telefonda çalıştırılmadı. Cihazda bakılacaklar: ses gecikmesi, titreşimin gücü, efekt yazılarının
yeri, efektler oynarken kare süresi, "Animasyonları kaldır" ayarının okunması.
