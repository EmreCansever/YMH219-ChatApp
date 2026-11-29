using System.Net.Sockets;
using System.Text;
using ChatCommon;

namespace ChatClient
{
    public class IstemciForm : Form
    {
        private readonly SohbetIstemcisi istemci = new SohbetIstemcisi();

        private readonly TextBox txtSunucu = new TextBox();
        private readonly NumericUpDown nudPort = new NumericUpDown();
        private readonly TextBox txtKullanici = new TextBox();
        private readonly Button btnBaglan = new Button();
        private readonly Button btnKes = new Button();
        private readonly Label lblDurum = new Label();
        private readonly RichTextBox rtbMesajlar = new RichTextBox();
        private readonly ListBox lstKullanicilar = new ListBox();
        private readonly CheckBox chkOzel = new CheckBox();
        private readonly TextBox txtMesaj = new TextBox();
        private readonly Button btnGonder = new Button();
        private readonly Button btnGecmisKaydet = new Button();

        public IstemciForm()
        {
            Text = "YMH219 Chat - İstemci";
            Font = new Font("Segoe UI", 10F);
            Size = new Size(860, 580);
            MinimumSize = new Size(720, 460);
            StartPosition = FormStartPosition.CenterScreen;

            ArayuzuOlustur();

            istemci.MesajAlindi += (s, mesaj) => MesajGoster(mesaj);
            istemci.KullaniciListesiGeldi += (s, adlar) => KullanicilariGoster(adlar);
            istemci.BaglantiKesildi += (s, sebep) =>
            {
                SistemMesaji(sebep, Color.Firebrick);
                KullanicilariGoster(Array.Empty<string>());
                DurumuGuncelle();
            };

            DurumuGuncelle();
        }

        private void ArayuzuOlustur()
        {
            var ust = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8), WrapContents = false };
            ust.Controls.Add(Etiket("Sunucu:"));
            txtSunucu.Text = "127.0.0.1";
            txtSunucu.Width = 120;
            ust.Controls.Add(txtSunucu);
            ust.Controls.Add(Etiket("Port:"));
            nudPort.Minimum = 1024;
            nudPort.Maximum = 65535;
            nudPort.Value = 5000;
            nudPort.Width = 80;
            ust.Controls.Add(nudPort);
            ust.Controls.Add(Etiket("Kullanıcı adı:"));
            txtKullanici.Width = 120;
            txtKullanici.MaxLength = 20;
            ust.Controls.Add(txtKullanici);

            btnBaglan.Text = "Bağlan";
            btnBaglan.AutoSize = true;
            btnBaglan.Click += BtnBaglan_Click;
            btnKes.Text = "Bağlantıyı Kes";
            btnKes.AutoSize = true;
            btnKes.Click += async (s, e) => { await istemci.BaglantiyiKesAsync(); DurumuGuncelle(); };
            ust.Controls.Add(btnBaglan);
            ust.Controls.Add(btnKes);

            lblDurum.Dock = DockStyle.Top;
            lblDurum.Height = 28;
            lblDurum.TextAlign = ContentAlignment.MiddleLeft;
            lblDurum.Padding = new Padding(10, 0, 0, 0);
            lblDurum.ForeColor = Color.White;
            lblDurum.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            rtbMesajlar.Dock = DockStyle.Fill;
            rtbMesajlar.ReadOnly = true;
            rtbMesajlar.BackColor = Color.White;
            rtbMesajlar.Font = new Font("Segoe UI", 10.5F);
            var grpMesajlar = new GroupBox { Text = "Mesajlar", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpMesajlar.Controls.Add(rtbMesajlar);

            lstKullanicilar.Dock = DockStyle.Fill;
            lstKullanicilar.IntegralHeight = false;
            chkOzel.Text = "Seçili kişiye özel gönder";
            chkOzel.Dock = DockStyle.Bottom;
            chkOzel.Height = 28;
            var grpKullanicilar = new GroupBox { Text = "Çevrimiçi", Dock = DockStyle.Right, Width = 210, Padding = new Padding(8) };
            grpKullanicilar.Controls.Add(lstKullanicilar);
            grpKullanicilar.Controls.Add(chkOzel);

            var alt = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 44, ColumnCount = 3, Padding = new Padding(8, 4, 8, 4) };
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            txtMesaj.Dock = DockStyle.Fill;
            txtMesaj.PlaceholderText = "Mesajınızı yazıp Enter'a basın...";
            txtMesaj.KeyDown += TxtMesaj_KeyDown;
            btnGonder.Text = "Mesaj Gönder";
            btnGonder.AutoSize = true;
            btnGonder.Click += async (s, e) => await GonderAsync();
            btnGecmisKaydet.Text = "Geçmişi Kaydet";
            btnGecmisKaydet.AutoSize = true;
            btnGecmisKaydet.Click += BtnGecmisKaydet_Click;
            alt.Controls.Add(txtMesaj, 0, 0);
            alt.Controls.Add(btnGonder, 1, 0);
            alt.Controls.Add(btnGecmisKaydet, 2, 0);

