using System;
using System.Net.NetworkInformation;

namespace DHCPMonitor
{
    // =========================================================
    // Typy wiadomości DHCP (RFC 2131 / RFC 2132 opcja 53)
    // =========================================================
    internal enum DhcpMessageType : byte
    {
        Discover = 1,
        Offer    = 2,
        Request  = 3,
        Decline  = 4,
        Ack      = 5,
        Nak      = 6,
        Release  = 7,
        Inform   = 8
    }

    // =========================================================
    // Wynik parsowania pakietu DHCP OFFER
    // =========================================================
    internal class DhcpOfferResult
    {
        public string ServerIdentifier { get; set; }   // opcja 54
        public string OfferedIp        { get; set; }   // yiaddr
        public string SourceIp         { get; set; }   // IP nadawcy UDP
        public uint   TransactionId    { get; set; }   // xid
    }

    // =========================================================
    // Budowanie i parsowanie pakietów DHCP
    // =========================================================
    internal static class DhcpPacket
    {
        // Magic Cookie RFC 2131
        private static readonly byte[] MagicCookie = { 99, 130, 83, 99 };

        // -------------------------------------------------------
        // Buduje pakiet DHCP DISCOVER (300 bajtów)
        // -------------------------------------------------------
        public static byte[] BuildDiscover(byte[] macAddress, uint transactionId)
        {
            if (macAddress == null || macAddress.Length < 6)
                throw new ArgumentException("MAC musi mieć 6 bajtów.", nameof(macAddress));

            byte[] packet = new byte[300];  // wypełnione zerami

            // --- Nagłówek BOOTP ---
            packet[0] = 1;   // op    : BOOTREQUEST
            packet[1] = 1;   // htype : Ethernet
            packet[2] = 6;   // hlen  : 6 bajtów (MAC)
            packet[3] = 0;   // hops

            // xid – Transaction ID (big-endian)
            packet[4] = (byte)(transactionId >> 24);
            packet[5] = (byte)(transactionId >> 16);
            packet[6] = (byte)(transactionId >>  8);
            packet[7] = (byte)(transactionId);

            // flags = 0x8000 → odpowiedź broadcast
            packet[10] = 0x80;
            packet[11] = 0x00;

            // chaddr: MAC klienta w bajtach 28–33
            Array.Copy(macAddress, 0, packet, 28, 6);

            // --- Magic Cookie ---
            Array.Copy(MagicCookie, 0, packet, 236, 4);

            // --- Opcje DHCP ---
            int i = 240;

            // Opcja 53: DHCP Message Type = DISCOVER
            packet[i++] = 53;
            packet[i++] = 1;
            packet[i++] = (byte)DhcpMessageType.Discover;

            // Opcja 61: Client Identifier (typ 1 = Ethernet + MAC)
            packet[i++] = 61;
            packet[i++] = 7;
            packet[i++] = 1;
            Array.Copy(macAddress, 0, packet, i, 6);
            i += 6;

            // Opcja 55: Parameter Request List
            packet[i++] = 55;
            packet[i++] = 4;
            packet[i++] = 1;    // Subnet Mask
            packet[i++] = 3;    // Router
            packet[i++] = 15;   // Domain Name
            packet[i++] = 6;    // DNS Servers

            // Opcja 255: End
            packet[i] = 255;

            return packet;
        }

        // -------------------------------------------------------
        // Parsuje odebrany pakiet UDP, zwraca null jeśli nie OFFER
        // -------------------------------------------------------
        public static DhcpOfferResult TryParseOffer(byte[] data, string sourceIp, uint expectedXid)
        {
            if (data == null || data.Length < 240)
                return null;

            // Weryfikacja Magic Cookie
            if (data[236] != MagicCookie[0] || data[237] != MagicCookie[1] ||
                data[238] != MagicCookie[2] || data[239] != MagicCookie[3])
                return null;

            // Weryfikacja Transaction ID
            uint xid = ((uint)data[4] << 24) | ((uint)data[5] << 16) |
                       ((uint)data[6] <<  8) |  (uint)data[7];
            if (xid != expectedXid)
                return null;

            // Offered IP – yiaddr (bajty 16–19)
            string offeredIp = $"{data[16]}.{data[17]}.{data[18]}.{data[19]}";

            // Parsowanie opcji DHCP
            DhcpMessageType msgType  = 0;
            string          serverId = sourceIp;
            int pos = 240;

            while (pos < data.Length)
            {
                byte code = data[pos++];
                if (code == 255) break;           // END
                if (code == 0)   continue;         // PAD

                if (pos >= data.Length) break;
                int len = data[pos++];

                if (pos + len > data.Length) break;

                switch (code)
                {
                    case 53 when len >= 1:
                        msgType = (DhcpMessageType)data[pos];
                        break;

                    case 54 when len >= 4:
                        serverId = $"{data[pos]}.{data[pos+1]}.{data[pos+2]}.{data[pos+3]}";
                        break;
                }

                pos += len;
            }

            if (msgType != DhcpMessageType.Offer)
                return null;

            return new DhcpOfferResult
            {
                TransactionId    = xid,
                OfferedIp        = offeredIp,
                ServerIdentifier = serverId,
                SourceIp         = sourceIp
            };
        }

        // -------------------------------------------------------
        // Odczytuje MAC pierwszego aktywnego interfejsu Ethernet
        // -------------------------------------------------------
        public static byte[] GetLocalMac()
        {
            foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                byte[] mac = nic.GetPhysicalAddress().GetAddressBytes();
                if (mac.Length == 6)
                    return mac;
            }

            // Fallback: losowy MAC z lokalnym prefiksem
            byte[] rnd = new byte[6];
            new Random().NextBytes(rnd);
            rnd[0] = 0x02;
            return rnd;
        }

        public static string MacToString(byte[] mac)
            => mac == null ? "??:??:??:??:??:??"
             : $"{mac[0]:X2}:{mac[1]:X2}:{mac[2]:X2}:{mac[3]:X2}:{mac[4]:X2}:{mac[5]:X2}";
    }
}
