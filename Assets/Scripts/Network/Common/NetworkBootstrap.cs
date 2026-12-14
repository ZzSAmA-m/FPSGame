using System;
using System.Globalization;
using System.Net;
using Core.ZLog;
using Cysharp.Threading.Tasks;
using kcp2k;
using Mirror;
using Network.Common.Messages;
using UnityEngine;

namespace Network.Common
{
    /// <summary>将应用的启动请求转成 Mirror/KCP 操作。界面和场景切换由上层处理。</summary>
    [RequireComponent(typeof(FPSNetworkManager), typeof(KcpTransport))]
    public sealed class NetworkBootstrap : MonoBehaviour
    {
        private FPSNetworkManager _manager;
        private KcpTransport _transport;

        public bool IsRunning => NetworkClient.active || NetworkServer.active;
        public ushort Port => _transport.Port;
        public event Action ClientStopped
        {
            add => _manager.ClientStopped += value;
            remove => _manager.ClientStopped -= value;
        }

        private void Awake()
        {
            _manager = GetComponent<FPSNetworkManager>();
            _transport = GetComponent<KcpTransport>();
        }

        public static bool TryParseEndpoint(string ip, string port, out IPEndPoint endpoint, out string error)
        {
            endpoint = null;
            string host = ip?.Trim();
            if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase))
                host = IPAddress.Loopback.ToString();

            if (!IPAddress.TryParse(host, out var address) ||
                (!host.Contains(':') && host.Split('.').Length != 4) ||
                address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) ||
                address.Equals(IPAddress.Broadcast))
            {
                error = "请输入有效的 IP 地址";
                return false;
            }

            if (!ushort.TryParse(port?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ||
                number == 0)
            {
                error = "端口范围为 1–65535";
                return false;
            }

            endpoint = new IPEndPoint(address, number);
            error = null;
            return true;
        }

        /// <summary>等待服务器确认协议，期间允许取消。即使对端只建立了 KCP 连接也有超时上限。</summary>
        public async UniTask<bool> ConnectAsync(IPEndPoint endpoint)
        {
            if (IsRunning)
                throw new InvalidOperationException("网络已启动。");

            bool? accepted = null;
            void OnHello(HelloResponse response) => accepted = response.accepted;
            _manager.Bridge.ClientHelloReceived += OnHello;
            try
            {
                SetEndpoint(endpoint);
                _manager.StartClientFromMenu();
                double deadline = Time.realtimeSinceStartupAsDouble + _transport.Timeout / 1000d;
                await UniTask.WaitUntil(() => accepted.HasValue || !NetworkClient.active ||
                    Time.realtimeSinceStartupAsDouble >= deadline, cancellationToken: destroyCancellationToken);
                return accepted == true && NetworkClient.isConnected;
            }
            finally
            {
                _manager.Bridge.ClientHelloReceived -= OnHello;
            }
        }

        public bool EnterClientScene() => _manager.EnterClientScene();

        /// <summary>在已就绪的对局场景中直接启动客户端，供既有调试入口使用。</summary>
        public void StartClient(string ip, string port)
        {
            if (!TryParseEndpoint(ip, port, out var endpoint, out var error))
            {
                ZLog.LogError<NetworkBootstrap>(error);
                return;
            }

            if (IsRunning)
                return;
            SetEndpoint(endpoint);
            _manager.StartClient();
        }

        private void SetEndpoint(IPEndPoint endpoint)
        {
            _manager.networkAddress = endpoint.Address.ToString();
            _transport.Port = (ushort)endpoint.Port;
        }

        public void StartServer() => _manager.StartServer();
        public void StopClient() => _manager.StopClient();
        public void StopServer() => _manager.StopServer();
    }
}
