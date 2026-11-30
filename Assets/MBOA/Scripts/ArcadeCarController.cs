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
    [SerializeField] private float maxReverseSpeed = 40f;

    [Header("Steering")]
    [SerializeField] private float maxSteerAngle = 32f;
    [SerializeField] private float steeringAtMaxSpeed = 0.45f;
    [SerializeField] private float steeringResponse = 5f;

    [Header("Brakes")]
    [SerializeField] private float brakeTorque = 2500f;
    [SerializeField] private float handbrakeTorque = 3500f;

    [Header("Drift")]
    [SerializeField] private float driftGrip = 0.65f;

    [Header("Nitro")]
    [SerializeField] private float nitroMultiplier = 1.7f;
    [SerializeField] private float nitroMaxSpeedMultiplier = 1.15f;
    [SerializeField] private float nitroCapacity = 3f;
    [SerializeField] private float nitroRecharge = 0.2f;

    private const float DirectionSwitchSpeedKmh = 3f;

    private Rigidbody rb;

    private float steeringInput;
    private float throttleInput;
    private bool brakeInput;
    private bool handbrakeInput;
    private bool nitroInput;

    private float smoothedSteering;
    private float forwardSpeedKmh;
    private float nitroRemaining;

    private float baseRearLeftStiffness = 1f;
    private float baseRearRightStiffness = 1f;
    private bool driftApplied;

    public float SpeedKmh =>
        rb != null ? rb.linearVelocity.magnitude * 3.6f : 0f;

    public float ForwardSpeedKmh => forwardSpeedKmh;

    public float NitroRemaining => nitroRemaining;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.centerOfMass = new Vector3(0f, -0.4f, 0f);
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        nitroRemaining = nitroCapacity;

        if (rearLeft != null)
            baseRearLeftStiffness = rearLeft.sidewaysFriction.stiffness;

        if (rearRight != null)
            baseRearRightStiffness = rearRight.sidewaysFriction.stiffness;
    }

    private void FixedUpdate()
    {
        if (!WheelsAreAssigned())
            return;

        forwardSpeedKmh =
            Vector3.Dot(rb.linearVelocity, transform.forward) * 3.6f;

        float speedKmh = SpeedKmh;

        ApplySteering(speedKmh);
        ApplyDriveAndBrakes(speedKmh);
        ApplyDrift();
    }

    private bool WheelsAreAssigned()
    {
        return frontLeft != null &&
               frontRight != null &&
               rearLeft != null &&
               rearRight != null;
    }

    private void ApplySteering(float speedKmh)
    {
        smoothedSteering = Mathf.MoveTowards(
            smoothedSteering,
            steeringInput,
            steeringResponse * Time.fixedDeltaTime
        );

        float speedFactor = Mathf.InverseLerp(0f, maxSpeed, speedKmh);

        float steeringFactor = Mathf.Lerp(
            1f, steeringAtMaxSpeed, speedFactor
        );

        float angle = smoothedSteering * maxSteerAngle * steeringFactor;

        frontLeft.steerAngle = angle;
        frontRight.steerAngle = angle;
    }

    private void ApplyDriveAndBrakes(float speedKmh)
    {
        bool wantsForward = throttleInput > 0f;
        bool wantsReverse = throttleInput < 0f;

        bool switchingDirection =
            (wantsForward && forwardSpeedKmh < -DirectionSwitchSpeedKmh) ||
            (wantsReverse && forwardSpeedKmh > DirectionSwitchSpeedKmh);

        bool canDrive = !brakeInput && !switchingDirection;

        float speedLimit = wantsReverse ? maxReverseSpeed : maxSpeed;
        bool belowLimit = speedKmh < speedLimit;

        bool usingNitro =
            nitroInput &&
            nitroRemaining > 0f &&
            wantsForward &&
            canDrive;

        if (usingNitro)
            speedLimit *= nitroMaxSpeedMultiplier;

        belowLimit = speedKmh < speedLimit;
        usingNitro = usingNitro && belowLimit;

        if (usingNitro)
        {
            nitroRemaining = Mathf.Max(
                0f, nitroRemaining - Time.fixedDeltaTime
            );
        }
        else
        {
            nitroRemaining = Mathf.Min(
                nitroCapacity,
                nitroRemaining + nitroRecharge * Time.fixedDeltaTime
            );
        }

        float power = motorTorque * (usingNitro ? nitroMultiplier : 1f);
        float torque = (canDrive && belowLimit)
            ? throttleInput * power
            : 0f;

        frontLeft.motorTorque = torque;
        frontRight.motorTorque = torque;
        rearLeft.motorTorque = torque;
        rearRight.motorTorque = torque;

        float frontBrake = (brakeInput || switchingDirection)
            ? brakeTorque
            : 0f;

        float rearBrake = frontBrake;

        if (handbrakeInput)
            rearBrake = handbrakeTorque;

        frontLeft.brakeTorque = frontBrake;
        frontRight.brakeTorque = frontBrake;
        rearLeft.brakeTorque = rearBrake;
        rearRight.brakeTorque = rearBrake;
    }

    private void ApplyDrift()
    {
        if (handbrakeInput == driftApplied)
            return;

        driftApplied = handbrakeInput;

        float factor = handbrakeInput ? driftGrip : 1f;

        SetSidewaysStiffness(rearLeft, baseRearLeftStiffness * factor);
        SetSidewaysStiffness(rearRight, baseRearRightStiffness * factor);
    }

    private static void SetSidewaysStiffness(
        WheelCollider wheel, float stiffness)
    {
        WheelFrictionCurve friction = wheel.sidewaysFriction;
        friction.stiffness = stiffness;
        wheel.sidewaysFriction = friction;
    }

    public void SetSteering(float value)
    {
        steeringInput = Mathf.Clamp(value, -1f, 1f);
    }

    // -1 = marche arrière, 0 = rien, 1 = accélération
    public void SetThrottle(float value)
    {
        throttleInput = Mathf.Clamp(value, -1f, 1f);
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
