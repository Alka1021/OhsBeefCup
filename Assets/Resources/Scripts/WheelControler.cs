using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class WheelController : MonoBehaviour
{
    public List<AxleInfo> axleInfos; // 축 정보

    public float maxMotorTorque; // 최대 토크
    public float currentMaxSpeed; // 현재 최고 속도
    public float maxSpeed = 60f; // 최대 속도
    public float boostMaxSpeed = 100f; // 부스트 전용 최고 속도
    public float boostForce = 1500f; // 부스트 순간가속

    public float maxSteeringAngle; // 조향 각도
    public float steeringSpeed = 10f; // 조향 속도
    private float currentSteering = 0f; // 부드러운 조향각

    public float maxBrakeTorque; // 최대 브레이크 토크

    public Vector3 centerOfMassOffset; // 무게중심 오프셋
    private Rigidbody rb; // 리지드바디

    private Camera cam; // 메인 카메라

    private PlayerCrash playerCrash;

    public void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMassOffset;

        playerCrash = GetComponent<PlayerCrash>();
    }

    public void Update()
    {

    }

    public void FixedUpdate()
    {
        // 메인 카메라 찾기
        if (cam == null)
        {
            cam = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
        }



        float motorInput = Input.GetAxis("Vertical");

        bool isHandBraking = Input.GetKey(KeyCode.Space);

        bool isBoosting;
        if (motorInput > 0f)
        {
            isBoosting = Input.GetKey(KeyCode.LeftShift);
        }
        else
        {
            isBoosting = false;
        }

        // 부스트 카메라
        if (isBoosting && !playerCrash.isCrashed)
        {
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 70, Time.deltaTime * 5f);
        }
        else
        {
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 60, Time.deltaTime * 5f);
        }

        // 부스트 상태에 따라 최고 속도 한계 전환
        if (isBoosting)
        {
            currentMaxSpeed = boostMaxSpeed;
        }
        else
        {
            currentMaxSpeed = maxSpeed;
        }

        // 1. 목표 조향 입력 계산
        float targetSteering = maxSteeringAngle * Input.GetAxis("Horizontal");

        // 2. [핵심] 현재 조향각에서 목표 조향각으로 부드럽게 보간 (Lerp)
        currentSteering = Mathf.Lerp(currentSteering, targetSteering, Time.fixedDeltaTime * steeringSpeed);

        float motor = 0;
        float brakeTorque = 0;

        float forwardSpeed = Vector3.Dot(rb.velocity, transform.forward);

        if (isHandBraking)
        {
            Debug.Log("Brake applied in FixedUpdate");
            brakeTorque = maxBrakeTorque;
            motor = 0;
        }
        else if (motorInput < 0 && forwardSpeed > 0.5f) // 전진 중 S 브레이크
        {
            brakeTorque = maxBrakeTorque;
            motor = 0;
        }
        else if (motorInput > 0 && forwardSpeed < -0.5f) // 후진 중 W 브레이크
        {
            brakeTorque = maxBrakeTorque;
            motor = 0;
        }
        else if (Mathf.Abs(motorInput) < 0.01f) // 자연적으로 감속
        {
            brakeTorque = 0;
            motor = 0;
        }
        else // 가속 중
        {
            brakeTorque = 0;

            if ((motorInput > 0 && forwardSpeed >= currentMaxSpeed) || (motorInput < 0 && forwardSpeed <= -currentMaxSpeed))
            {
                motor = 0;
            }
            else
            {

                float speedRatio = Mathf.Abs(forwardSpeed) / currentMaxSpeed;
                float torqueFactor = 1f - Mathf.Clamp01(speedRatio);

                motor = maxMotorTorque * motorInput * torqueFactor;

                if (isBoosting)
                {
                    motor *= 2.0f; // 부스트 시 모터 토크 증폭
                }
            }
        }

        // [추가 완료] LeftShift(부스트)를 누르고 전진 중일 때 차체를 전방으로 강하게 밀어주는 순간가속
        if (isBoosting && motorInput >= 0 && forwardSpeed > 0.5f)
        {
            rb.AddForce(transform.forward * boostForce, ForceMode.Force);
        }

        foreach (AxleInfo axleInfo in axleInfos)
        {
            if (axleInfo.steering)
            {
                axleInfo.leftWheel.steerAngle = currentSteering;
                axleInfo.rightWheel.steerAngle = currentSteering;
            }

            if (axleInfo.motor)
            {
                axleInfo.leftWheel.motorTorque = motor;
                axleInfo.rightWheel.motorTorque = motor;
            }

            // 바퀴에 브레이크 토크 적용
            axleInfo.leftWheel.brakeTorque = brakeTorque;
            axleInfo.rightWheel.brakeTorque = brakeTorque;
        }
    }

    private void OnDrawGizmos()
    {
        if (rb != null)
        {
            Gizmos.color = Color.red;
            // 월드 좌표계 기준으로 무게 중심 위치에 빨간 구 표시
            Gizmos.DrawSphere(transform.TransformPoint(rb.centerOfMass), 0.2f);
        }
    }
}



[System.Serializable]
public class AxleInfo
{
    public WheelCollider leftWheel;
    public WheelCollider rightWheel;
    public bool motor; // is this wheel attached to motor?
    public bool steering; // does this wheel apply steer angle?
}