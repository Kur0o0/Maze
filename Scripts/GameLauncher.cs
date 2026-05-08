using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameLauncher : MonoBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] private NetworkRunner _runnerPrefab;
    [SerializeField] private NetworkObject _playerPrefab;
    [SerializeField] private Transform _spawnPoint;

    private NetworkRunner _runner;
    private Dictionary<PlayerRef, NetworkObject> _players = new Dictionary<PlayerRef, NetworkObject>();
    private HashSet<PlayerRef> _spawningPlayers = new HashSet<PlayerRef>(); 
    private bool _callbacksAdded = false; 

    private async void StartGame(GameMode mode)
    {
        if (_runner != null && _runner.State != NetworkRunner.States.Shutdown)
        {
            Debug.LogWarning("Runner đang chạy, bỏ qua!");
            return;
        }

        if (_runner == null)
        {
            _runner = Instantiate(_runnerPrefab);
        }

     
        if (!_callbacksAdded)
        {
            _runner.AddCallbacks(this);
            _callbacksAdded = true;
        }

        _runner.ProvideInput = true;

        var result = await _runner.StartGame(new StartGameArgs()
        {
            GameMode = mode,
            SessionName = "MazeRoom", 
            Scene = SceneRef.FromIndex(0),
            SceneManager = _runner.GetComponent<NetworkSceneManagerDefault>(),
            PlayerCount = 2,
            ConnectionToken = null,
            CustomLobbyName = null,
        });

        if (result.Ok)
        {
            Debug.Log($"✅ {mode} thành công!");
        }
        else
        {
            Debug.LogError($"❌ Thất bại: {result.ErrorMessage}");
        }
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[OnPlayerJoined] player={player.PlayerId}, IsServer={runner.IsServer}");

        if (!runner.IsServer) return;

        if (_spawningPlayers.Contains(player) || _players.ContainsKey(player))
        {
            Debug.Log($"Player {player.PlayerId} đã được xử lý, bỏ qua");
            return;
        }

        _spawningPlayers.Add(player);

        var spawnPos = _spawnPoint != null ? _spawnPoint.position : Vector3.zero;
        var obj = runner.Spawn(_playerPrefab, spawnPos, Quaternion.identity, player);

        if (obj != null)
        {
            _players[player] = obj;
            Debug.Log($"✅ Spawned player {player.PlayerId} tại {spawnPos} (Total: {_players.Count})");
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        _spawningPlayers.Remove(player); 

        if (_players.TryGetValue(player, out var obj))
        {
            runner.Despawn(obj);
            _players.Remove(player);
        }
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
        Debug.Log($"✅ Scene loaded on {(runner.IsServer ? "Host" : "Client")}");
    }

    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress address, NetConnectFailedReason reason) { Debug.Log($"❌ Connect failed: {reason}"); }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { request.Accept(); }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { Debug.Log($"⚠️ Disconnected: {reason}"); }
    public void OnDisconnectedFromServer(NetworkRunner runner) { Debug.Log("⚠️ Disconnected"); }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        var data = new NetworkInputData();
        data.Direction = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );
        input.Set(data);
    }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnRender(NetworkRunner runner) { }

    private void OnGUI()
    {
        if (_runner == null || _runner.State == NetworkRunner.States.Shutdown)
        {
            if (GUI.Button(new Rect(10, 10, 150, 40), "HOST"))
                StartGame(GameMode.Host);
            if (GUI.Button(new Rect(10, 60, 150, 40), "JOIN"))
                StartGame(GameMode.Client);
        }
        else
        {
            GUI.Label(new Rect(10, 10, 300, 40), $"Players: {_players.Count}");
            if (GUI.Button(new Rect(10, 60, 150, 40), "DISCONNECT"))
            {
                _callbacksAdded = false; 
                _spawningPlayers.Clear();
                _players.Clear();
                _runner.Shutdown();
            }
        }
    }
}