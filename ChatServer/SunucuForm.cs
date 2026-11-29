using System.Net;
using System.Net.Sockets;
using System.Text;
using ChatCommon;

namespace ChatServer
{
    public class SunucuForm : Form
    {
        private readonly SohbetSunucusu sunucu = new SohbetSunucusu();

        private readonly NumericUpDown nudPort = new NumericUpDown();
        private readonly Button btnBaslat = new Button();
        private readonly Button btnDurdur = new Button();
        private readonly Label lblDurum = new Label();
        private readonly Label lblAdresler = new Label();
        private readonly ListView lvIstemciler = new ListView();
        private readonly ListBox lstGunluk = new ListBox();
        private readonly Button btnGunlukKaydet = new Button();

        public SunucuForm()
        {
            Text = "YMH219 Chat - Sunucu";
            Font = new Font("Segoe UI", 10F);
            Size = new Size(900, 600);
            MinimumSize = new Size(760, 480);
            StartPosition = FormStartPosition.CenterScreen;

            ArayuzuOlustur();

            sunucu.Gunluk += (s, metin) => GunlugeEkle(metin);
            sunucu.IstemciListesiDegisti += (s, e) => IstemcileriGoster();
            sunucu.MesajIletildi += (s, mesaj) => GunlugeEkle(mesaj.EkranMetni());

            DurumuGuncelle();
            lblAdresler.Text = "Bu bilgisayarın adresleri: " + string.Join(", ", YerelAdresler());
        }

        private void ArayuzuOlustur()
        {
            var ust = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8), WrapContents = false };
            ust.Controls.Add(new Label { Text = "Port:", AutoSize = true, Margin = new Padding(3, 7, 3, 3) });
            nudPort.Minimum = 1024;
            nudPort.Maximum = 65535;
            nudPort.Value = 5000;
            nudPort.Width = 90;
            ust.Controls.Add(nudPort);

            btnBaslat.Text = "Sunucuyu Başlat";
            btnBaslat.AutoSize = true;
            btnBaslat.Click += BtnBaslat_Click;
            btnDurdur.Text = "Durdur";
            btnDurdur.AutoSize = true;
            btnDurdur.Click += async (s, e) => { await sunucu.DurdurAsync(); DurumuGuncelle(); };
            ust.Controls.Add(btnBaslat);
            ust.Controls.Add(btnDurdur);

            lblDurum.AutoSize = false;
            lblDurum.Size = new Size(260, 30);
            lblDurum.TextAlign = ContentAlignment.MiddleCenter;
            lblDurum.ForeColor = Color.White;
            lblDurum.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblDurum.Margin = new Padding(16, 2, 3, 3);
            ust.Controls.Add(lblDurum);

            lblAdresler.Dock = DockStyle.Top;
            lblAdresler.Height = 26;
            lblAdresler.Padding = new Padding(10, 0, 0, 0);
            lblAdresler.ForeColor = Color.DimGray;

            lvIstemciler.Dock = DockStyle.Fill;
            lvIstemciler.View = View.Details;
            lvIstemciler.FullRowSelect = true;
            lvIstemciler.GridLines = true;
            lvIstemciler.Columns.Add("Kullanıcı", 140);
            lvIstemciler.Columns.Add("IP : Port", 160);
            lvIstemciler.Columns.Add("Bağlanma", 90);
            lvIstemciler.Columns.Add("Mesaj", 60);
            var grpIstemciler = new GroupBox { Text = "Bağlı istemciler", Dock = DockStyle.Left, Width = 480, Padding = new Padding(8) };
            grpIstemciler.Controls.Add(lvIstemciler);

            lstGunluk.Dock = DockStyle.Fill;
            lstGunluk.IntegralHeight = false;
            lstGunluk.HorizontalScrollbar = true;
            btnGunlukKaydet.Text = "Günlüğü TXT'ye kaydet...";
            btnGunlukKaydet.Dock = DockStyle.Bottom;
            btnGunlukKaydet.Height = 34;
            btnGunlukKaydet.Click += BtnGunlukKaydet_Click;
            var grpGunluk = new GroupBox { Text = "Sunucu günlüğü / mesaj trafiği", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpGunluk.Controls.Add(lstGunluk);
            grpGunluk.Controls.Add(btnGunlukKaydet);

            var orta = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 8, 8) };
            orta.Controls.Add(grpGunluk);
            orta.Controls.Add(grpIstemciler);

            Controls.Add(orta);
            Controls.Add(lblAdresler);
            Controls.Add(ust);
        }

        private void BtnBaslat_Click(object? sender, EventArgs e)
        {
            try
            {
                sunucu.Baslat((int)nudPort.Value);
            }
            catch (SocketException ex)
            {
                MessageBox.Show(this, $"Sunucu başlatılamadı (port {nudPort.Value} kullanımda olabilir):\n{ex.Message}",
                    "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            DurumuGuncelle();
        }

        private void BtnGunlukKaydet_Click(object? sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = $"sunucu_gunlugu_{DateTime.Now:yyyyMMdd_HHmm}.txt"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                File.WriteAllLines(dialog.FileName, lstGunluk.Items.Cast<object>().Select(o => o.ToString() ?? ""), Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DurumuGuncelle()
        {
            bool calisiyor = sunucu.Calisiyor;
            btnBaslat.Enabled = !calisiyor;
            btnDurdur.Enabled = calisiyor;
            nudPort.Enabled = !calisiyor;
            lblDurum.Text = calisiyor ? $"● Çalışıyor (port {sunucu.Port})" : "■ Durduruldu";
            lblDurum.BackColor = calisiyor ? Color.FromArgb(46, 125, 50) : Color.FromArgb(97, 97, 97);
            IstemcileriGoster();
        }

        private void IstemcileriGoster()
        {
            lvIstemciler.BeginUpdate();
            lvIstemciler.Items.Clear();
            foreach (BagliIstemci istemci in sunucu.Istemciler)
            {
                lvIstemciler.Items.Add(new ListViewItem(new[]
                {
                    istemci.KullaniciAdi,
                    istemci.Adres,
                    istemci.BaglanmaZamani.ToString("HH:mm:ss"),
                    istemci.MesajSayisi.ToString()
                }));
            }
            lvIstemciler.EndUpdate();
            Text = $"YMH219 Chat - Sunucu ({sunucu.Istemciler.Count} istemci)";
        }

        private void GunlugeEkle(string metin)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => GunlugeEkle(metin)));
                return;
            }
            lstGunluk.Items.Add(metin);
            lstGunluk.TopIndex = Math.Max(0, lstGunluk.Items.Count - 1);
        }

        private static IEnumerable<string> YerelAdresler()
        {
            try
            {
                return Dns.GetHostAddresses(Dns.GetHostName())
                          .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                          .Select(a => a.ToString())
                          .Prepend("127.0.0.1")
                          .Distinct();
            }
            catch (SocketException)
            {
                return new[] { "127.0.0.1" };
            }
        }

        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (sunucu.Calisiyor)
                await sunucu.DurdurAsync();
        }
    }
}
