using UnityEngine;
using Fusion;
using Fusion.Addons.SimpleKCC;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Starter.Shooter
{
    /// <summary>
    /// Main player script - controls player movement and animations.
    /// </summary>
    public sealed class Player : NetworkBehaviour
    {
        [Header("References")]
        public Health Health;
        public SimpleKCC KCC;
        public PlayerInput Input;
        public Animator Animator;
        public Transform CameraPivot;
        public Transform CameraHandle;
        public Transform ScalingRoot;
        public UINameplate Nameplate;
        public HitboxRoot HitboxRoot;
        public Renderer[] HeadRenderers;
        public GameObject[] FirstPersonOverlayObjects;

        [Header("Movement Setup")]
        public float WalkSpeed = 2f;
        public float JumpImpulse = 10f;
        public float UpGravity = 25f;
        public float DownGravity = 40f;

        [Header("Movement Accelerations")]
        public float GroundAcceleration = 55f;
        public float GroundDeceleration = 25f;
        public float AirAcceleration = 25f;
        public float AirDeceleration = 1.3f;

        [Header("Fire Setup")]
        public LayerMask HitMask;
        public GameObject ImpactPrefab;
        public ParticleSystem MuzzleParticle;
        public Bullet BulletPrefab;
        public Transform FirePoint;

        [Header("Animation Setup")]
        public Transform ChestTargetPosition;
        public Transform ChestBone;

        [Header("Sounds")]
        public AudioSource FireSound;
        public AudioSource FootstepSound;
        public AudioClip JumpAudioClip;
        public AudioClip LandAudioClip;

        [Header("VFX")]
        public ParticleSystem DustParticles;

        [Networked, HideInInspector, Capacity(24), OnChangedRender(nameof(OnNicknameChanged))]
        public string Nickname { get; set; }
        [Networked, HideInInspector]
        public int ChickenKills { get; set; }

        [Networked]
        private Vector3 _moveVelocity { get; set; }
        [Networked, OnChangedRender(nameof(OnJumpingChanged))]
        private NetworkBool _isJumping { get; set; }
        [Networked]
        private Vector3 _hitPosition { get; set; }
        [Networked]
        private Vector3 _hitNormal { get; set; }
        [Networked]
        private int _fireCount { get; set; }
        [Networked]
        public NetworkString<_16> NetworkPlayerName { get; set; }

        // Animation IDs
        private int _animIDSpeedX;
        private int _animIDSpeedZ;
        private int _animIDMoveSpeedZ;
        private int _animIDGrounded;
        private int _animIDPitch;
        private int _animIDShoot;

        private int _visibleFireCount;

        public void Respawn(Vector3 position)
        {
            ChickenKills = 0;
            Health.Revive();

            KCC.SetActive(true);
            KCC.SetPosition(position);
            KCC.SetLookRotation(0f, 0f);

            _moveVelocity = Vector3.zero;
        }

        public override void Spawned()
        {
            if (HasInputAuthority)
    {
        string localName = PlayerPrefs.GetString("PlayerName", "Player_" + Random.Range(100, 999));
        RPC_SetNetworkName(localName);
    }
            if (HasInputAuthority)
            {
                RPC_SetNickname(PlayerPrefs.GetString("PlayerName"));
                Debug.Log("Player spawned " + Object.InputAuthority);
            }

            OnNicknameChanged();
            _visibleFireCount = _fireCount;

            if (HasInputAuthority)
            {
                for (int i = 0; i < HeadRenderers.Length; i++)
                {
                    HeadRenderers[i].shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                }

                int overlayLayer = LayerMask.NameToLayer("FirstPersonOverlay");
                for (int i = 0; i < FirstPersonOverlayObjects.Length; i++)
                {
                    FirstPersonOverlayObjects[i].layer = overlayLayer;
                }

                KCC.Settings.ForcePredictedLookRotation = true;
            }
        }
[Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
public void RPC_SetNetworkName(string name)
{
    NetworkPlayerName = name;
}
        public override void FixedUpdateNetwork()
        {
            if (Health.IsAlive && GetInput<GameplayInput>(out var input))
            {
                ProcessInput(input, Input.PreviousButtons);
            }
            else
            {
                MovePlayer(Vector3.zero, 0f);
            }

            if (KCC.IsGrounded)
            {
                _isJumping = false;
            }

            HitboxRoot.HitboxRootActive = Health.IsAlive;
            KCC.SetActive(Health.IsAlive);
        }

        public override void Render()
        {
            if (HasInputAuthority)
            {
                KCC.SetLookRotation(Input.LookRotation, -90f, 90f);
            }

            var moveSpeed = transform.InverseTransformVector(KCC.RealVelocity);

            Animator.SetFloat(_animIDSpeedX, moveSpeed.x, 0.1f, Time.deltaTime);
            Animator.SetFloat(_animIDSpeedZ, moveSpeed.z, 0.1f, Time.deltaTime);
            Animator.SetBool(_animIDGrounded, KCC.IsGrounded);
            Animator.SetFloat(_animIDPitch, KCC.GetLookRotation(true, false).x, 0.02f, Time.deltaTime);

            FootstepSound.enabled = KCC.IsGrounded && KCC.RealSpeed > 1f;
            ScalingRoot.localScale = Vector3.Lerp(ScalingRoot.localScale, Vector3.one, Time.deltaTime * 8f);

            var emission = DustParticles.emission;
            emission.enabled = KCC.IsGrounded && KCC.RealSpeed > 1f;

            // Kích hoạt âm thanh và hiệu ứng súng phun lửa/khói đầu nòng cho mọi máy
            ShowFireEffects();
        }

        private void Awake()
        {
            AssignAnimationIDs();
        }

        private void LateUpdate()
        {
            if (Health.IsAlive == false)
                return;

            var pitchRotation = KCC.GetLookRotation(true, false);
            CameraPivot.localRotation = Quaternion.Euler(pitchRotation);

            float blendAmount = HasInputAuthority ? 0.05f : 0.2f;
            ChestBone.position = Vector3.Lerp(ChestTargetPosition.position, ChestBone.position, blendAmount);
            ChestBone.rotation = Quaternion.Lerp(ChestTargetPosition.rotation, ChestBone.rotation, blendAmount);

            if (HasInputAuthority)
            {
                Camera.main.transform.SetPositionAndRotation(CameraHandle.position, CameraHandle.rotation);
            }
        }

        private void ProcessInput(GameplayInput input, NetworkButtons previousButtons)
        {
            KCC.SetLookRotation(input.LookRotation, -90f, 90f);

            var moveDirection = KCC.TransformRotation * new Vector3(input.MoveDirection.x, 0f, input.MoveDirection.y);
            var desiredMoveVelocity = moveDirection * WalkSpeed;

            float jumpImpulse = 0f;

            if (KCC.IsGrounded && input.Buttons.WasPressed(previousButtons, EInputButton.Jump))
            {
                jumpImpulse = JumpImpulse;
                _isJumping = true;
            }

            MovePlayer(desiredMoveVelocity, jumpImpulse);

            var pitchRotation = KCC.GetLookRotation(true, false);
            CameraPivot.localRotation = Quaternion.Euler(pitchRotation);

            if (input.Buttons.WasPressed(previousButtons, EInputButton.Fire))
            {
                Fire();
            }
        }

        private void MovePlayer(Vector3 desiredMoveVelocity, float jumpImpulse)
        {
            KCC.SetGravity(KCC.RealVelocity.y >= 0f ? UpGravity : DownGravity);

            float acceleration = desiredMoveVelocity == Vector3.zero
                ? (KCC.IsGrounded ? GroundDeceleration : AirDeceleration)
                : (KCC.IsGrounded ? GroundAcceleration : AirAcceleration);

            _moveVelocity = Vector3.Lerp(_moveVelocity, desiredMoveVelocity, acceleration * Runner.DeltaTime);
            KCC.Move(_moveVelocity, jumpImpulse);
        }

        private void Fire()
        {
            // Cả Client và Server đều tăng biến này để kích hoạt âm thanh súng
            _fireCount++;

            // 1. Xác định vị trí xuất phát thực tế của nòng súng
            Vector3 spawnPosition = FirePoint != null ? FirePoint.position : CameraHandle.position;
            
            // 2. Tính toán điểm ngắm trung tâm màn hình (Tâm ngắm Crosshair) từ vị trí Mắt chuẩn mạng
            Vector3 kccViewPosition = KCC.Data.Position + Vector3.up * 1.6f;
            Vector2 lookRotation = KCC.GetLookRotation(true, true);
            Quaternion networkLookRotation = Quaternion.Euler(lookRotation.x, lookRotation.y, 0f);
            Vector3 lookDirection = networkLookRotation * Vector3.forward;

            Vector3 targetPoint;
            if (Runner.GetPhysicsScene().Raycast(kccViewPosition, lookDirection, out RaycastHit hit, 200f, HitMask))
            {
                targetPoint = hit.point;
            }
            else
            {
                targetPoint = kccViewPosition + (lookDirection * 200f);
            }

            // 3. Hướng bắn chuẩn xác quy tụ từ nòng súng vật lý về phía điểm ngắm
            Vector3 finalFireDirection = (targetPoint - spawnPosition).normalized;
            Quaternion finalFireRotation = Quaternion.LookRotation(finalFireDirection);

            // ==========================================
            // XỬ LÝ CHIA QUYỀN HIỂN THỊ HƯỚNG ĐẠN
            // ==========================================
            if (Object.HasStateAuthority)
            {
                // CHỈ SERVER: Sinh ra viên đạn mạng thực tế để tính sát thương
                Bullet bulletIdx = Runner.Spawn(BulletPrefab, spawnPosition, finalFireRotation, Object.InputAuthority);
                if (bulletIdx != null)
                {
                    bulletIdx.Owner = this;
                }
            }

            if (HasInputAuthority && !Object.HasStateAuthority)
            {
                // CHỈ LOCAL CLIENT (Người bắn): Sinh ngay viên đạn giả vật lý cục bộ
                // Viên đạn này xuất hiện tức thì không có độ trễ mạng (Ping)
                if (BulletPrefab != null)
                {
                    Bullet dummyBullet = Instantiate(BulletPrefab, spawnPosition, finalFireRotation);
                    
                    // Xóa hoàn toàn các thành phần mạng trên viên đạn giả tránh xung đột báo lỗi
                    if (dummyBullet.TryGetComponent<NetworkObject>(out var netObj)) Destroy(netObj);
                    if (dummyBullet.TryGetComponent<Bullet>(out var bulletScript)) Destroy(bulletScript);
                    
                    // Thiết lập thời gian tự hủy cho đạn giả
                    Destroy(dummyBullet.gameObject, BulletPrefab.LifeTime);
                }
            }
        }

       private void ShowFireEffects()
{
    if (_visibleFireCount < _fireCount)
    {
        if (FireSound != null) FireSound.PlayOneShot(FireSound.clip);
        if (MuzzleParticle != null) MuzzleParticle.Play();
        if (Animator != null) Animator.SetTrigger(_animIDShoot);

        // CHỈ LOCAL CLIENT (Người bấm bắn trên máy trạm): Tự sinh đạn giả cục bộ tại đây
        if (HasInputAuthority && !Object.HasStateAuthority)
        {
            if (BulletPrefab != null)
            {
                Vector3 spawnPosition = FirePoint != null ? FirePoint.position : CameraHandle.position;
                
                // Hướng bắn lấy thẳng theo hướng Camera cục bộ của Client (Đảm bảo không bao giờ lệch/ngược hướng)
                Vector3 fireDirection = CameraHandle.forward; 
                Quaternion fireRotation = Quaternion.LookRotation(fireDirection);

                // 1. Sinh viên đạn từ Prefab gốc
                Bullet dummyBullet = Instantiate(BulletPrefab, spawnPosition, fireRotation);
                
                // 2. Gỡ bỏ hoàn toàn các thành phần mạng của Fusion ngay lập tức
                if (dummyBullet.TryGetComponent<NetworkObject>(out var netObj)) Destroy(netObj);
                if (dummyBullet.TryGetComponent<Bullet>(out var bulletScript)) Destroy(bulletScript);
                
                // 3. GẮN SCRIPT DI CHUYỂN CỤC BỘ VÀO: Biến nó thành đạn trực quan tự bay
                VisualBullet visualScript = dummyBullet.gameObject.AddComponent<VisualBullet>();
                
                // Đồng bộ các thông số hiển thị từ Prefab gốc sang script di chuyển mới
                visualScript.Speed = BulletPrefab.Speed;
                visualScript.LifeTime = BulletPrefab.LifeTime;
                visualScript.HitMask = HitMask;
                visualScript.ImpactPrefab = ImpactPrefab;
            }
        }
    }
    _visibleFireCount = _fireCount;
}
        private void AssignAnimationIDs()
        {
            _animIDSpeedX = Animator.StringToHash("SpeedX");
            _animIDSpeedZ = Animator.StringToHash("SpeedZ");
            _animIDGrounded = Animator.StringToHash("Grounded");
            _animIDPitch = Animator.StringToHash("Pitch");
            _animIDShoot = Animator.StringToHash("Shoot");
        }

        private void OnJumpingChanged()
        {
            if (_isJumping)
            {
                AudioSource.PlayClipAtPoint(JumpAudioClip, KCC.Position, 0.5f);
            }
            else
            {
                AudioSource.PlayClipAtPoint(LandAudioClip, KCC.Position, 1f);
            }

            if (HasInputAuthority == false)
            {
                ScalingRoot.localScale = _isJumping ? new Vector3(0.5f, 1.5f, 0.5f) : new Vector3(1.25f, 0.75f, 1.25f);
            }
        }

        private void OnNicknameChanged()
        {
            if (HasInputAuthority) return;
            Nameplate.SetNickname(Nickname);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_SetNickname(string nickname)
        {
            Nickname = nickname;
        }
    }
}