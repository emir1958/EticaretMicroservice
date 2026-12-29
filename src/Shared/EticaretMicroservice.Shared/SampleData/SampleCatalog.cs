namespace EticaretMicroservice.Shared.SampleData;

// Görseller ön yüzün public/home klasöründen sunulur; ölçüler 3MF modellerinden alınmıştır (bilinmeyen ölçü boş bırakılır).
public record SampleProduct(
    string Id,
    string Name,
    string Category,
    decimal Price,
    decimal? CompareAtPrice,
    int Stock,
    string ImageUrl,
    string Description,
    string Material,
    string Dimensions,
    string Color)
{
    public const int SpinFrameCount = 24;

    // 360° kareleri ana görselle aynı adı taşıyan klasörde durur: /home/ahtapot.png -> /products/ahtapot/spin-00.webp
    public IReadOnlyList<string> SpinFrames
    {
        get
        {
            var slug = Path.GetFileNameWithoutExtension(ImageUrl);
            return Enumerable.Range(0, SpinFrameCount).Select(i => $"/products/{slug}/spin-{i:00}.webp").ToList();
        }
    }
}

// Geliştirme ortamı için örnek katalog. Id'ler sabittir: Catalog ürünleri, Order örnek siparişleri aynı kimlikleri kullanır.
public static class SampleCatalog
{
    private const string Kids = "Çocuk ve Oyun";
    private const string Home = "Ev ve Masa";
    private const string Keychain = "Anahtarlık";
    private const string Figure = "Figür";
    private const string Kitchen = "Mutfak ve Sofra";
    private const string Decor = "Ev Dekoru";
    private const string Hobby = "Oyun ve Hobi";

