using System.Collections.Generic;
using UnityEngine;

public class RivalAI : MonoBehaviour
{
    public List<AxleInfo> axleInfos; // WheelController와 동일한 축 정보 공유
    public Transform[] waypoints;    // 따라갈 웨이포인트(경유지) 배열
    public float maxMotorTorque = 1000f; // AI 차량 가속 토크
    public float maxSteeringAngle = 30f; // 최대 조향 각도
    public float waypointReachDistance = 7f; // 다음 웨이포인트로 넘어갈 판정 거리
    public float targetSpeed = 50f;      // 목표 주행 속도

    private int currentWaypointIndex = 0;
    private Rigidbody rb;
    private RivalCrash rivalCrash;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rivalCrash = GetComponent<RivalCrash>();
    }

    void FixedUpdate()
    {
        // 웨이포인트가 등록되어 있지 않으면 작동 중지
        //if (waypoints == null || waypoints.Length == 0) return;

        if (rivalCrash.isTakedown) return; // 충돌 상태이면 AI 주행 중지

        // 1. 현재 목표 웨이포인트 방향 계산
        Transform targetWaypoint = waypoints[currentWaypointIndex];
        Vector3 targetDir = targetWaypoint.position - transform.position;
        targetDir.y = 0; // 높이 차이는 무시하고 수평 평면 기준으로 계산

        // 2. 차량 전방 기준으로 웨이포인트까지의 조향 각도 계산
        float steeringAngle = Vector3.SignedAngle(transform.forward, targetDir, Vector3.up);
        steeringAngle = Mathf.Clamp(steeringAngle, -maxSteeringAngle, maxSteeringAngle);

        // 3. 현재 전방 속도 계산 및 모터 토크 조절
        float forwardSpeed = Vector3.Dot(rb.velocity, transform.forward);
        float motor = 0f;

        if (forwardSpeed < targetSpeed)
        {
            motor = maxMotorTorque;
        }

        // 4. 바퀴에 조향 및 모터 토크 적용
        foreach (AxleInfo axleInfo in axleInfos)
        {
            if (axleInfo.steering)
            {
                axleInfo.leftWheel.steerAngle = steeringAngle;
                axleInfo.rightWheel.steerAngle = steeringAngle;
            }

            if (axleInfo.motor)
            {
                axleInfo.leftWheel.motorTorque = motor;
                axleInfo.rightWheel.motorTorque = motor;
            }

            // 평소 주행 시 브레이크는 0으로 해제
            axleInfo.leftWheel.brakeTorque = 0f;
            axleInfo.rightWheel.brakeTorque = 0f;
        }

        // 5. 일정 거리 안에 도달하면 다음 웨이포인트로 인덱스 변경 (순환 구조)
        if (Vector3.Distance(transform.position, targetWaypoint.position) < waypointReachDistance)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        }
    }
}