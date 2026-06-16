using System.Collections.Generic;
using UnityEngine;
using Fusion;
using UnityEngine.SceneManagement;

namespace Starter.Shooter
{
    /// <summary>
    /// Handles player connections (spawning of Player instances) and Game Rules.
    /// </summary>
    public sealed class GameManager : NetworkBehaviour, IPlayerJoined, IPlayerLeft
    {
        public Player PlayerPrefab;

        [Networked]
        public PlayerRef BestHunter { get; set; }
        
        // --- SỬA TẠI ĐÂY: Thêm biến mạng để đồng bộ người chiến thắng và trạng thái kết thúc game ---
        [Networked, OnChangedRender(nameof(OnWinnerChanged))]
        public PlayerRef WinnerPlayerRef { get; set; } = PlayerRef.None;

        [Networked]
        public NetworkString<_16> WinnerName { get; set; } // Lưu tên người thắng (tối đa 16 ký tự)

        public Player LocalPlayer { get; private set; }

        private List<Player> _players = new(32);
        private SpawnPoint[] _spawnPoints;

        // Cấu hình số mạng gà cần thiết để thắng
        private const int KILLS_TO_WIN = 10;

        public override void Spawned()
        {
            _spawnPoints = FindObjectsOfType<SpawnPoint>();
            WinnerPlayerRef = PlayerRef.None; // Reset khi bắt đầu game mới
            WinnerName = string.Empty;
        }

        public override void FixedUpdateNetwork()
        {
            // Nếu đã có người chiến thắng rồi thì dừng check luật game, đóng băng trạng thái
            if (WinnerPlayerRef != PlayerRef.None) return;

            BestHunter = PlayerRef.None;
            int bestHunterKills = 0;

            for (int i = 0; i < _players.Count; i++)
            {
                var player = _players[i];

                if (player.KCC.Position.y < -15f)
                {
                    player.Health.TakeHit(1000);
                }

                if (player.Health.IsFinished)
                {
                    player.Respawn(GetSpawnPosition());
                }

                // Tính toán người bắn nhiều gà nhất hiện tại (Best Hunter)
                if (player.Health.IsAlive && player.ChickenKills > bestHunterKills)
                {
                    bestHunterKills = player.ChickenKills;
                    BestHunter = player.Object.InputAuthority;
                }

                // --- SỬA TẠI ĐÂY: Kiểm tra xem player này đã đạt đủ 15 mạng gà chưa ---
                if (player.ChickenKills >= KILLS_TO_WIN && HasStateAuthority)
        {
            WinnerPlayerRef = player.Object.InputAuthority;
            
            // LẤY TÊN ĐÃ ĐƯỢC ĐỒNG BỘ MẠNG CỦA THẰNG THẮNG
            WinnerName = player.NetworkPlayerName; 
        }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            LocalPlayer = null;
        }

        public override void Render()
        {
            if (LocalPlayer == null || LocalPlayer.Object == null || LocalPlayer.Object.IsValid == false)
            {
                var playerObject = Runner.GetPlayerObject(Runner.LocalPlayer);
                LocalPlayer = playerObject != null ? playerObject.GetComponent<Player>() : null;
            }
        }

        public void PlayerJoined(PlayerRef playerRef)
        {
            if (HasStateAuthority == false)
                return;

            var player = Runner.Spawn(PlayerPrefab, GetSpawnPosition(), Quaternion.identity, playerRef);
            Runner.SetPlayerObject(playerRef, player.Object);

            _players.Add(player);
        }

        public void PlayerLeft(PlayerRef playerRef)
        {
            if (HasStateAuthority == false)
                return;

            int index = _players.FindIndex(t => t.Object.InputAuthority == playerRef);
            if (index >= 0)
            {
                Runner.Despawn(_players[index].Object);
                _players.RemoveAt(index);
            }
        }

        private Vector3 GetSpawnPosition()
        {
            if (_spawnPoints == null || _spawnPoints.Length == 0) return Vector3.zero;
            var spawnPoint = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
            var randomPositionOffset = Random.insideUnitCircle * spawnPoint.Radius;
            return spawnPoint.transform.position + new Vector3(randomPositionOffset.x, 0f, randomPositionOffset.y);
        }

        [Networked]
        public NetworkBool IsReady { get; set; }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RPC_SetReady(NetworkBool ready)
        {
            IsReady = ready;
        }

        // --- SỬA TẠI ĐÂY: Hàm tự động chạy trên TẤT CẢ các máy Client khi phát hiện có người thắng ---
        private void OnWinnerChanged()
{
    if (WinnerPlayerRef != PlayerRef.None)
    {
        // Chuyển WinnerName về kiểu string chuẩn
        string finalWinnerName = WinnerName.ToString(); 
        
        if (string.IsNullOrEmpty(finalWinnerName))
        {
            finalWinnerName = "Người chơi"; // Phòng trường hợp mạng bị delay chưa kịp nhận chuỗi
        }

        Debug.Log($"CLIENT NHẬN ĐƯỢC NGƯỜI THẮNG: {finalWinnerName}");

        // Gọi UI hiển thị
        UIManager uiManager = FindFirstObjectByType<UIManager>();
        if (uiManager != null)
        {
            uiManager.ShowWinnerScreen(finalWinnerName);
        }
    }
}
    }
}