            var orta = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 0) };
            orta.Controls.Add(grpMesajlar);
            orta.Controls.Add(grpKullanicilar);

            Controls.Add(orta);
            Controls.Add(alt);
            Controls.Add(lblDurum);
            Controls.Add(ust);
            AcceptButton = null;
        }

        private static Label Etiket(string metin) =>
            new Label { Text = metin, AutoSize = true, Margin = new Padding(6, 7, 3, 3) };

        private async void BtnBaglan_Click(object? sender, EventArgs e)
        {
            btnBaglan.Enabled = false;
            lblDurum.Text = "  Bağlanılıyor...";
            lblDurum.BackColor = Color.DarkOrange;

            try
            {
                await istemci.BaglanAsync(txtSunucu.Text.Trim(), (int)nudPort.Value, txtKullanici.Text);
                SistemMesaji($"{txtSunucu.Text}:{nudPort.Value} adresine \"{istemci.KullaniciAdi}\" olarak bağlanıldı.", Color.SeaGreen);
                txtMesaj.Focus();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message, "Geçersiz Giriş", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SocketException ex)
            {
                MessageBox.Show(this, $"Sunucuya bağlanılamadı. Sunucunun çalıştığından ve adres/portun doğru olduğundan emin olun.\n\n{ex.Message}",
                    "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (TimeoutException ex)
            {
                MessageBox.Show(this, ex.Message, "Zaman Aşımı", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(this, ex.Message, "Bağlantı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (IOException ex)
            {
                MessageBox.Show(this, ex.Message, "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            DurumuGuncelle();
        }

        private async void TxtMesaj_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await GonderAsync();
            }
        }

        private async Task GonderAsync()
        {
            string metin = txtMesaj.Text.Trim();
            if (metin.Length == 0)
                return;

            try
            {
                if (chkOzel.Checked)
                {
                    if (lstKullanicilar.SelectedItem is not string hedef)
                    {
                        MessageBox.Show(this, "Özel mesaj için sağdaki listeden bir kişi seçin.", "Kişi Seçilmedi",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    await istemci.OzelMesajGonderAsync(hedef, metin);
                }
                else
                {
                    await istemci.MesajGonderAsync(metin);
                }
                txtMesaj.Clear();
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is ObjectDisposedException || ex is ArgumentException)
            {
                SistemMesaji($"Mesaj gönderilemedi: {ex.Message}", Color.Firebrick);
                DurumuGuncelle();
            }
        }

        private void MesajGoster(Mesaj mesaj)
        {
            Color renk = mesaj.Tip switch
            {
                MesajTipi.Sistem => Color.SeaGreen,
                MesajTipi.Hata => Color.Firebrick,
                MesajTipi.Ozel => Color.MediumPurple,
                _ => mesaj.Gonderen == istemci.KullaniciAdi ? Color.RoyalBlue : Color.Black
            };
            SatirEkle(mesaj.EkranMetni(), renk);
        }

        private void SistemMesaji(string metin, Color renk)
        {
            SatirEkle($"[{DateTime.Now:HH:mm:ss}] *** {metin}", renk);
        }

        private void SatirEkle(string metin, Color renk)
        {
            rtbMesajlar.SelectionStart = rtbMesajlar.TextLength;
            rtbMesajlar.SelectionLength = 0;
            rtbMesajlar.SelectionColor = renk;
            rtbMesajlar.AppendText(metin + Environment.NewLine);
            rtbMesajlar.ScrollToCaret();
        }

        private void KullanicilariGoster(string[] adlar)
        {
            object? secili = lstKullanicilar.SelectedItem;
            lstKullanicilar.Items.Clear();
            lstKullanicilar.Items.AddRange(adlar);
            if (secili != null && lstKullanicilar.Items.Contains(secili))
                lstKullanicilar.SelectedItem = secili;
            ((GroupBox)lstKullanicilar.Parent!).Text = $"Çevrimiçi ({adlar.Length})";
        }

        private void BtnGecmisKaydet_Click(object? sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = $"sohbet_gecmisi_{DateTime.Now:yyyyMMdd_HHmm}.txt"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                File.WriteAllText(dialog.FileName, rtbMesajlar.Text, Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DurumuGuncelle()
        {
            bool bagli = istemci.Bagli;
            btnBaglan.Enabled = !bagli;
            btnKes.Enabled = bagli;
            txtSunucu.Enabled = !bagli;
            nudPort.Enabled = !bagli;
            txtKullanici.Enabled = !bagli;
            btnGonder.Enabled = bagli;
            txtMesaj.Enabled = bagli;
            lblDurum.Text = bagli ? $"  ● Bağlı: {istemci.KullaniciAdi}" : "  ■ Bağlı değil";
            lblDurum.BackColor = bagli ? Color.FromArgb(46, 125, 50) : Color.FromArgb(97, 97, 97);
            Text = bagli ? $"YMH219 Chat - {istemci.KullaniciAdi}" : "YMH219 Chat - İstemci";
        }

        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (istemci.Bagli)
                await istemci.BaglantiyiKesAsync();
        }
    }
}
