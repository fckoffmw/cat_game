using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Net;
using System.Runtime.InteropServices;
using Steamworks;
using Steamworks.Data;
using Unity.Netcode;
using UnityEngine;

namespace Rooftop
{
    public sealed class SteamSocketsTransport : NetworkTransport, ISocketManager, IConnectionManager
    {
        const int MaxMessageBytes = 512 * 1024;
        const byte Unsequenced = 0;
        const byte Sequenced = 1;

        readonly Queue<(NetworkEvent Kind, ulong Client, byte[] Data, float Time)> events = new();
        readonly Dictionary<ulong, Connection> peers = new();
        readonly Dictionary<ulong, uint> receivedSequences = new();
        byte[] sendBuffer = new byte[2048];
        IPAddress target;
        ushort port;
        uint sendSequence;
        SocketManager listener;
        ConnectionManager dial;

        public override ulong ServerClientId => 0;

        internal void Configure(IPAddress targetAddress, ushort gamePort)
        {
            target = targetAddress;
            port = gamePort;
        }

        public override void Initialize(NetworkManager networkManager = null) { }

        public override bool StartServer()
        {
            try
            {
                listener = SteamNetworkingSockets.CreateNormalSocket(NetAddress.AnyIp(port), this);
                Debug.Log($"PR7 TRANSPORT_LISTEN driver={nameof(SteamSocketsTransport)} route=direct-ip udp={port}");
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError($"PR7 TRANSPORT_LISTEN_FAILED {error.Message}");
                return false;
            }
        }

        public override bool StartClient()
        {
            try
            {
                dial = SteamNetworkingSockets.ConnectNormal(NetAddress.From(target, port), this);
                Debug.Log($"PR7 TRANSPORT_DIAL driver={nameof(SteamSocketsTransport)} route=direct-ip endpoint={target}:{port}");
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"PR7 TRANSPORT_DIAL_FAILED {error.Message}");
                return false;
            }
        }

        public override void Send(ulong clientId, ArraySegment<byte> payload, NetworkDelivery delivery)
        {
            if (!peers.TryGetValue(clientId, out var connection) || payload.Count == 0) return;
            bool sequenced = delivery == NetworkDelivery.UnreliableSequenced;
            bool unreliable = sequenced || delivery == NetworkDelivery.Unreliable;
            int headerSize = sequenced ? sizeof(uint) + 1 : 1;
            int size = headerSize + payload.Count;
            if (size > MaxMessageBytes)
            {
                Debug.LogError($"PR7 TRANSPORT_MESSAGE_TOO_LARGE bytes={size}");
                return;
            }
            if (size > sendBuffer.Length) Array.Resize(ref sendBuffer, size);
            sendBuffer[0] = sequenced ? Sequenced : Unsequenced;
            if (sequenced) BinaryPrimitives.WriteUInt32LittleEndian(sendBuffer.AsSpan(1), unchecked(++sendSequence));
            Buffer.BlockCopy(payload.Array, payload.Offset, sendBuffer, headerSize, payload.Count);
            var type = unreliable ? SendType.NoDelay : SendType.Reliable;
            var result = connection.SendMessage(sendBuffer, 0, size, type | SendType.NoNagle);
            if (!unreliable && result != Result.OK)
            {
                Debug.LogWarning($"PR7 TRANSPORT_SEND_FAILED id={clientId} result={result}");
                if (clientId == ServerClientId) DisconnectLocalClient();
                else DisconnectRemoteClient(clientId);
                Enqueue(NetworkEvent.Disconnect, clientId);
            }
        }

        public override NetworkEvent PollEvent(out ulong clientId, out ArraySegment<byte> payload, out float receiveTime)
        {
            if (events.Count == 0)
            {
                if (listener != null) listener.Receive(64, receiveToEnd: false);
                else if (dial != null && dial.Connected) dial.Receive(64, receiveToEnd: false);
            }
            if (events.TryDequeue(out var item))
            {
                clientId = item.Client;
                payload = item.Data == null ? default : new ArraySegment<byte>(item.Data);
                receiveTime = item.Time;
                return item.Kind;
            }
            clientId = default;
            payload = default;
            receiveTime = default;
            return NetworkEvent.Nothing;
        }

