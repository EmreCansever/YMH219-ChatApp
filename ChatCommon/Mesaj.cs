using System.Text.Encodings.Web;
using System.Text.Json;

namespace ChatCommon
{
    public enum MesajTipi
    {
        Katil,            // İstemci → sunucu: kullanıcı adıyla katılma isteği
        Mesaj,            // Herkese açık sohbet mesajı
        Ozel,             // Tek bir kullanıcıya özel mesaj
        Ayril,            // İstemci → sunucu: bağlantıyı kesme bildirimi
        Sistem,           // Sunucu → istemci: bilgi mesajı (katıldı, ayrıldı vb.)
        KullaniciListesi, // Sunucu → istemci: çevrimiçi kullanıcılar (virgülle ayrılmış)
        Hata              // Sunucu → istemci: hata (ör. kullanıcı adı alınmış)
    }

    /// <summary>
    /// Ağ üzerinden gönderilen mesaj. Her mesaj tek satırlık bir JSON olarak iletilir.
    /// </summary>
    public class Mesaj
    {
        public MesajTipi Tip { get; set; }
        public string Gonderen { get; set; } = string.Empty;
        public string Icerik { get; set; } = string.Empty;
        public string? Hedef { get; set; }
        public DateTime Zaman { get; set; } = DateTime.Now;

        private static readonly JsonSerializerOptions Ayarlar = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public Mesaj()
        {
        }

        public Mesaj(MesajTipi tip, string gonderen, string icerik, string? hedef = null)
        {
            Tip = tip;
            Gonderen = gonderen;
            Icerik = icerik;
            Hedef = hedef;
            Zaman = DateTime.Now;
        }

        /// <summary>
        /// Mesajı satır sonu içermeyen tek satırlık JSON'a çevirir.
        /// </summary>
        public string SatiraCevir()
        {
            return JsonSerializer.Serialize(this, Ayarlar);
        }

        /// <summary>
        /// Gelen satırı mesaja çevirir; bozuk veri gelirse null döner.
        /// </summary>
        public static Mesaj? SatirdanOku(string satir)
        {
            try
            {
                return JsonSerializer.Deserialize<Mesaj>(satir, Ayarlar);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Arayüzde gösterilecek, zaman bilgisi içeren biçim.
        /// </summary>
        public string EkranMetni()
        {
            string saat = Zaman.ToString("HH:mm:ss");
            return Tip switch
            {
                MesajTipi.Mesaj => $"[{saat}] {Gonderen}: {Icerik}",
                MesajTipi.Ozel => $"[{saat}] (özel) {Gonderen} → {Hedef}: {Icerik}",
                MesajTipi.Sistem => $"[{saat}] *** {Icerik}",
                MesajTipi.Hata => $"[{saat}] !!! {Icerik}",
                _ => $"[{saat}] {Tip}: {Icerik}"
            };
        }
    }
}
