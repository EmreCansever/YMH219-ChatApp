using System.Net;
using System.Net.Sockets;
using ChatCommon;

namespace ChatServer
{
    /// <summary>
    /// Sunucuya bağlı bir istemcinin bilgileri.
    /// </summary>
    public class BagliIstemci
    {
        public string KullaniciAdi { get; set; } = string.Empty;
        public string Adres { get; }
        public DateTime BaglanmaZamani { get; }
        public int MesajSayisi { get; set; }
        public MesajBaglantisi Baglanti { get; }

        public BagliIstemci(MesajBaglantisi baglanti)
        {
            Baglanti = baglanti;
            Adres = baglanti.UzakAdres;
            BaglanmaZamani = DateTime.Now;
        }
    }

    /// <summary>
    /// TcpListener ile istemcileri kabul eden, mesajları herkese veya özel olarak ileten sohbet sunucusu.
    /// Arayüzden bağımsızdır; olaylar (event) ile formu bilgilendirir.
    /// </summary>
    public class SohbetSunucusu
    {
        private TcpListener? dinleyici;
        private CancellationTokenSource? iptalKaynagi;
        private readonly List<BagliIstemci> istemciler = new List<BagliIstemci>();
        private readonly object kilit = new object();

        public bool Calisiyor { get; private set; }
        public int Port { get; private set; }

        public event EventHandler<string>? Gunluk;
        public event EventHandler? IstemciListesiDegisti;
        public event EventHandler<Mesaj>? MesajIletildi;

        public IReadOnlyList<BagliIstemci> Istemciler
        {
            get { lock (kilit) return istemciler.ToList(); }
        }

        public void Baslat(int port)
        {
            if (Calisiyor)
                return;

            dinleyici = new TcpListener(IPAddress.Any, port);
            dinleyici.Start(); // port kullanılıyorsa SocketException fırlatır; form yakalar
            Port = port;
            Calisiyor = true;
            iptalKaynagi = new CancellationTokenSource();
            GunlukYaz($"Sunucu başlatıldı. Port: {port}");
            _ = BaglantilariKabulEtAsync(iptalKaynagi.Token);
        }

        public async Task DurdurAsync()
        {
            if (!Calisiyor)
                return;

            Calisiyor = false;
            iptalKaynagi?.Cancel();
            dinleyici?.Stop();

            foreach (BagliIstemci istemci in Istemciler)
            {
                try
                {
                    await istemci.Baglanti.GonderAsync(new Mesaj(MesajTipi.Sistem, "Sunucu", "Sunucu kapatıldı."));
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is ObjectDisposedException)
                {
                    // istemci zaten kopmuş olabilir
                }
                istemci.Baglanti.Dispose();
            }

            lock (kilit) istemciler.Clear();
            IstemciListesiDegisti?.Invoke(this, EventArgs.Empty);
            GunlukYaz("Sunucu durduruldu.");
        }

