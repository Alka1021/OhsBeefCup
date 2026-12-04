using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class PlayerCrash : MonoBehaviour
{
    // 리지드 바디
    private Rigidbody rb;
    public float velocity;
    private Vector3 lastVelocity;

    // 엔진 연기
    private GameObject engineSmoke;

    // 충돌 카메라
    [SerializeField] private Camera mainCam;
    [SerializeField] private Camera crashCam_Front_Left;
    [SerializeField] private Camera crashCam_Front_Right;
    [SerializeField] private Camera crashCam_Rear_Left;
    [SerializeField] private Camera crashCam_Rear_Right;
    [SerializeField] private Camera crashCam_Center;
    [SerializeField] private SphereCollider FL;
    [SerializeField] private SphereCollider FR;
    [SerializeField] private SphereCollider RL;
    [SerializeField] private SphereCollider RR;

    // UI
    [SerializeField] private GameObject crashedUis; // 충돌 관련 UI 캔버스

    public bool isCrashed = false;
    private Camera activeCrashCam;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // 엔진 연기
        engineSmoke = transform.Find("EngineSmoke").gameObject;
        engineSmoke.SetActive(isCrashed);

        // 초기에는 충돌 카메라 비활성화
        if (crashCam_Front_Left != null) crashCam_Front_Left.enabled = false;
        if (crashCam_Front_Right != null) crashCam_Front_Right.enabled = false;
        if (crashCam_Rear_Left != null) crashCam_Rear_Left.enabled = false;
        if (crashCam_Rear_Right != null) crashCam_Rear_Right.enabled = false;
        if (crashCam_Center != null) crashCam_Center.enabled = false;

        // UI 초기화
        if(crashedUis != null) crashedUis.gameObject.SetActive(false);
    }

    void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = lastVelocity.magnitude; // 충돌 직전 속도
        Vector3 contactNormal = collision.contacts[0].normal; // 충돌 지점 법선 벡터
        float angle = Vector3.Angle(transform.forward, contactNormal); // 충돌 각도
        //Debug.Log("충돌 각도: " + angle);
        //Debug.Log("상대 속도: " + impactSpeed);

        // 트래픽 사고
        if (!isCrashed && collision.gameObject.CompareTag("CarTraffic"))
        {
            if (impactSpeed > 30f)
            {
                TriggerTrafficCrash(collision);
            }
        }

        // 벽 사고
        if (!isCrashed && collision.gameObject.CompareTag("Wall") && angle > 130f)
        {
            if (impactSpeed > 50f)
            {
                TriggerWallCrash(collision);
            }
        }
    }

    void CrashBase(Collision collision)
    {
        isCrashed = true;

        // 벽 충돌체 비활성화
        BoxCollider wallCollider = GameObject.FindWithTag("WallCollider").GetComponent<BoxCollider>();
        wallCollider.enabled = false;

        // 엔진 연기 활성화
        engineSmoke.SetActive(isCrashed);

        // UI 메시지 활성화
        if (isCrashed && crashedUis != null)
        {
            Debug.Log("Crash detected! Displaying crash message.");
            crashedUis.gameObject.SetActive(true);
        }

        // 카메라 전환
        if (mainCam != null) mainCam.enabled = false;
        FindPerfectShot();

        // 슬로우 모션 해제
        Time.timeScale = 1.0f; // 게임 속도를 정상으로 복원
        Time.fixedDeltaTime = 0.02f * Time.timeScale; // 물리 연동 끊김 방지

        // 1. 조작 비활성화
        GetComponent<WheelController>().enabled = false;

        // 2. WheelCollider 값 조정
        WheelCollider[] wheels = GetComponentsInChildren<WheelCollider>();
        foreach (var wheel in wheels)
        {
            wheel.motorTorque = 0;
            wheel.brakeTorque = 1000;
            // 서스펜션 스프링 힘을 일시적으로 0으로 만들어 복원력 제거
            JointSpring spring = wheel.suspensionSpring;
            spring.spring = 0f;
            wheel.suspensionSpring = spring;
        }

        // 3. Rigidbody의 회전 저항과 무게중심 변경
        rb.angularDrag = 0.1f;
        rb.centerOfMass = new Vector3(0, 0.5f, 0);
    }

    void TriggerWallCrash(Collision collision)
    {
        CrashBase(collision);

        /*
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
        */

        Vector3 localPos = transform.InverseTransformPoint(collision.transform.position);

        // 4. 충돌 지점을 기준으로 강력한 튕김과 회전력(Torque) 부여
        Vector3 hitPoint = collision.contacts[0].point;
        if (Mathf.Abs(localPos.z) > Mathf.Abs(localPos.x))
        {
            if (localPos.z > 0)
            {
                Debug.Log("전면 충돌 (Front Collision)");
                hitPoint += new Vector3(0, 0, 3);
            }
            else
            {
                Debug.Log("후면 충돌 (Rear Collision)");
                hitPoint += new Vector3(0, 0, -3);
            }
        }
        else
        {
            if (localPos.x > 0)
            {
                Debug.Log("우측 충돌 (Right Collision)");
                hitPoint += new Vector3(3, 0, 3);
            }
            else
            {
                Debug.Log("좌측 충돌 (Left Collision)");
                hitPoint += new Vector3(-3, 0, 3);
            }
        }
        Vector3 pushDirection = (transform.position - hitPoint).normalized;
        pushDirection.y = 10f; // 윗방향으로 힘
        rb.AddForce((pushDirection + Vector3.up * 10f) * rb.velocity.magnitude * 10f, ForceMode.Impulse);

        // 차체가 옆으로 누우며 회전하도록 강력한 회전 토크 추가
        Vector3 spinTorque = new Vector3(Random.Range(-1f, 3f), Random.Range(1f, 3f), Random.Range(-1f, 3f)) * 500f;
        rb.AddTorque(spinTorque, ForceMode.Impulse);

        StartCoroutine(RespawnPlayer());
    }

    void TriggerTrafficCrash(Collision collision)
    {
        CrashBase(collision);

        /*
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
        */

        Vector3 localPos = transform.InverseTransformPoint(collision.transform.position);

        // 4. 충돌 지점을 기준으로 강력한 튕김과 회전력(Torque) 부여
        Vector3 hitPoint = collision.contacts[0].point;
        Vector3 pushDirection = (transform.position - hitPoint).normalized;
        if (Mathf.Abs(localPos.z) > Mathf.Abs(localPos.x))
        {
            if (localPos.z > 0)
            {
                Debug.Log("전면 충돌 (Front Collision)");
                hitPoint += new Vector3(0, 0, -5);
                pushDirection.y = 10f; // 윗방향으로 힘
            }
            else
            {
                Debug.Log("후면 충돌 (Rear Collision)");
                hitPoint += new Vector3(0, 0, -5);
            }
        }
        else
        {
            if (localPos.x > 0)
            {
                Debug.Log("우측 충돌 (Right Collision)");
                hitPoint += new Vector3(3, 0, 3);
            }
            else
            {
                Debug.Log("좌측 충돌 (Left Collision)");
                hitPoint += new Vector3(-3, 0, 3);
            }
        }
        pushDirection = (transform.position - hitPoint).normalized;
        //rb.AddForce((pushDirection + Vector3.up * 1f) * rb.velocity.magnitude * 1f, ForceMode.Impulse);

        // 차체가 옆으로 누우며 회전하도록 강력한 회전 토크 추가
        Vector3 spinTorque = new Vector3(Random.Range(-1f, 3f), Random.Range(1f, 3f), Random.Range(-1f, 3f)) * 100f;
        rb.AddTorque(spinTorque, ForceMode.Impulse);

        StartCoroutine(RespawnPlayer());
    }

    private void FindPerfectShot()
    {
        List<Camera> availableCrashCams = new List<Camera>();

        if(crashCam_Front_Left != null && IsCameraClear(FL))
            availableCrashCams.Add(crashCam_Front_Left);
        if (crashCam_Front_Right != null && IsCameraClear(FR))
            availableCrashCams.Add(crashCam_Front_Right);
        if (crashCam_Rear_Left != null && IsCameraClear(RL))
            availableCrashCams.Add(crashCam_Rear_Left);
        if (crashCam_Rear_Right != null && IsCameraClear(RR))
            availableCrashCams.Add(crashCam_Rear_Right);

        if(availableCrashCams.Count == 0 && crashCam_Center != null)
        {
            availableCrashCams.Add(crashCam_Center);
        }
        
        if(availableCrashCams.Count > 0)
        {
            int randomCamNumber = Random.Range(0, availableCrashCams.Count);
            activeCrashCam = availableCrashCams[randomCamNumber];
            activeCrashCam.enabled = true;
            // 활성화된 크래시캠 위치 고정
            activeCrashCam.transform.SetParent(null);
        }
    }

    bool IsCameraClear(SphereCollider collider)
    {
        if (collider == null) return true;

        Vector3 center = collider.bounds.center;
        float radius = collider.radius * Mathf.Max(collider.transform.lossyScale.x, collider.transform.lossyScale.y, collider.transform.lossyScale.z);

        Collider[] hitColliders = Physics.OverlapSphere(center, radius);
        foreach(var hit in hitColliders)
        {
            if(!hit.transform.IsChildOf(transform))
            {
                return false;
            }
        }

        return true;
    }

    private IEnumerator RespawnPlayer()
    {
        yield return new WaitForSeconds(5f); // 5초 대기

        isCrashed = false;
        // UI 메시지 비활성화
        if (crashedUis != null)
        {
            crashedUis.gameObject.SetActive(false);
        }
        // 슬로우 모션 해제
        Time.timeScale = 1f; // 게임 속도를 정상으로 복원
        Time.fixedDeltaTime = 0.02f; // 물리 연동 복원
        // 차를 원래 상태로 복원
        Destroy(gameObject);
        GameObject playerCarPrefab = Resources.Load<GameObject>("Prefabs/PlayerCar");
        GameObject newCar = Instantiate(playerCarPrefab, Vector3.zero, Quaternion.identity);
    }

    private void Update()
    {
        velocity = rb.velocity.magnitude;
    }

    void FixedUpdate()
    {
        // 충돌 직전의 속도를 매 프레임마다 계속 백업해 둡니다.
        lastVelocity = rb.velocity;
    }

    private void LateUpdate()
    {
        if(isCrashed && activeCrashCam != null)
        {
            activeCrashCam.transform.LookAt(transform);
        }

        if(isCrashed && engineSmoke != null)
        {
            engineSmoke.transform.rotation = Quaternion.LookRotation(transform.up);
        }
    }
}