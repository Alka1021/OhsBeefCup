using UnityEngine;

public class WallSlide : MonoBehaviour
{
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnCollisionStay(Collision collision)
    {
        // 1. 레이어가 "Wall"인 경우 작동
        if (collision.gameObject.layer == LayerMask.NameToLayer("Wall"))
        {
            if (collision.contacts.Length > 0)
            {
                // 2. 충돌점들의 법선(Normal) 평균 구하기
                Vector3 averageNormal = Vector3.zero;
                for (int i = 0; i < collision.contacts.Length; i++)
                {
                    averageNormal += collision.contacts[i].normal;
                }
                averageNormal.Normalize();

                Vector3 incomingVelocity = rb.velocity;
                float speed = incomingVelocity.magnitude;

                // 3. 정면 충돌인지 비스듬한 충돌인지 판단 (Dot product 활용)
                // 차량이 이동하는 방향과 벽 법선이 정반대일수록 -1에 가까워집니다. (완전한 정면)
                float hitDot = Vector3.Dot(incomingVelocity.normalized, averageNormal);

                // 만약 정면 충돌에 가깝다면(-0.6보다 작으면, 즉 정면에 가까운 각도면)
                if (hitDot < -0.6f)
                {
                    // 강제 슬라이딩을 시키지 않고, 벽 평면에 투영된 속도로 자연스럽게 감속/정지 유도
                    rb.velocity = Vector3.ProjectOnPlane(incomingVelocity, averageNormal) * 0.7f;
                    return; // 아래의 슬라이딩 로직을 타지 않고 종료
                }

                // 4. 측면(비스듬하게) 부딪힌 경우: 번아웃처럼 벽을 타고 매끄럽게 미끄러짐
                Vector3 tangent = Vector3.Cross(averageNormal, Vector3.up);
                if (Vector3.Dot(tangent, incomingVelocity) < 0)
                {
                    tangent = -tangent; // 차량이 진행하던 방향 쪽으로 접선 방향 보정
                }

                Vector3 slideVelocity = Vector3.ProjectOnPlane(incomingVelocity, averageNormal);

                // 속도가 너무 죽는 경우 슬라이딩 속도로 보정
                if (slideVelocity.magnitude < speed * 0.4f)
                {
                    slideVelocity = tangent * (speed * 0.75f);
                }

                // 최종 속도 및 회전 안정화 적용
                rb.velocity = slideVelocity * 0.98f;
                rb.angularVelocity *= 0.9f;
            }
        }
    }
}