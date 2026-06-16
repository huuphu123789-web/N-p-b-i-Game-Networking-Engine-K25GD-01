using UnityEngine;

namespace Starter.Shooter
{
    public class VisualBullet : MonoBehaviour
    {
        public float Speed = 50f;
        public float LifeTime = 3f;
        public LayerMask HitMask;
        public GameObject ImpactPrefab;

        private void Start()
        {
            // Tự động hủy object sau khoảng thời gian LifeTime nếu không chạm gì
            Destroy(gameObject, LifeTime);
        }

        private void Update()
        {
            // Tính toán khoảng cách di chuyển trong khung hình này
            float dist = Speed * Time.deltaTime;
            Vector3 moveStep = transform.forward * dist;

            // Quét va chạm cục bộ để tạo hiệu ứng nổ/bụi (Impact) trên màn hình Client
            if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, dist, HitMask))
            {
                if (ImpactPrefab != null)
                {
                    Instantiate(ImpactPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                }
                Destroy(gameObject);
                return;
            }

            // Tịnh tiến viên đạn về phía trước
            transform.position += moveStep;
        }
    }
}