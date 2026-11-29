using System.Net.Sockets;
using System.Text;

namespace ChatCommon
{
    /// <summary>
    /// Bir TcpClient üzerindeki NetworkStream'i StreamReader/StreamWriter ile sarar.
    /// Sunucu ve istemci aynı sınıfı kullanarak satır satır Mesaj gönderip alır.
    /// </summary>
    public class MesajBaglantisi : IDisposable
    {
        private readonly TcpClient tcpIstemci;
        private readonly StreamReader okuyucu;
        private readonly StreamWriter yazici;
        private readonly SemaphoreSlim yazmaKilidi = new SemaphoreSlim(1, 1);
        private bool kapatildi;

        public string UzakAdres { get; }

        public MesajBaglantisi(TcpClient tcpIstemci)
        {
            this.tcpIstemci = tcpIstemci;
            NetworkStream akis = tcpIstemci.GetStream();
            var utf8 = new UTF8Encoding(false);
            okuyucu = new StreamReader(akis, utf8);
            yazici = new StreamWriter(akis, utf8) { AutoFlush = true, NewLine = "\n" };
            UzakAdres = tcpIstemci.Client.RemoteEndPoint?.ToString() ?? "bilinmiyor";
        }

        public bool Bagli => !kapatildi && tcpIstemci.Connected;

        public async Task GonderAsync(Mesaj mesaj)
        {
            if (kapatildi)
                throw new InvalidOperationException("Bağlantı kapalı.");

            await yazmaKilidi.WaitAsync();
            try
            {
                await yazici.WriteLineAsync(mesaj.SatiraCevir());
            }
            finally
            {
                yazmaKilidi.Release();
            }
        }

        /// <summary>
        /// Bir sonraki mesajı okur. Karşı taraf bağlantıyı kapattıysa null döner.
        /// Bozuk satırlar atlanır.
        /// </summary>
        public async Task<Mesaj?> OkuAsync(CancellationToken iptal = default)
        {
            while (!kapatildi)
            {
                string? satir = await okuyucu.ReadLineAsync(iptal);
                if (satir == null)
                    return null;

                Mesaj? mesaj = Mesaj.SatirdanOku(satir);
                if (mesaj != null)
                    return mesaj;
            }
            return null;
        }

        public void Dispose()
        {
            if (kapatildi)
                return;
            kapatildi = true;

            try { yazici.Dispose(); } catch (IOException) { } catch (ObjectDisposedException) { }
            try { okuyucu.Dispose(); } catch (IOException) { } catch (ObjectDisposedException) { }
            tcpIstemci.Close();
            yazmaKilidi.Dispose();
        }
    }
}
