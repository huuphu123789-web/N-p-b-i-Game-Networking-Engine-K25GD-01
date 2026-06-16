using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;

namespace Starter.Shooter
{
    public class UIManager : MonoBehaviour
    {
        [Header("Winner UI Elements")]
        public GameObject winnerPanel;
        public TextMeshProUGUI winnerText;

        void Start()
        {
            if (winnerPanel != null) winnerPanel.SetActive(false);
        }

        public void ShowWinnerScreen(string winnerName)
        {
            if (winnerPanel != null && winnerText != null)
            {
                // Kích hoạt trạng thái kết thúc game để báo hiệu cho toàn hệ thống
                ChatManager.IsGameOver = true;

                winnerPanel.SetActive(true);
                winnerText.text = $"🎉 <color=#FFCC00>{winnerName}</color> CHIẾN THẮNG! 🎉\nĐã bắn hạ 10 con gà đầu tiên!";
                
                // Mở khóa chuột ngay lập tức
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        // --- ĐOẠN CODE CƯỠNG BỨC CHUỘT ---
        // Hàm Update này sẽ liên tục ép Unity phải hiện chuột mỗi frame sau khi game kết thúc,
        // chặn đứng mọi script camera khác đang cố tình giấu chuột đi.
        void Update()
        {
            if (ChatManager.IsGameOver)
            {
                // Nếu các script khác ép chuột về Locked, dòng này sẽ đè lên và ép nhả ra lại
                if (Cursor.lockState != CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.None;
                }
                
                if (!Cursor.visible)
                {
                    Cursor.visible = true;
                }
            }
        }

        public void BackToMenu()
        {
            // Reset lại trạng thái game trước khi chuyển scene
            ChatManager.IsGameOver = false;
            SceneManager.LoadScene(0); 
        }
    }
}