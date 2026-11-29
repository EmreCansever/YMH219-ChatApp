using System.Net.Sockets;
using ChatCommon;

namespace ChatClient
{
    /// <summary>
    /// TcpClient ile sunucuya bağlanan, mesaj gönderip alan istemci sınıfı.
    /// Arayüzden bağımsızdır; gelen mesajları ve bağlantı durumunu olaylarla bildirir.
    /// </summary>
    public class SohbetIstemcisi
    {
        private MesajBaglantisi? baglanti;
        private CancellationTokenSource? iptalKaynagi;

        public string KullaniciAdi { get; private set; } = string.Empty;
        public bool Bagli => baglanti != null && baglanti.Bagli;

        public event EventHandler<Mesaj>? MesajAlindi;
        public event EventHandler<string[]>? KullaniciListesiGeldi;
        public event EventHandler<string>? BaglantiKesildi;

        /// <summary>
        /// Sunucuya bağlanır ve kullanıcı adıyla katılma isteği gönderir.
        /// Bağlantı kurulamazsa SocketException fırlatır (form yakalar ve kullanıcıya bildirir).
        /// </summary>
        public async Task BaglanAsync(string sunucuAdresi, int port, string kullaniciAdi)
        {
            if (Bagli)
                throw new InvalidOperationException("Zaten bağlısınız.");
            if (string.IsNullOrWhiteSpace(kullaniciAdi))
                throw new ArgumentException("Kullanıcı adı boş olamaz.");
            if (kullaniciAdi.Contains(','))
                throw new ArgumentException("Kullanıcı adı virgül içeremez.");

            var tcp = new TcpClient();
            using (var zamanAsimi = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
            {
                try
                {
                    await tcp.ConnectAsync(sunucuAdresi, port, zamanAsimi.Token);
                }
                catch (OperationCanceledException)
                {
                    tcp.Dispose();
                    throw new TimeoutException("Sunucuya 5 saniye içinde bağlanılamadı.");
                }
                catch
                {
                    tcp.Dispose();
                    throw;
                }
            }

            KullaniciAdi = kullaniciAdi.Trim();
            baglanti = new MesajBaglantisi(tcp);
            iptalKaynagi = new CancellationTokenSource();

            await baglanti.GonderAsync(new Mesaj(MesajTipi.Katil, KullaniciAdi, string.Empty));
            _ = DinleAsync(baglanti, iptalKaynagi.Token);
        }

        public async Task MesajGonderAsync(string metin)
        {
            await GonderAsync(new Mesaj(MesajTipi.Mesaj, KullaniciAdi, metin));
        }

        public async Task OzelMesajGonderAsync(string hedef, string metin)
        {
            await GonderAsync(new Mesaj(MesajTipi.Ozel, KullaniciAdi, metin, hedef));
        }

        private async Task GonderAsync(Mesaj mesaj)
        {
            if (baglanti == null || !Bagli)
                throw new InvalidOperationException("Sunucuya bağlı değilsiniz.");
            if (string.IsNullOrWhiteSpace(mesaj.Icerik))
                throw new ArgumentException("Boş mesaj gönderilemez.");

            await baglanti.GonderAsync(mesaj);
        }

        public async Task BaglantiyiKesAsync()
        {
            if (baglanti == null)
                return;

            try
            {
                await baglanti.GonderAsync(new Mesaj(MesajTipi.Ayril, KullaniciAdi, string.Empty));
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is ObjectDisposedException)
            {
                // sunucu zaten kapanmış olabilir
            }
            Kapat("Bağlantı kullanıcı tarafından kesildi.");
        }

        private async Task DinleAsync(MesajBaglantisi aktifBaglanti, CancellationToken iptal)
        {
            string sebep = "Sunucu bağlantıyı kapattı.";
            try
            {
                while (!iptal.IsCancellationRequested)
                {
                    Mesaj? mesaj = await aktifBaglanti.OkuAsync(iptal);
                    if (mesaj == null)
                        break;

                    if (mesaj.Tip == MesajTipi.KullaniciListesi)
                    {
                        string[] adlar = mesaj.Icerik.Split(',', StringSplitOptions.RemoveEmptyEntries);
                        KullaniciListesiGeldi?.Invoke(this, adlar);
                        continue;
                    }

                    MesajAlindi?.Invoke(this, mesaj);

                    if (mesaj.Tip == MesajTipi.Hata && mesaj.Icerik.Contains("kullanımda"))
                    {
                        sebep = "Kullanıcı adı kullanımda olduğu için sunucu bağlantıyı reddetti.";
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (IOException ex)
            {
                sebep = $"Bağlantı koptu: {ex.Message}";
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            if (baglanti == aktifBaglanti)
                Kapat(sebep);
        }

        private void Kapat(string sebep)
        {
            if (baglanti == null)
                return;

            iptalKaynagi?.Cancel();
            baglanti.Dispose();
            baglanti = null;
            BaglantiKesildi?.Invoke(this, sebep);
        }
    }
}
