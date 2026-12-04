using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RivalCrash : MonoBehaviour
{
    private Rigidbody rb;
    public bool isTakedown = false;

    // 엔진 연기
    private GameObject engineSmoke;

    [SerializeField] private Camera mainCam;
    [SerializeField] private Camera takedownCam_Rear_Left;
    [SerializeField] private Camera takedownCam_Rear_Right;
    [SerializeField] private Camera takedownCam_Center;
    [SerializeField] private SphereCollider RL;
    [SerializeField] private SphereCollider RR;

    // UI
    [SerializeField] private GameObject takedownUis; // 테이크다운 관련 UI 캔버스

    private bool isLostControl = false;

    private Camera activeTakedownCam;

    private PlayerCrash playerCrash;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        isTakedown = false;

        // 엔진 연기
        engineSmoke = transform.Find("EngineSmoke").gameObject;
        engineSmoke.SetActive(isTakedown);

        // 초기에는 충돌 카메라 비활성화
        if (takedownCam_Rear_Left != null) takedownCam_Rear_Left.enabled = false;
        if (takedownCam_Rear_Right != null) takedownCam_Rear_Right.enabled = false;
        if (takedownCam_Center != null) takedownCam_Center.enabled = false;

        // UI 초기화
        if (takedownUis != null) takedownUis.gameObject.SetActive(false);

        playerCrash = FindObjectOfType<PlayerCrash>();
    }

    void Update()
    {
        if (isTakedown && playerCrash.isCrashed)
        {
            Debug.Log("ddddd");
            StartCoroutine(TakedownEndRoutine(0.2f));
        }
    }
    void LateUpdate()
    {
        if (isTakedown && activeTakedownCam != null)
        {
            activeTakedownCam.transform.LookAt(transform);
        }

        if (isTakedown && engineSmoke != null)
        {
            engineSmoke.transform.rotation = Quaternion.LookRotation(transform.up);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        // 이미 사고 상태가 아니고, 플레이어와 고속으로 부딪혔을 때
        if (!isTakedown && !isLostControl && collision.gameObject.CompareTag("Player"))
        {
            Debug.Log("상대 속도: " + collision.relativeVelocity.magnitude);
            TriggerTakedown(collision, 0.5f);
            if (collision.relativeVelocity.magnitude > 40f)
            {
                //Debug.Log("상대 속도: " + collision.relativeVelocity.magnitude);
                //TriggerTakedown(collision, 0.5f);
            }
            else
            {
                //Debug.Log("상대 속도: " + collision.relativeVelocity.magnitude);
                //StartCoroutine(LoseControl(collision, 3f));
            }
        }
    }

    private IEnumerator LoseControl(Collision collision, float duration)
    {
        isLostControl = true;
        var rivalAi = GetComponent<RivalAI>();
        if (rivalAi != null)
        {
            rivalAi.enabled = false;
            Debug.Log("컨트롤 비활성화");
        }

        yield return new WaitForSeconds(duration);

        if (rivalAi != null)
        {
            rivalAi.enabled = true;
            Debug.Log("컨트롤 재활성화");
        }

        isLostControl = false;
    }

    private void TriggerTakedown(Collision collision, float delay)
    {
        isTakedown = true;

        // 엔진 연기 활성화
        engineSmoke.SetActive(isTakedown);

        // 1. 라이벌의 주행/조향 스크립트 비활성화
        var wheelController = GetComponent<WheelController>();
        if (wheelController != null)
        {
            wheelController.enabled = false;
        }

        // 카메라 전환
        StartCoroutine(FindPerfectShot(delay));

        // 2. WheelCollider 설정 변경 (모터 끄고 브레이크 잠금, 서스펜션 제거)
        WheelCollider[] wheels = GetComponentsInChildren<WheelCollider>();
        foreach (var wheel in wheels)
        {
            wheel.motorTorque = 0;
            wheel.brakeTorque = 1000f;

            JointSpring spring = wheel.suspensionSpring;
            spring.spring = 0f;
            wheel.suspensionSpring = spring;
        }

        // 3. Rigidbody 설정 (자연스러운 뒹굼 연출)
        rb.angularDrag = 0.1f;
        rb.centerOfMass = new Vector3(0, 0.5f, 0);

        // 4. [수정됨] 충돌 지점 기준 튕김 및 회전력 부여
        if (collision.contacts.Length > 0)
        {
            Vector3 hitPoint = collision.contacts[0].point;
            Vector3 pushDirection = (transform.position - hitPoint).normalized;

            // 수직 방향 힘 살짝 추가
            pushDirection.y = 3f;

            // [핵심] 라이벌 속도가 아니라, 충돌 당시의 '상대 속도(충격 강도)'를 곱해줍니다!
            float impactSpeed = collision.relativeVelocity.magnitude;

            // 배수(여기서는 15f)를 키우면 훨씬 시원하게 멀리 날아갑니다.
            rb.AddForce(pushDirection * impactSpeed * 30f, ForceMode.Impulse);
        }

        //// 2. [핵심] 플레이어 차량(`Player`)이 충격으로 같이 멈추거나 들썩이지 않도록 밀어주기
        //Rigidbody playerRb = collision.collider.attachedRigidbody;
        //if (playerRb != null)
        //{
        //    // 플레이어가 속도를 잃지 않고 라이벌을 뚫고 지나가도록 플레이어의 전방으로 추가 힘 부여
        //    playerRb.AddForce(playerRb.transform.forward * (collision.relativeVelocity.magnitude * 10f), ForceMode.Impulse);

        //    // 플레이어 차가 들썩이며 뒤집히는 것을 방지하기 위해 각속도(회전) 살짝 안정화
        //    playerRb.angularDrag = 2f;
        //}

        // 차체가 역동적으로 회전하도록 회전 토크 추가
        Vector3 spinTorque = new Vector3(Random.Range(-3f, 3f), Random.Range(-3f, 3f), Random.Range(-3f, 3f)) * 600f;
        rb.AddTorque(spinTorque, ForceMode.Impulse);

        // 플레이어에게 주는 물리적 영향 차단
        //rb.mass = 1f; // 질량을 높여서 플레이어 차량이 라이벌 차량에 의해 크게 영향을 받지 않도록 함


        StartCoroutine(TakedownEndRoutine(4f));
    }

    private IEnumerator FindPerfectShot(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);

        // 메인캠 비활성화
        if (mainCam != null) mainCam.enabled = false;

        // UI 메시지 활성화
        if (isTakedown && takedownUis != null)
        {
            Debug.Log("Takedown detected! Displaying takedown message.");
            takedownUis.gameObject.SetActive(true);
        }

        // 슬로우 모션
        Time.timeScale = 0.25f; // 게임 속도를 25%로 낮춤 (슬로우 모션)
        Time.fixedDeltaTime = 0.02f * Time.timeScale; // 물리 연동 끊김 방지

        List<Camera> availableTakedownCams = new List<Camera>();

        if (takedownCam_Rear_Left != null && IsCameraClear(RL))
            availableTakedownCams.Add(takedownCam_Rear_Left);
        if (takedownCam_Rear_Right != null && IsCameraClear(RR))
            availableTakedownCams.Add(takedownCam_Rear_Right);

        if (availableTakedownCams.Count == 0 && takedownCam_Center != null)
        {
            availableTakedownCams.Add(takedownCam_Center);
        }

        if (availableTakedownCams.Count > 0)
        {
            int randomCamNumber = Random.Range(0, availableTakedownCams.Count);
            activeTakedownCam = availableTakedownCams[randomCamNumber];
            activeTakedownCam.enabled = true;
            // 활성화된 테이크다운캠 위치 고정
            activeTakedownCam.transform.SetParent(null);
        }
    }

    bool IsCameraClear(SphereCollider collider)
    {
        if (collider == null) return true;

        Vector3 center = collider.bounds.center;
        float radius = collider.radius * Mathf.Max(collider.transform.lossyScale.x, collider.transform.lossyScale.y, collider.transform.lossyScale.z);

        Collider[] hitColliders = Physics.OverlapSphere(center, radius);
        foreach (var hit in hitColliders)
        {
            if (!hit.transform.IsChildOf(transform))
            {
                return false;
            }
        }

        return true;
    }

    private IEnumerator TakedownEndRoutine(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        EndTakedown();
    }

    private void EndTakedown()
    {
        // 슬로우 모션 해제
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        // UI 메시지 비활성화
        if (isTakedown && takedownUis != null)
        {
            takedownUis.gameObject.SetActive(false);
        }

        // 카메라 원래대로 복귀
        if (activeTakedownCam != null)
        {
            activeTakedownCam.enabled = false;
            // 필요하다면 카메라를 다시 원래 위치/부모로 돌려놓거나 파괴할 수 있습니다.
        }
        if (mainCam != null && !playerCrash.isCrashed) mainCam.enabled = true;

        // 라이벌의 주행/조향 스크립트 재활성화 (또는 리스폰 처리)
        var wheelController = GetComponent<WheelController>();
        if (wheelController != null)
        {
            wheelController.enabled = true;
        }

        isTakedown = false;
    }
}