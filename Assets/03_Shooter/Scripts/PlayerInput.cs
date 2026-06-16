using UnityEngine;
using Fusion;

namespace Starter.Shooter
{
	public enum EInputButton
	{
		Jump,
		Fire,
	}

	/// <summary>
	/// Input structure sent over network to the server.
	/// </summary>
	public struct GameplayInput : INetworkInput
	{
		public Vector2 LookRotation;
		public Vector2 MoveDirection;
		public NetworkButtons Buttons;
	}

	/// <summary>
	/// PlayerInput handles accumulating player input from Unity and passes the accumulated input to Fusion.
	/// This version of PlayerInput showcases usage of IBeforeUpdate and IAfterTick callbacks.
	/// </summary>
	public sealed class PlayerInput : NetworkBehaviour, IBeforeUpdate, IAfterTick
	{
		[Networked]
		public NetworkButtons PreviousButtons { get; private set; }
		public Vector2 LookRotation => _input.LookRotation;

		private GameplayInput _input;

		public override void Spawned()
		{
			if (HasInputAuthority == false)
				return;

			// Register to Fusion input poll callback
			var networkEvents = Runner.GetComponent<NetworkEvents>();
			networkEvents.OnInput.AddListener(OnInput);
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			if (runner == null)
				return;

			var networkEvents = runner.GetComponent<NetworkEvents>();
			if (networkEvents != null)
			{
				networkEvents.OnInput.RemoveListener(OnInput);
			}
		}

		// BeforeUpdate is called during Unity's Update loop before any OnInput/FixedUpdateNetwork/Render functions are executed.
		// Therefore using BeforeUpdate to accumulate input is slightly more precise than doing so in Update function as the latest input
		// will be already used in FixedUpdateNetwork if it will be called in this update loop. This gets more important the lower render rate the player has.
		void IBeforeUpdate.BeforeUpdate()
{
    if (HasInputAuthority == false) return;

	if (ChatManager.IsGameOver)
    {
        _input.MoveDirection = Vector2.zero;
        _input.LookRotation = Vector2.zero; // Ép góc quay camera về 0
        _input.Buttons.Set(EInputButton.Fire, false);
        _input.Buttons.Set(EInputButton.Jump, false);

        // Nhả chuột ra một cách tự do hoàn toàn
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // VÔ HIỆU HÓA CHÍNH SCRIPT NÀY để nó không giành quyền điều khiển chuột nữa
        this.enabled = false; 
        return; 
    }
    // KIỂM TRA: Nếu ChatManager báo đang mở chat gõ chữ -> Khóa cứng di chuyển lập tức
    if (ChatManager.IsChatting || 
        (UnityEngine.EventSystems.EventSystem.current != null && 
         UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null && 
         UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() != null))
    {
        // Reset sạch lệnh input tránh nhân vật bị trôi lung tung
        _input.MoveDirection = Vector2.zero;
        _input.Buttons.Set(EInputButton.Fire, false);
        _input.Buttons.Set(EInputButton.Jump, false);
        return; // Thoát hàm sớm, không nhận phím WASD vào game
    }

    if (Cursor.lockState != CursorLockMode.Locked)
    {
        _input.MoveDirection = Vector2.zero;
        return;
    }

    // --- LOGIC DI CHUYỂN CHƠI GAME BÌNH THƯỜNG NẰM Ở ĐÂY ---
    _input.LookRotation += new Vector2(-Input.GetAxisRaw("Mouse Y"), Input.GetAxisRaw("Mouse X"));

    var moveDirection = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    _input.MoveDirection = moveDirection.normalized;

    _input.Buttons.Set(EInputButton.Fire, Input.GetButton("Fire1"));
    _input.Buttons.Set(EInputButton.Jump, Input.GetButton("Jump"));
}
		// AfterTick is called after all FixedUpdateNetwork calls on NetworkBehaviours were executed for this tick.
		// It is perfect for actions that should be executed at the end of the tick.
		void IAfterTick.AfterTick()
		{
			// Save current button input (if any) as previous.
			// Previous buttons need to be networked to detect correctly pressed/released events.
			if (GetInput(out GameplayInput input))
			{
				PreviousButtons = input.Buttons;
			}
		}

		// Fusion polls accumulated input. This callback can be executed multiple times in a row if there is a performance spike.
		private void OnInput(NetworkRunner runner, NetworkInput networkInput)
		{
			networkInput.Set(_input);
		}
	}
}
