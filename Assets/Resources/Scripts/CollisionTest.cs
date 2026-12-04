using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CollisionTest : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnCollisionEnter(Collision collision)
    {
        // 상대방의 위치를 내 오브젝트 기준의 로컬 좌표로 변환
        Vector3 localPos = transform.InverseTransformPoint(collision.transform.position);

        // 앞뒤(Z축)와 좌우(X축) 중 어떤 축으로 더 가깝게 부딪혔는지 비교
        if (Mathf.Abs(localPos.z) > Mathf.Abs(localPos.x))
        {
            if (localPos.z > 0)
                Debug.Log("전면 충돌 (Front Collision)");
            else
                Debug.Log("후면 충돌 (Rear Collision)");
        }
        else
        {
            if (localPos.x > 0)
                Debug.Log("우측 충돌 (Right Collision)");
            else
                Debug.Log("좌측 충돌 (Left Collision)");
        }
    }
}
