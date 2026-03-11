using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace DHCPMonitor
{
    // =========================================================
    // Nasłuchuje na porcie 68 (UDP) i wywołuje zdarzenie
    // OfferReceived dla każdego odebranego pakietu.
    // Działa we własnym wątku w tle.
    // =========================================================
    internal class DhcpListener : IDisposable
    {
        // -------------------------------------------------------
        // Zdarzenia
        // -------------------------------------------------------
        public event Action<DhcpOfferResult> OfferReceived;
        public event Action<string>          ErrorOccurred;

        // -------------------------------------------------------
        // Stan wewnętrzny
        // -------------------------------------------------------
        private Socket        _socket;
        private Thread        _thread;
        private volatile bool _running;
        private uint          _expectedXid;

        // -------------------------------------------------------
        // Uruchamia nasłuchiwanie
        // -------------------------------------------------------
        public void Start(uint expectedXid)
        {
            _expectedXid = expectedXid;

            if (_running) return;
            _running = true;

            _thread = new Thread(ListenLoop)
            {
                IsBackground = true,
                Name         = "DhcpListenerThread"
            };
            _thread.Start();
        }

        // -------------------------------------------------------
        // Aktualizuje oczekiwany Transaction ID (nowe zapytanie)
        // -------------------------------------------------------
        public void UpdateTransactionId(uint xid)
        {
            _expectedXid = xid;
        }

        // -------------------------------------------------------
        // Zatrzymuje nasłuchiwanie
        // -------------------------------------------------------
        public void Stop()
        {
            _running = false;
            try { _socket?.Close(); } catch { /* ignoruj */ }
        }

        // -------------------------------------------------------
        // Główna pętla wątku
        // -------------------------------------------------------
        private void ListenLoop()
        {
            try
            {
                _socket = new Socket(AddressFamily.InterNetwork,
                                     SocketType.Dgram,
                                     ProtocolType.Udp);

                _socket.SetSocketOption(SocketOptionLevel.Socket,
                                        SocketOptionName.ReuseAddress, true);

                _socket.SetSocketOption(SocketOptionLevel.Socket,
                                        SocketOptionName.Broadcast, true);

                // Timeout co 1s, żeby sprawdzać _running
                _socket.ReceiveTimeout = 1000;

                _socket.Bind(new IPEndPoint(IPAddress.Any, 68));

                byte[]   buffer  = new byte[1024];
                EndPoint remote  = new IPEndPoint(IPAddress.Any, 0);

                while (_running)
                {
                    try
                    {
                        int received = _socket.ReceiveFrom(buffer, ref remote);
                        if (received < 1) continue;

                        byte[] data     = new byte[received];
                        Array.Copy(buffer, data, received);
                        string sourceIp = ((IPEndPoint)remote).Address.ToString();

                        DhcpOfferResult offer =
                            DhcpPacket.TryParseOffer(data, sourceIp, _expectedXid);

                        if (offer != null)
                            OfferReceived?.Invoke(offer);
                    }
                    catch (SocketException ex)
                        when (ex.SocketErrorCode == SocketError.TimedOut)
                    {
                        // Normalny timeout co 1s – sprawdź _running i kontynuuj
                    }
                    catch (SocketException ex)
                        when (ex.SocketErrorCode == SocketError.Interrupted ||
                              ex.SocketErrorCode == SocketError.OperationAborted)
                    {
                        break;  // Socket zamknięty przez Stop()
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(ex.Message);
            }
            finally
            {
                try { _socket?.Close(); } catch { /* ignoruj */ }
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