        public override ulong GetCurrentRtt(ulong clientId) =>
            peers.TryGetValue(clientId, out var connection) ? (ulong)Math.Max(0, connection.QuickStatus().Ping) : 0;

        public override void DisconnectRemoteClient(ulong clientId)
        {
            if (listener == null || !peers.TryGetValue(clientId, out var connection)) return;
            Forget(clientId);
            listener.Connected.Remove(connection);
            connection.Close(linger: true);
        }

        public override void DisconnectLocalClient()
        {
            if (dial == null) return;
            var closing = dial;
            dial = null;
            closing.Interface = null;
            closing.Connected = false;
            Forget(ServerClientId);
            closing.Close(linger: true);
        }

        public override void Shutdown()
        {
            DisconnectLocalClient();
            if (listener != null)
            {
                foreach (var connection in listener.Connected) connection.Close(linger: true);
                foreach (var connection in listener.Connecting) connection.Close();
                listener.Connected.Clear();
                listener.Connecting.Clear();
                listener.Interface = null;
                listener.Close();
                listener = null;
            }
            peers.Clear();
            receivedSequences.Clear();
            events.Clear();
            sendSequence = 0;
        }

        void ISocketManager.OnConnecting(Connection connection, ConnectionInfo info)
        {
            var result = connection.Accept();
            if (result == Result.OK) return;
            listener.Connecting.Remove(connection);
            connection.Close();
        }

        void ISocketManager.OnConnected(Connection connection, ConnectionInfo info) =>
            Connected(connection.Id, connection);

        void ISocketManager.OnDisconnected(Connection connection, ConnectionInfo info)
        {
            connection.Close();
            if (Forget(connection.Id)) Disconnected(connection.Id, info);
        }

        void ISocketManager.OnMessage(Connection connection, NetIdentity identity, IntPtr data, int size,
            long messageNumber, long receiveTime, int channel) => Receive(connection.Id, data, size);

        void IConnectionManager.OnConnecting(ConnectionInfo info) { }
        void IConnectionManager.OnConnected(ConnectionInfo info) => Connected(ServerClientId, dial.Connection);

        void IConnectionManager.OnDisconnected(ConnectionInfo info)
        {
            DisconnectLocalClient();
            Disconnected(ServerClientId, info);
        }

        void IConnectionManager.OnMessage(IntPtr data, int size, long messageNumber, long receiveTime, int channel) =>
            Receive(ServerClientId, data, size);

        void Connected(ulong id, Connection connection)
        {
            peers.Add(id, connection);
            Debug.Log($"PR7 TRANSPORT_CONNECTED id={id} driver={nameof(SteamSocketsTransport)} route=direct-ip");
            Enqueue(NetworkEvent.Connect, id);
        }

        void Disconnected(ulong id, ConnectionInfo info)
        {
            Debug.Log($"PR7 TRANSPORT_DISCONNECTED id={id} state={info.State} reason={info.EndReason}");
            Enqueue(NetworkEvent.Disconnect, id);
        }

        bool Forget(ulong id)
        {
            receivedSequences.Remove(id);
            return peers.Remove(id);
        }

        void Receive(ulong id, IntPtr data, int size)
        {
            if (size < 2 || size > MaxMessageBytes || !peers.ContainsKey(id)) return;
            byte kind = Marshal.ReadByte(data);
            int headerSize = 1;
            if (kind == Sequenced)
            {
                headerSize += sizeof(uint);
                if (size <= headerSize) return;
                uint sequence = unchecked((uint)Marshal.ReadInt32(data, 1));
                if (receivedSequences.TryGetValue(id, out uint last) && unchecked((int)(sequence - last)) <= 0) return;
                receivedSequences[id] = sequence;
            }
            else if (kind != Unsequenced) return;
            var payload = new byte[size - headerSize];
            Marshal.Copy(IntPtr.Add(data, headerSize), payload, 0, payload.Length);
            Enqueue(NetworkEvent.Data, id, payload);
        }

        void Enqueue(NetworkEvent kind, ulong id, byte[] data = null) =>
            events.Enqueue((kind, id, data, Time.realtimeSinceStartup));
    }
}