    public static readonly IReadOnlyList<SampleProduct> Products = new List<SampleProduct>
    {
        new("5a3d1e000000000000000001", "Uğur Böceği Sayma Seti", Kids, 649m, 749m, 24, "/home/ugur-bocegi.png",
            "0'dan 10'a numaralı on bir uğur böceği. Sırtındaki noktaları say, çevir, alttaki rakamla kontrol et; küçük ellerin rahat kavradığı yuvarlak parçalar.",
            "PLA", "Her parça 50 × 57 × 14 mm", "Kırmızı, siyah, beyaz"),
        new("5a3d1e000000000000000002", "İki Katlı Fıstık Kasesi", Home, 449m, null, 18, "/home/fistik-kasesi.png",
            "Üst tablada fıstık, alt haznede kabuk: kabuklar yarıklardan aşağı düşer, masa dağılmaz. Örgü dokulu dış yüzey boşken de dekor gibi durur.",
            "PLA", "151 × 151 × 55 mm", "Pudra bej, adaçayı yeşili"),
        new("5a3d1e000000000000000003", "Eklemli İskelet Anahtarlık", Keychain, 159m, null, 40, "/home/iskelet.png",
            "Kolları, bacakları ve omurgası tek baskıda eklemli çıkan mini iskelet. Anahtarlıkta sallanır, masada poz verir.",
            "PLA", "36 × 57 × 18 mm", "Kemik beyazı"),
        new("5a3d1e000000000000000004", "Kapüşonlu Kalemlik", Home, 399m, 479m, 4, "/home/kalemlik.png",
            "Kapüşonlu sweatshirt formunda kalemlik. Kalemler yakadan girip gövdede durur; çalışma masasına küçük bir gülümseme ekler.",
            "PLA", "115 × 75 × 104 mm", "Mint yeşili"),
        new("5a3d1e000000000000000005", "Örgü Kardan Adam Anahtarlık", Keychain, 159m, null, 30, "/home/kardan-adam.png",
            "Örgü dokulu şapkası ve atkısıyla minik kardan adam. Yılbaşı paketlerine ve kış hediyelerine eşlik eder.",
            "PLA", "45 × 64 × 24 mm", "Beyaz, pembe, turuncu"),
        new("5a3d1e000000000000000006", "Esnek Ahtapot", Kids, 149m, null, 50, "/home/ahtapot.png",
            "Tek parça basılan, eklemli kollarıyla her yöne kıvrılan ahtapot. Elde oynanır, masada durur; montaj gerektirmez.",
            "PLA", "53 × 53 × 22 mm", "Mint yeşili"),
        new("5a3d1e000000000000000007", "Döner Fren Diski Anahtarlık", Keychain, 179m, null, 22, "/home/fren-diski.png",
            "Delikli ve kanallı yüzeyiyle gerçek bir fren diskinin minyatürü. Araba tutkunlarının anahtarlığı için.",
            "PLA", "Ø 36 × 8 mm", "Gümüş gri"),
        new("5a3d1e000000000000000008", "Kurabiye Evi Kalıp Seti", Home, 249m, null, 35, "/home/kurabiye-kalip.png",
            "Zencefilli kurabiye evinin duvar ve çatı parçalarını kesen kalıp seti. Hamuru kes, pişir, parçaları birleştir.",
            "PLA", "En büyük kalıp 135 × 95 × 17 mm", "Bakır turuncusu"),
        new("5a3d1e000000000000000009", "Katlanır Telefon Standı Anahtarlık", Keychain, 129m, null, 60, "/home/telefon-standi.png",
            "Anahtarlıkta taşınan, açılınca telefonu masada tutan katlanır stand. Tek baskıda menteşesiyle birlikte çıkar.",
            "PLA", "73 × 35 × 30 mm", "Antrasit"),
        new("5a3d1e000000000000000010", "Oyun Kumandası Anahtarlık", Keychain, 119m, null, 45, "/home/kumanda.png",
            "İnce profilli oyun kumandası anahtarlığı; tuşlar ve analog çubuklar ayrı renkte basılır.",
            "PLA", "59 × 39 × 3 mm", "Beyaz, siyah"),

        new("5a3d1e000000000000000011", "Spider-Man Mini", Figure, 549m, null, 8, "/home/scene-spider.png",
            "Büyük kafalı chibi oranlarında, çok renkli basılmış mini figür. Raf, masa ya da monitör kenarı için.",
            "PLA", "33 × 32 × 71 mm", "Kırmızı, mavi"),
        new("5a3d1e000000000000000012", "Hulk Mini", Figure, 899m, 999m, 3, "/home/scene-hulk.png",
            "Kaslı gövdesi ve yırtık şortuyla chibi Hulk figürü. Boyasız, renkler doğrudan filamentle basılır.",
            "PLA", "79 × 42 × 102 mm", "Yeşil, mor"),
        new("5a3d1e000000000000000013", "Ghostface Mini", Figure, 449m, null, 12, "/home/scene-ghost.png",
            "Kapüşonlu pelerini ve maskesiyle mini korku figürü. Cadılar bayramı rafının yıldızı.",
            "PLA", "91 × 66 × 133 mm", "Siyah, beyaz"),
        new("5a3d1e000000000000000014", "Iron Man Mini", Figure, 749m, null, 6, "/home/iron-man.png",
            "Zırh çizgileri ve göğüs reaktörüyle chibi Iron Man figürü. Boyasız, çok renkli baskı.",
            "PLA", "", "Kırmızı, altın"),
        new("5a3d1e000000000000000015", "Chibi Deadpool Mini", Figure, 599m, null, 10, "/home/deadpool.png",
            "Sokak stili kapüşonlu ceketiyle chibi Deadpool. Detaylı yüzeyi ve dengeli duruşuyla koleksiyon rafı için.",
            "PLA", "33 × 29 × 70 mm", "Kırmızı, siyah"),

        new("5a3d1e000000000000000016", "Çatal Kaşık Bıçak Tutucu", Kitchen, 349m, null, 20, "/home/catal-kasik-tutucu.png",
            "Çatal, kaşık ve bıçak için üç ayrı silindir bölme ve ortak taban. Tezgâhta ya da sofrada servis takımını dik tutar.",
            "PLA", "Bölme 73 × 73 × 129 mm, taban 250 × 97 mm", "Krem"),
        new("5a3d1e000000000000000017", "Kaşık Dinlendirici", Kitchen, 179m, null, 28, "/home/kasik-dinlendirici.png",
            "Pişirirken kaşığı ve spatulayı tezgâha değdirmeden bırakacağın dinlendirici; damlayan sos haznede kalır.",
            "PETG", "150 × 170 × 70 mm", "Siyah"),
        new("5a3d1e000000000000000018", "Mutfak Organizeri", Kitchen, 299m, null, 16, "/home/mutfak-organizeri.png",
            "Süngeri, fırçayı ve küçük kapları dik tutup suyunu süzen tezgâh organizeri. Lavabo kenarını derli toplu tutar.",
            "PETG", "130 × 230 × 80 mm", "Mavi"),
        new("5a3d1e000000000000000019", "Yuvarlak Bardak Altlığı", Kitchen, 129m, null, 70, "/home/bardak-altligi.png",
            "İnce profilli yuvarlak bardak altlığı. Masayı ıslak bardak izlerinden korur, ikili ya da dörtlü set yapılabilir.",
            "PLA", "Ø 110 × 10 mm", "Siyah"),

        new("5a3d1e000000000000000020", "Japandi Mum Halkası", Decor, 249m, null, 14, "/home/japandi-mum-halkasi.png",
            "Oluklu yüzeyli halka form; tek bir tealight mumu sarar. Sade Japandi çizgisiyle sehpa ve konsol için.",
            "PETG", "Ø 62 × 34 mm", "Beyaz"),
        new("5a3d1e000000000000000021", "Dalgalı Mumluk", Decor, 149m, null, 25, "/home/dalgali-mumluk.png",
            "Dalga gibi kıvrılan uzun gövdesiyle mumluk. Sehpanın ya da yemek masasının ortasında tek parça dekor.",
            "PETG", "210 × 45 × 98 mm", "Beyaz"),
        new("5a3d1e000000000000000022", "Oluklu Saksı", Decor, 199m, null, 30, "/home/oluklu-saksi.png",
            "Dikey oluklu yüzeyli küçük saksı. Sukulent, kaktüs ve küçük iç mekân bitkileri için.",
            "PETG", "Ø 100 × 96 mm", "Beyaz"),
        new("5a3d1e000000000000000023", "Dokulu Mini Vazo", Decor, 179m, null, 26, "/home/dokulu-mini-vazo.png",
            "Elmas dokulu yüzeyiyle mini vazo. Kuru çiçek ve tek dal için; raf ve çalışma masasında sakin bir vurgu.",
            "PLA", "97 × 97 × 120 mm", "Beyaz"),
        new("5a3d1e000000000000000024", "Kristal Zar Kulesi", Hobby, 499m, null, 9, "/home/kristal-zar-kulesi.png",
            "Kristal kayalık formunda zar kulesi. Atılan zar içeride döner ve alttaki tepsiye düşer; masa oyunlarında hile tartışmasını bitirir.",
            "PLA", "216 × 225 × 245 mm", "Beyaz"),
        new("5a3d1e000000000000000025", "Kulaklık ve Kumanda Standı", Hobby, 399m, null, 15, "/home/kulaklik-standi.png",
            "Kulaklığı üstte, kumandayı önde tutan masa standı. Oyun köşesini toplar, kabloları masadan kaldırır.",
            "PLA", "Yaklaşık 150 × 103 × 110 mm", "Beyaz"),
        new("5a3d1e000000000000000026", "Katlanır Zar Kulesi", Hobby, 449m, null, 0, "/home/katlanir-zar-kulesi.png",
            "Kapaklı çıkışı olan, oyun bitince düz katlanıp kutuya giren zar kulesi. Masa oyunu çantasında yer kaplamaz.",
            "PLA", "Her yarı 158 × 222 mm", "Beyaz"),
    };
}
