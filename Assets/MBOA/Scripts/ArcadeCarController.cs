using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ArcadeCarController : MonoBehaviour
{
    [Header("Wheel Colliders")]
    [SerializeField] private WheelCollider frontLeft;
    [SerializeField] private WheelCollider frontRight;
    [SerializeField] private WheelCollider rearLeft;
    [SerializeField] private WheelCollider rearRight;

    [Header("Engine")]
    [SerializeField] private float motorTorque = 450f;
    [SerializeField] private float maxSpeed = 180f;

    [Header("Steering")]
    [SerializeField] private float maxSteerAngle = 32f;
    [SerializeField] private float steeringAtMaxSpeed = 0.45f;

    [Header("Brakes")]
    [SerializeField] private float brakeTorque = 2500f;
    [SerializeField] private float handbrakeTorque = 3500f;

    [Header("Drift")]
    [SerializeField] private float driftGrip = 0.65f;

    [Header("Nitro")]
    [SerializeField] private float nitroMultiplier = 1.7f;
    [SerializeField] private float nitroCapacity = 3f;
    [SerializeField] private float nitroRecharge = 0.2f;

    private Rigidbody rb;

    private float steeringInput;
    private float throttleInput;
    private bool brakeInput;
    private bool handbrakeInput;
    private bool nitroInput;

    private float nitroRemaining;

    public float SpeedKmh => rb.velocity.magnitude * 3.6f;

    public float NitroRemaining => nitroRemaining;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.centerOfMass = new Vector3(0f, -0.4f, 0f);
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        nitroRemaining = nitroCapacity;
    }

    private void FixedUpdate()
    {
        if (!WheelsAreAssigned())
            return;

        ApplySteering();
        ApplyMotor();
        ApplyBrakes();
        ApplyDrift();
    }

    private bool WheelsAreAssigned()
    {
        return frontLeft != null &&
               frontRight != null &&
               rearLeft != null &&
               rearRight != null;
    }

    private void ApplySteering()
    {
        float speedFactor = Mathf.InverseLerp(
            0f, maxSpeed, SpeedKmh
        );

        float steeringFactor = Mathf.Lerp(
            1f, steeringAtMaxSpeed, speedFactor
        );

        float angle = steeringInput *
                      maxSteerAngle *
                      steeringFactor;

        frontLeft.steerAngle = angle;
        frontRight.steerAngle = angle;
    }

    private void ApplyMotor()
    {
        float currentSpeed = SpeedKmh;

        bool canAccelerate = currentSpeed < maxSpeed;

        bool usingNitro =
            nitroInput &&
            nitroRemaining > 0f &&
            throttleInput > 0f &&
            canAccelerate;

        float power = motorTorque;

        if (usingNitro)
        {
            power *= nitroMultiplier;
            nitroRemaining = Mathf.Max(
                0f,
                nitroRemaining - Time.fixedDeltaTime
            );
        }
        else
        {
            nitroRemaining = Mathf.Min(
                nitroCapacity,
                nitroRemaining +
                nitroRecharge * Time.fixedDeltaTime
            );
        }

        float torque = canAccelerate
            ? throttleInput * power
            : 0f;

        frontLeft.motorTorque = torque;
        frontRight.motorTorque = torque;
        rearLeft.motorTorque = torque;
        rearRight.motorTorque = torque;
    }

    private void ApplyBrakes()
    {
        float frontBrake = brakeInput
            ? brakeTorque
            : 0f;

        float rearBrake = brakeInput
            ? brakeTorque
            : 0f;

        if (handbrakeInput)
        {
            rearBrake = handbrakeTorque;
        }

        frontLeft.brakeTorque = frontBrake;
        frontRight.brakeTorque = frontBrake;
        rearLeft.brakeTorque = rearBrake;
        rearRight.brakeTorque = rearBrake;
    }

    private void ApplyDrift()
    {
        WheelFrictionCurve leftFriction =
            rearLeft.sidewaysFriction;

        WheelFrictionCurve rightFriction =
            rearRight.sidewaysFriction;

        float grip = handbrakeInput
            ? driftGrip
            : 1f;

        leftFriction.stiffness = grip;
        rightFriction.stiffness = grip;

        rearLeft.sidewaysFriction = leftFriction;
        rearRight.sidewaysFriction = rightFriction;
    }

    public void SetSteering(float value)
    {
        steeringInput = Mathf.Clamp(value, -1f, 1f);
    }

    public void SetThrottle(float value)
    {
        throttleInput = Mathf.Clamp01(value);
    }

    public void SetBrake(bool value)
    {
        brakeInput = value;
    }

    public void SetHandbrake(bool value)
    {
        handbrakeInput = value;
    }

    public void SetNitro(bool value)
    {
        nitroInput = value;
    }
}
