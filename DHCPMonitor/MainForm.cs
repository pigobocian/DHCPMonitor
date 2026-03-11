using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace DHCPMonitor
{
    public partial class MainForm : Form
    {
        // =====================================================
        // Pola
        // =====================================================
        private readonly byte[]       _localMac;
        private readonly DhcpListener _listener;
        private readonly Timer        _cycleTimer;

        private uint                  _currentXid;
        private readonly HashSet<string> _respondingServers
            = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private const int TimerIntervalMs   = 10 * 60 * 1000;   // 10 minut
        private const int ServerWaitMs      = 5_000;             // 5 s na odpowiedzi
        private Timer     _collectTimer;                          // okno zbierania OFFER

        // =====================================================
        // Konstruktor
        // =====================================================
        public MainForm()
        {
            InitializeComponent();

            // MAC lokalnej karty
            _localMac = DhcpPacket.GetLocalMac();

            // Nasłuchiwacz DHCP OFFER
            _listener = new DhcpListener();
            _listener.OfferReceived += OnOfferReceived;
            _listener.ErrorOccurred += OnListenerError;

            // Timer cykliczny (co 10 minut)
            _cycleTimer          = new Timer();
            _cycleTimer.Interval = TimerIntervalMs;
            _cycleTimer.Tick    += (s, e) => SendDiscover("Cykliczne");

            Log("=== DHCP Monitor uruchomiony ===");
            Log($"Adres MAC klienta : {DhcpPacket.MacToString(_localMac)}");
            Log("Aplikacja wymaga uprawnień Administratora (port 68).");
            Log("");

            // Uruchom nasłuchiwacz z tymczasowym XID = 0
            TryStartListener();
        }

        // =====================================================
        // Uruchomienie nasłuchiwacza UDP
        // =====================================================
        private void TryStartListener()
        {
            try
            {
                _listener.Start(0);
                Log("Nasłuchiwanie na porcie UDP 68 — aktywne.");
            }
            catch (Exception ex)
            {
                Log($"BŁĄD uruchomienia nasłuchu: {ex.Message}");
                Log("→ Uruchom aplikację jako Administrator.");
            }
        }

        // =====================================================
        // LOGOWANIE (bezpieczne z dowolnego wątku)
        // =====================================================
        private void Log(string message)
        {
            string line = $"[{DateTime.Now:HH:mm:ss}] {message}";

            if (InvokeRequired)
                BeginInvoke(new Action<string>(AppendLog), line);
            else
                AppendLog(line);
        }

        private void AppendLog(string line)
        {
            richLog.AppendText(line + Environment.NewLine);
            richLog.ScrollToCaret();
        }

        // =====================================================
        // BUDOWANIE I WYSYŁANIE DHCP DISCOVER
        // =====================================================
        private void SendDiscover(string source)
        {
            _respondingServers.Clear();

            // Generuj nowy Transaction ID
            _currentXid = (uint)new Random().Next(1, int.MaxValue);
            _listener.UpdateTransactionId(_currentXid);

            Log("---------------------------------------");
            Log($"Wysyłanie DHCP DISCOVER [{source}]...");
            Log($"MAC            : {DhcpPacket.MacToString(_localMac)}");
            Log($"Transaction ID : 0x{_currentXid:X8}");

            try
            {
                byte[] packet = DhcpPacket.BuildDiscover(_localMac, _currentXid);

                using (var udp = new UdpClient())
                {
                    udp.EnableBroadcast = true;
                    udp.Send(packet, packet.Length,
                             new IPEndPoint(IPAddress.Broadcast, 67));
                }

                Log("Pakiet wysłany → 255.255.255.255:67");
                Log($"Oczekiwanie na DHCP OFFER ({ServerWaitMs / 1000} s)...");

                // Uruchom okno zbierania odpowiedzi
                StartCollectWindow();
            }
            catch (SocketException ex)
            {
                Log($"BŁĄD wysyłania: {ex.Message}");
                Log("→ Upewnij się, że aplikacja działa z uprawnieniami Administratora.");
            }
            catch (Exception ex)
            {
                Log($"BŁĄD: {ex.Message}");
            }
        }

        // =====================================================
        // Okno zbierania odpowiedzi (5 sekund)
        // =====================================================
        private void StartCollectWindow()
        {
            _collectTimer?.Stop();
            _collectTimer?.Dispose();

            _collectTimer          = new Timer();
            _collectTimer.Interval = ServerWaitMs;
            _collectTimer.Tick    += OnCollectWindowExpired;
            _collectTimer.Start();
        }

        private void OnCollectWindowExpired(object sender, EventArgs e)
        {
            _collectTimer.Stop();
            _collectTimer.Dispose();
            _collectTimer = null;

            int count = _respondingServers.Count;

            Log("");
            if (count == 0)
            {
                Log("Brak odpowiedzi — żaden serwer DHCP nie wykryty.");
            }
            else if (count == 1)
            {
                Log($"Wykryto 1 serwer DHCP — sieć wygląda normalnie.");
            }
            else
            {
                string serverList = string.Join(", ", _respondingServers);
                string msg        = $"WYKRYTO {count} SERWERY DHCP: {serverList}";
                Log("");
                Log($"!!! UWAGA: {msg} !!!");
                Log("");
                SendAnomalyNotification(msg);
            }

            Log("---------------------------------------");
        }

        // =====================================================
        // Odebranie DHCP OFFER (wątek nasłuchiwacza → UI)
        // =====================================================
        private void OnOfferReceived(DhcpOfferResult offer)
        {
            // Wywołane z wątku tła → przełącz na wątek UI
            BeginInvoke(new Action(() =>
            {
                _respondingServers.Add(offer.ServerIdentifier);

                Log("");
                Log(">>> DHCP OFFER odebrany <<<");
                Log($"    Serwer DHCP (opcja 54) : {offer.ServerIdentifier}");
                Log($"    IP źródłowe UDP        : {offer.SourceIp}");
                Log($"    Proponowany adres IP   : {offer.OfferedIp}");

                // Sprawdź anomalię od razu po każdej odpowiedzi
                if (_respondingServers.Count > 1)
                {
                    string serverList = string.Join(", ", _respondingServers);
                    Log($"    *** Łącznie odpowiedziało serwerów: {_respondingServers.Count} ***");
                }
            }));
        }

        private void OnListenerError(string error)
        {
            Log($"BŁĄD nasłuchiwacza: {error}");
        }

        // =====================================================
        // *** METODA POWIADOMIEŃ O ANOMALIACH ***
        //
        // Uzupełnij wg potrzeb:
        //   1. Zapis do pliku (aktywny)
        //   2. E-mail przez SMTP (szkielet w komentarzu)
        //   3. Webhook Teams/Slack (szkielet w komentarzu)
        // =====================================================
        public void SendAnomalyNotification(string message)
        {
            string timestamp = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
            string fullMsg   = $"{timestamp} | {message}";

            // --------------------------------------------------
            // 1. ZAPIS DO PLIKU (aktywny)
            // --------------------------------------------------
            try
            {
                string logPath = Path.Combine(
                    Path.GetDirectoryName(Application.ExecutablePath) ?? ".",
                    "dhcp_anomaly.log");

                File.AppendAllText(logPath,
                    fullMsg + Environment.NewLine,
                    Encoding.UTF8);

                Log($"Anomalia zapisana → {logPath}");
            }
            catch (Exception ex)
            {
                Log($"Błąd zapisu pliku anomalii: {ex.Message}");
            }

            // --------------------------------------------------
            // 2. E-MAIL (odkomentuj i uzupełnij dane SMTP)
            // --------------------------------------------------
            /*
            Task.Run(() =>
            {
                try
                {
                    using (var smtp = new System.Net.Mail.SmtpClient("smtp.twojadomena.pl", 587))
                    {
                        smtp.EnableSsl   = true;
                        smtp.Credentials = new NetworkCredential(
                            "monitor@twojadomena.pl", "haslo");

                        var mail = new System.Net.Mail.MailMessage(
                            from:    "monitor@twojadomena.pl",
                            to:      "admin@twojadomena.pl",
                            subject: "[DHCP Monitor] ANOMALIA SIECI",
                            body:    fullMsg);

                        smtp.Send(mail);
                    }
                }
                catch (Exception ex)
                {
                    Log($"Błąd wysyłania e-mail: {ex.Message}");
                }
            });
            */

            // --------------------------------------------------
            // 3. WEBHOOK HTTP (Teams / Slack)
            //    Odkomentuj i wklej swój URL webhooka
            // --------------------------------------------------
            /*
            Task.Run(() =>
            {
                try
                {
                    string webhookUrl = "https://outlook.office.com/webhook/TWOJ_URL";
                    string json       = $"{{\"text\":\"[DHCP Monitor] {message.Replace("\"", "'")}\"}}";

                    using (var wc = new System.Net.WebClient())
                    {
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                        wc.UploadString(webhookUrl, "POST", json);
                    }
                }
                catch (Exception ex)
                {
                    Log($"Błąd wysyłania webhook: {ex.Message}");
                }
            });
            */
        }

        // =====================================================
        // OBSŁUGA PRZYCISKÓW
        // =====================================================
        private void btnSendNow_Click(object sender, EventArgs e)
            => SendDiscover("Ręczne");

        private void btnStart_Click(object sender, EventArgs e)
        {
            btnStart.Enabled = false;
            btnStop.Enabled  = true;
            _cycleTimer.Start();
            Log("=== Automatyczne monitorowanie uruchomione (co 10 minut) ===");
            // Wyślij od razu, bez czekania 10 minut
            SendDiscover("Pierwsze");
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            _cycleTimer.Stop();
            btnStart.Enabled = true;
            btnStop.Enabled  = false;
            Log("=== Automatyczne monitorowanie zatrzymane ===");
        }

        // =====================================================
        // Zamknięcie okna
        // =====================================================
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cycleTimer.Stop();
            _collectTimer?.Stop();
            _listener.Stop();
            base.OnFormClosing(e);
        }
    }
}
