using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Plane : MonoBehaviour
{
    [Header("Engine")]
    [SerializeField] float maxThrust = 1000f;
    [SerializeField] float throttleSpeed = 0.5f;

    [Header("Lift")]
    [SerializeField] float liftPower = 200f;
    [SerializeField] float inducedDrag = 0.05f;
    [SerializeField] float rudderPower = 100f;

    [Header("Steering")]
    [SerializeField] Vector3 turnSpeed = new Vector3(80f, 30f, 80f);
    [SerializeField] Vector3 turnAcceleration = new Vector3(120f, 50f, 120f);

    [Header("Drag")]
    [SerializeField] float dragCoefficient = 0.01f;
    [SerializeField] Vector3 angularDrag = new Vector3(2f, 2f, 1f);

    [Header("Misc")]
    [SerializeField] float initialSpeed = 50f;

    // Animation curves with default values
    AnimationCurve liftAOACurve;
    AnimationCurve inducedDragCurve;
    AnimationCurve rudderAOACurve;
    AnimationCurve rudderInducedDragCurve;
    AnimationCurve steeringCurve;
    AnimationCurve dragForward;
    AnimationCurve dragBack;
    AnimationCurve dragLeft;
    AnimationCurve dragRight;
    AnimationCurve dragTop;
    AnimationCurve dragBottom;

    float throttleInput;
    Vector3 controlInput;
    Vector3 lastVelocity;

    public Rigidbody Rigidbody { get; private set; }
    public float Throttle { get; private set; }
    public Vector3 EffectiveInput { get; private set; }
    public Vector3 Velocity { get; private set; }
    public Vector3 LocalVelocity { get; private set; }
    public Vector3 LocalGForce { get; private set; }
    public Vector3 LocalAngularVelocity { get; private set; }
    public float AngleOfAttack { get; private set; }
    public float AngleOfAttackYaw { get; private set; }

    void Start()
    {
        Rigidbody = GetComponent<Rigidbody>();

        // Add Rigidbody if it doesn't exist
        if (Rigidbody == null)
        {
            Rigidbody = gameObject.AddComponent<Rigidbody>();
            Rigidbody.mass = 10f;
            Rigidbody.linearDamping = 0f;
            Rigidbody.angularDamping = 0f;
            Rigidbody.useGravity = true;
        }

        // Initialize animation curves with sensible defaults
        InitializeAnimationCurves();

        // Set initial velocity
        Rigidbody.linearVelocity = transform.forward * initialSpeed;
    }

    void InitializeAnimationCurves()
    {
        // Lift curve: bell curve peaking at ~15 degrees AOA
        liftAOACurve = new AnimationCurve(
            new Keyframe(-180f, 0f),
            new Keyframe(-15f, -1f),
            new Keyframe(0f, 0f),
            new Keyframe(15f, 1f),
            new Keyframe(30f, 0.5f),
            new Keyframe(180f, 0f)
        );

        // Induced drag increases with speed
        inducedDragCurve = new AnimationCurve(
            new Keyframe(0f, 0.5f),
            new Keyframe(50f, 1f),
            new Keyframe(100f, 1f)
        );

        // Rudder curves (similar to lift)
        rudderAOACurve = new AnimationCurve(
            new Keyframe(-180f, 0f),
            new Keyframe(-15f, -1f),
            new Keyframe(0f, 0f),
            new Keyframe(15f, 1f),
            new Keyframe(180f, 0f)
        );

        rudderInducedDragCurve = new AnimationCurve(
            new Keyframe(0f, 0.5f),
            new Keyframe(50f, 1f),
            new Keyframe(100f, 1f)
        );

        // Steering power increases with speed
        steeringCurve = new AnimationCurve(
            new Keyframe(0f, 0.2f),
            new Keyframe(50f, 1f),
            new Keyframe(100f, 1.5f),
            new Keyframe(300f, 2f)
        );

        // Drag curves (quadratic increase)
        dragForward = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(50f, dragCoefficient),
            new Keyframe(100f, dragCoefficient * 1.5f)
        );

        dragBack = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(50f, dragCoefficient * 2f)
        );

        dragLeft = dragRight = dragTop = dragBottom = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(50f, dragCoefficient * 3f)
        );
    }

    public void SetThrottleInput(float input)
    {
        throttleInput = input;
    }

    public void SetControlInput(Vector3 input)
    {
        controlInput = Vector3.ClampMagnitude(input, 1);
    }

    void UpdateThrottle(float dt)
    {
        float target = 0;
        if (throttleInput > 0) target = 1;

        Throttle = MoveTo(Throttle, target, throttleSpeed * Mathf.Abs(throttleInput), dt);
    }

    void CalculateAngleOfAttack()
    {
        if (LocalVelocity.sqrMagnitude < 0.1f)
        {
            AngleOfAttack = 0;
            AngleOfAttackYaw = 0;
            return;
        }

        AngleOfAttack = Mathf.Atan2(-LocalVelocity.y, LocalVelocity.z);
        AngleOfAttackYaw = Mathf.Atan2(LocalVelocity.x, LocalVelocity.z);
    }

    void CalculateGForce(float dt)
    {
        var invRotation = Quaternion.Inverse(Rigidbody.rotation);
        var acceleration = (Velocity - lastVelocity) / dt;
        LocalGForce = invRotation * acceleration;
        lastVelocity = Velocity;
    }

    void CalculateState(float dt)
    {
        var invRotation = Quaternion.Inverse(Rigidbody.rotation);
        Velocity = Rigidbody.linearVelocity;
        LocalVelocity = invRotation * Velocity;
        LocalAngularVelocity = invRotation * Rigidbody.angularVelocity;
        CalculateAngleOfAttack();
    }

    void UpdateThrust()
    {
        Rigidbody.AddRelativeForce(Throttle * maxThrust * Vector3.forward);
    }

    void UpdateDrag()
    {
        var lv = LocalVelocity;
        var lv2 = lv.sqrMagnitude;

        var coefficient = Scale6(
            lv.normalized,
            dragRight.Evaluate(Mathf.Abs(lv.x)), dragLeft.Evaluate(Mathf.Abs(lv.x)),
            dragTop.Evaluate(Mathf.Abs(lv.y)), dragBottom.Evaluate(Mathf.Abs(lv.y)),
            dragForward.Evaluate(Mathf.Abs(lv.z)),
            dragBack.Evaluate(Mathf.Abs(lv.z))
        );

        var drag = coefficient.magnitude * lv2 * -lv.normalized;
        Rigidbody.AddRelativeForce(drag);
    }

    Vector3 CalculateLift(float angleOfAttack, Vector3 rightAxis, float liftPower, AnimationCurve aoaCurve, AnimationCurve inducedDragCurve)
    {
        var liftVelocity = Vector3.ProjectOnPlane(LocalVelocity, rightAxis);
        var v2 = liftVelocity.sqrMagnitude;

        var liftCoefficient = aoaCurve.Evaluate(angleOfAttack * Mathf.Rad2Deg);
        var liftForce = v2 * liftCoefficient * liftPower;

        var liftDirection = Vector3.Cross(liftVelocity.normalized, rightAxis);
        var lift = liftDirection * liftForce;

        var dragForce = liftCoefficient * liftCoefficient;
        var dragDirection = -liftVelocity.normalized;
        var inducedDrag = dragDirection * v2 * dragForce * this.inducedDrag * inducedDragCurve.Evaluate(Mathf.Max(0, LocalVelocity.z));

        return lift + inducedDrag;
    }

    void UpdateLift()
    {
        if (LocalVelocity.sqrMagnitude < 1f) return;

        var liftForce = CalculateLift(AngleOfAttack, Vector3.right, liftPower, liftAOACurve, inducedDragCurve);
        var yawForce = CalculateLift(AngleOfAttackYaw, Vector3.up, rudderPower, rudderAOACurve, rudderInducedDragCurve);

        Rigidbody.AddRelativeForce(liftForce);
        Rigidbody.AddRelativeForce(yawForce);
    }

    void UpdateAngularDrag()
    {
        var av = LocalAngularVelocity;
        var drag = av.sqrMagnitude * -av.normalized;
        Rigidbody.AddRelativeTorque(Vector3.Scale(drag, angularDrag), ForceMode.Acceleration);
    }

    float CalculateSteering(float dt, float angularVelocity, float targetVelocity, float acceleration)
    {
        var error = targetVelocity - angularVelocity;
        var accel = acceleration * dt;
        return Mathf.Clamp(error, -accel, accel);
    }

    void UpdateSteering(float dt)
    {
        var speed = Mathf.Max(0, LocalVelocity.z);
        var steeringPower = steeringCurve.Evaluate(speed);

        var targetAV = Vector3.Scale(controlInput, turnSpeed * steeringPower);
        var av = LocalAngularVelocity * Mathf.Rad2Deg;

        var correction = new Vector3(
            CalculateSteering(dt, av.x, targetAV.x, turnAcceleration.x * steeringPower),
            CalculateSteering(dt, av.y, targetAV.y, turnAcceleration.y * steeringPower),
            CalculateSteering(dt, av.z, targetAV.z, turnAcceleration.z * steeringPower)
        );

        Rigidbody.AddRelativeTorque(correction * Mathf.Deg2Rad, ForceMode.VelocityChange);

        var correctionInput = new Vector3(
            Mathf.Clamp((targetAV.x - av.x) / turnAcceleration.x, -1, 1),
            Mathf.Clamp((targetAV.y - av.y) / turnAcceleration.y, -1, 1),
            Mathf.Clamp((targetAV.z - av.z) / turnAcceleration.z, -1, 1)
        );

        var effectiveInput = correctionInput + controlInput;

        EffectiveInput = new Vector3(
            Mathf.Clamp(effectiveInput.x, -1, 1),
            Mathf.Clamp(effectiveInput.y, -1, 1),
            Mathf.Clamp(effectiveInput.z, -1, 1)
        );
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        CalculateState(dt);
        CalculateGForce(dt);
        UpdateThrottle(dt);
        UpdateThrust();
        UpdateLift();
        UpdateSteering(dt);
        UpdateDrag();
        UpdateAngularDrag();
        CalculateState(dt);
    }

    // Utility functions
    float MoveTo(float value, float target, float speed, float deltaTime)
    {
        float diff = target - value;
        float delta = Mathf.Clamp(diff, -speed * deltaTime, speed * deltaTime);
        return Mathf.Clamp01(value + delta);
    }

    Vector3 Scale6(Vector3 value, float posX, float negX, float posY, float negY, float posZ, float negZ)
    {
        Vector3 result = value;
        if (result.x > 0) result.x *= posX;
        else if (result.x < 0) result.x *= negX;
        if (result.y > 0) result.y *= posY;
        else if (result.y < 0) result.y *= negY;
        if (result.z > 0) result.z *= posZ;
        else if (result.z < 0) result.z *= negZ;
        return result;
    }
}