        private async Task BaglantilariKabulEtAsync(CancellationToken iptal)
        {
            while (!iptal.IsCancellationRequested && dinleyici != null)
            {
                try
                {
                    TcpClient tcp = await dinleyici.AcceptTcpClientAsync(iptal);
                    _ = IstemciyiDinleAsync(new BagliIstemci(new MesajBaglantisi(tcp)), iptal);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (SocketException ex)
                {
                    if (!Calisiyor) break;
                    GunlukYaz($"Bağlantı kabul hatası: {ex.Message}");
                }
            }
        }

        private async Task IstemciyiDinleAsync(BagliIstemci istemci, CancellationToken iptal)
        {
            GunlukYaz($"Yeni bağlantı: {istemci.Adres}");
            bool katildi = false;

            try
            {
                // İlk mesaj kullanıcı adıyla katılma isteği olmalıdır.
                Mesaj? ilk = await istemci.Baglanti.OkuAsync(iptal);
                if (ilk == null || ilk.Tip != MesajTipi.Katil || string.IsNullOrWhiteSpace(ilk.Gonderen))
                {
                    GunlukYaz($"{istemci.Adres} geçersiz katılma isteği gönderdi, bağlantı kapatıldı.");
                    return;
                }

                string ad = ilk.Gonderen.Trim();
                if (KullaniciAdiAlinmis(ad))
                {
                    await istemci.Baglanti.GonderAsync(new Mesaj(MesajTipi.Hata, "Sunucu", $"\"{ad}\" kullanıcı adı zaten kullanımda."));
                    GunlukYaz($"{istemci.Adres} reddedildi: \"{ad}\" adı kullanımda.");
                    return;
                }

                istemci.KullaniciAdi = ad;
                lock (kilit) istemciler.Add(istemci);
                katildi = true;
                IstemciListesiDegisti?.Invoke(this, EventArgs.Empty);
                GunlukYaz($"{ad} ({istemci.Adres}) sohbete katıldı.");

                await istemci.Baglanti.GonderAsync(new Mesaj(MesajTipi.Sistem, "Sunucu", $"Hoş geldin {ad}! Çevrimiçi: {Istemciler.Count} kişi."));
                await HerkeseGonderAsync(new Mesaj(MesajTipi.Sistem, "Sunucu", $"{ad} sohbete katıldı."), haric: istemci);
                await KullaniciListesiniYayinlaAsync();

                while (!iptal.IsCancellationRequested)
                {
                    Mesaj? mesaj = await istemci.Baglanti.OkuAsync(iptal);
                    if (mesaj == null || mesaj.Tip == MesajTipi.Ayril)
                        break;

                    // Gönderen adını sunucu belirler; istemci başkası adına mesaj atamaz.
                    mesaj.Gonderen = istemci.KullaniciAdi;
                    mesaj.Zaman = DateTime.Now;
                    istemci.MesajSayisi++;

                    if (mesaj.Tip == MesajTipi.Mesaj)
                    {
                        await HerkeseGonderAsync(mesaj);
                        MesajIletildi?.Invoke(this, mesaj);
                    }
                    else if (mesaj.Tip == MesajTipi.Ozel && !string.IsNullOrWhiteSpace(mesaj.Hedef))
                    {
                        await OzelGonderAsync(istemci, mesaj);
                    }
                    IstemciListesiDegisti?.Invoke(this, EventArgs.Empty);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (IOException ex)
            {
                GunlukYaz($"{IstemciAdi(istemci)} bağlantı hatası: {ex.Message}");
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                istemci.Baglanti.Dispose();
                if (katildi)
                {
                    lock (kilit) istemciler.Remove(istemci);
                    IstemciListesiDegisti?.Invoke(this, EventArgs.Empty);
                    GunlukYaz($"{istemci.KullaniciAdi} ayrıldı.");
                    if (Calisiyor)
                    {
                        await HerkeseGonderAsync(new Mesaj(MesajTipi.Sistem, "Sunucu", $"{istemci.KullaniciAdi} sohbetten ayrıldı."));
                        await KullaniciListesiniYayinlaAsync();
                    }
                }
            }
        }

        private async Task OzelGonderAsync(BagliIstemci gonderen, Mesaj mesaj)
        {
            BagliIstemci? hedef = Istemciler.FirstOrDefault(i =>
                string.Equals(i.KullaniciAdi, mesaj.Hedef, StringComparison.OrdinalIgnoreCase));

            if (hedef == null)
            {
                await GuvenliGonderAsync(gonderen, new Mesaj(MesajTipi.Hata, "Sunucu", $"\"{mesaj.Hedef}\" adlı kullanıcı bulunamadı."));
                return;
            }

            await GuvenliGonderAsync(hedef, mesaj);
            if (hedef != gonderen)
                await GuvenliGonderAsync(gonderen, mesaj);
            GunlukYaz($"Özel mesaj: {gonderen.KullaniciAdi} → {hedef.KullaniciAdi}");
        }

        private async Task HerkeseGonderAsync(Mesaj mesaj, BagliIstemci? haric = null)
        {
            foreach (BagliIstemci istemci in Istemciler)
            {
                if (istemci != haric)
                    await GuvenliGonderAsync(istemci, mesaj);
            }
        }

        private async Task KullaniciListesiniYayinlaAsync()
        {
            string liste = string.Join(",", Istemciler.Select(i => i.KullaniciAdi));
            await HerkeseGonderAsync(new Mesaj(MesajTipi.KullaniciListesi, "Sunucu", liste));
        }

        private async Task GuvenliGonderAsync(BagliIstemci istemci, Mesaj mesaj)
        {
            try
            {
                await istemci.Baglanti.GonderAsync(mesaj);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is ObjectDisposedException)
            {
                GunlukYaz($"{IstemciAdi(istemci)} adresine mesaj gönderilemedi: {ex.Message}");
            }
        }

        private bool KullaniciAdiAlinmis(string ad)
        {
            return Istemciler.Any(i => string.Equals(i.KullaniciAdi, ad, StringComparison.OrdinalIgnoreCase))
                   || string.Equals(ad, "Sunucu", StringComparison.OrdinalIgnoreCase);
        }

        private static string IstemciAdi(BagliIstemci istemci)
        {
            return string.IsNullOrEmpty(istemci.KullaniciAdi) ? istemci.Adres : istemci.KullaniciAdi;
        }

        private void GunlukYaz(string metin)
        {
            Gunluk?.Invoke(this, $"[{DateTime.Now:HH:mm:ss}] {metin}");
        }
    }
}
