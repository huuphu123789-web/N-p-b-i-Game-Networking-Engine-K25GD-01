using UnityEngine;
using Fusion;

namespace Starter.Shooter
{
    public class Bullet : NetworkBehaviour
    {
        [Header("Bullet Settings")]
        public float Speed = 50f;
        public float LifeTime = 3f;
        public LayerMask HitMask;
        public GameObject ImpactPrefab;
        
        [Networked] public Player Owner { get; set; }
        [Networked] private TickTimer _destroyTimer { get; set; }

        public override void Spawned()
        {
            if (Object.HasStateAuthority)
            {
                _destroyTimer = TickTimer.CreateFromSeconds(Runner, LifeTime);
            }

            // Nếu viên đạn mạng từ Server gửi về máy của chính người bắn, ẩn Mesh của nó đi
            // vì người bắn đã có viên đạn giả trơn tru từ VisualBullet rồi.
            if (Object.HasInputAuthority && !Object.HasStateAuthority)
            {
                if (TryGetComponent<MeshRenderer>(out var mesh)) mesh.enabled = false;
                foreach (var r in GetComponentsInChildren<MeshRenderer>())
                {
                    r.enabled = false;
                }
            }
        }

        public override void FixedUpdateNetwork()
        {
            float dist = Speed * Runner.DeltaTime;
            Vector3 moveStep = transform.forward * dist;
            
            if (Runner.GetPhysicsScene().Raycast(transform.position, transform.forward, out RaycastHit hit, dist, HitMask))
            {
                if (Object.HasStateAuthority)
                {
                    var health = hit.collider.GetComponentInParent<Health>();
                    if (health != null && health.TakeHit(1))
                    {
                        if (health.IsAlive == false && Owner != null)
                        {
                            Owner.ChickenKills += health.GetComponent<Chicken>() != null ? 1 : 0;
                        }
                    }
                    
                    if (ImpactPrefab != null)
                    {
                        Instantiate(ImpactPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                    }

                    Runner.Despawn(Object);
                }
                return;
            }

            transform.position += moveStep;

            if (Object.HasStateAuthority && _destroyTimer.Expired(Runner))
            {
                Runner.Despawn(Object);
            }
        }
    }
}