using UnityEngine;
using TMPro;
using Fusion;
using UnityEngine.UI;
using System.Collections;

public class ChatManager : NetworkBehaviour
{
    [Header("UI References")]
    public TMP_InputField chatInputField;
    public Transform chatContentHolder;
    public GameObject textDisplayPrefab;
    public Scrollbar verticalScrollbar;

    private string _localPlayerName = "Player";

    // Biến static kiểm tra xem người chơi có đang mở chat hay không
    public static bool IsChatting { get; private set; } = false;
    // Thêm biến này để quản lý trạng thái kết thúc game
    public static bool IsGameOver { get; set; } = false;

    void Start()
    {
        if (PlayerPrefs.HasKey("PlayerName"))
        {
            _localPlayerName = PlayerPrefs.GetString("PlayerName");
        }

        // Ban đầu vào game tắt chat hoàn toàn
        chatInputField.text = string.Empty;
        chatInputField.DeactivateInputField();
        IsChatting = false;
    }

    void Update()
    {
        // BẮT SỰ KIỆN NHẤN ENTER
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            // TRƯỜNG HỢP 1: Ô chat đang mở -> Nhấn Enter để GỬI TIN NHẮN
            if (chatInputField.isFocused)
            {
                SendChat();

            }
            // TRƯỜNG HỢP 2: Ô chat đang đóng -> Nhấn Enter để MỞ CHAT và KHÓA DI CHUYỂN
            else
            {
                chatInputField.ActivateInputField();
                IsChatting = true; // Khóa di chuyển của Player ngay lập tức
            }
        }
    }

    public void SendChat()
{
    string originalMessage = chatInputField.text;

    // Nếu ô nhập có chữ thì gửi qua mạng
    if (!string.IsNullOrWhiteSpace(originalMessage))
    {
        if (Runner != null && Runner.IsRunning)
        {
            RPC_BroadcastChatMessage(Runner, _localPlayerName, originalMessage);
        }
        else
        {
            RenderMessageOnUI(_localPlayerName, originalMessage);
        }
    }

    // Xóa chữ trong ô nhập ngay lập tức
    chatInputField.text = string.Empty;
    
    // SỬA TẠI ĐÂY: Sử dụng Coroutine để ép ô chat tắt Focus hoàn toàn một cách an toàn
    StartCoroutine(DisableChatFocusRoutine());

    // Tiêu hủy sự kiện phím Enter của frame này
    if (Event.current != null)
    {
        Event.current.Use();
    }
}

// Hàm Coroutine phụ trợ giúp tắt chat hoàn toàn sau 1 Frame
private IEnumerator DisableChatFocusRoutine()
{
    // Đợi hết frame hiện tại để tránh việc dính phím Enter từ hàm Update
    yield return new WaitForEndOfFrame();
    
    chatInputField.DeactivateInputField(); 
    
    // Thêm dòng này để chắc chắn hủy chọn ô chat khỏi hệ thống UI Unity
    if (UnityEngine.EventSystems.EventSystem.current != null)
    {
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }
    
    IsChatting = false; 
    Debug.Log("Đã tắt chat hoàn toàn, trả lại quyền di chuyển!");
}

    [Rpc(RpcSources.All, RpcTargets.All)]
    public static void RPC_BroadcastChatMessage(NetworkRunner runner, string username, string message)
    {
        ChatManager chatManager = FindFirstObjectByType<ChatManager>();
        if (chatManager != null)
        {
            chatManager.RenderMessageOnUI(username, message);
        }
    }

    private void RenderMessageOnUI(string username, string message)
    {
        GameObject newTextObj = Instantiate(textDisplayPrefab, chatContentHolder);
        TextMeshProUGUI tmpText = newTextObj.GetComponent<TextMeshProUGUI>();
        tmpText.text = $"<color=#00FFCC>[{username}]</color>: {message}";

        if (chatContentHolder.childCount > 30)
        {
            Destroy(chatContentHolder.GetChild(0).gameObject);
        }
        StartCoroutine(ScrollToBottomCoroutine());
    }

    private IEnumerator ScrollToBottomCoroutine()
    {
        yield return new WaitForEndOfFrame();
        if (verticalScrollbar != null) verticalScrollbar.value = 0f;
    }
}