using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class RacerCar : MonoBehaviour
{
    private static readonly List<RacerCar> ActiveCars = new List<RacerCar>();

    public RacerData data;

    public string carName = "Racer-01";
    public bool isPlayerControlled = false;
    public RacerShapeType shapeType = RacerShapeType.Rectangle;
    public float speed = 0f;
    public float turnSpeed = 100f;
    public float fuel = 100f;
    public float maxFuel = 100f;
    public float driftAbility = 0.8f;
    public float maxSpeed = 30f;
    public float startLineOffset = 0f;
    public float laneOffset = 0f;
    public float collisionRadius = 0.72f;
    public Color bodyColor = new Color(0.95f, 0.25f, 0.25f, 1f);
    public Vector2 bodyScale = new Vector2(1.0f, 1.4f);

    private float acceleration = 11f;
    private float baseTurnSpeed;
    private float baseDriftAbility;
    private float baseMaxSpeed;
    private float trackAngle = 0f;
    private float splineProgress = 0f;
    private float bumpLateralOffset = 0f;
    private float prevAngle = 0f;
    private int prevSplineIdx = 0;
    private float driftCurvatureThreshold = 0.65f;
    private float driftSpeedRatio = 0.55f;
    private float baseFuelBurn = 1.4f;
    private float speedFuelBurnFactor = 2.0f;
    private float driftFuelBurnMultiplier = 1.2f;
    private float emptyFuelDeceleration = 7.5f;
    private int lapCount = 1;

    private Vector2 velocity2D = Vector2.zero;
    private SplineTrack2D cachedSpline;
    private RaceTrack2D cachedEllipse;
    private InputAction throttleAction;
    private InputAction steerAction;
    private InputAction driftAction;

    void OnEnable()
    {
        if (!ActiveCars.Contains(this))
        {
            ActiveCars.Add(this);
        }
    }

    void OnDisable()
    {
        ActiveCars.Remove(this);
    }

    void OnDestroy()
    {
        if (throttleAction != null) { throttleAction.Disable(); throttleAction.Dispose(); }
        if (steerAction != null) { steerAction.Disable(); steerAction.Dispose(); }
        if (driftAction != null) { driftAction.Disable(); driftAction.Dispose(); }
    }

    void Start()
    {
        if (data != null)
        {
            carName = data.carName;
            isPlayerControlled = data.isPlayerControlled;
            shapeType = data.shapeType;
            bodyColor = data.bodyColor;
            bodyScale = data.bodyScale;
            startLineOffset = data.startLineOffset;
            laneOffset = data.laneOffset;
            collisionRadius = data.collisionRadius;
            acceleration = data.acceleration;
            driftCurvatureThreshold = data.driftCurvatureThreshold;
            driftSpeedRatio = data.driftSpeedRatio;
            baseFuelBurn = data.baseFuelBurn;
            speedFuelBurnFactor = data.speedFuelBurnFactor;
            driftFuelBurnMultiplier = data.driftFuelBurnMultiplier;
            emptyFuelDeceleration = data.emptyFuelDeceleration;

            baseTurnSpeed = data.baseTurnSpeed + Random.Range(data.turnSpeedRandomOffset.x, data.turnSpeedRandomOffset.y);
            baseDriftAbility = Mathf.Clamp(
                data.baseDriftAbility + Random.Range(data.driftAbilityRandomOffset.x, data.driftAbilityRandomOffset.y),
                data.driftAbilityClamp.x,
                data.driftAbilityClamp.y
            );
            baseMaxSpeed = data.baseMaxSpeed + Random.Range(data.maxSpeedRandomOffset.x, data.maxSpeedRandomOffset.y);
            maxFuel = Random.Range(data.maxFuelRandomRange.x, data.maxFuelRandomRange.y);
            fuel = maxFuel;
            speed = Random.Range(data.startSpeedRandomRange.x, data.startSpeedRandomRange.y);
        }
        else
        {
            baseTurnSpeed = turnSpeed + Random.Range(-6f, 6f);
            baseDriftAbility = Mathf.Clamp(driftAbility + Random.Range(-0.08f, 0.08f), 0.2f, 1.0f);
            baseMaxSpeed = maxSpeed + Random.Range(-2.5f, 3.0f);
            maxFuel = Random.Range(90f, 130f);
            fuel = maxFuel;
            speed = Random.Range(2f, 8f);
        }

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
        }

        if (shapeType == RacerShapeType.Circle)
        {
            int size = 24;
            Texture2D tex = new Texture2D(size, size);
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    tex.SetPixel(x, y, dist <= radius ? bodyColor : Color.clear);
                }
            }
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);
        }
        else if (shapeType == RacerShapeType.Triangle)
        {
            int size = 24;
            Texture2D tex = new Texture2D(size, size);
            for (int y = 0; y < size; y++)
            {
                float halfWidth = ((size - 1 - y) / (float)(size - 1)) * (size * 0.5f);
                float centerX = (size - 1) * 0.5f;
                for (int x = 0; x < size; x++)
                {
                    bool inside = Mathf.Abs(x - centerX) <= halfWidth;
                    tex.SetPixel(x, y, inside ? bodyColor : Color.clear);
                }
            }
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);
        }
        else
        {
            Texture2D tex = new Texture2D(16, 32);
            Color[] pixels = new Color[16 * 32];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = bodyColor;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 16, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        sr.sortingOrder = isPlayerControlled ? 8 : 5;
        transform.localScale = new Vector3(bodyScale.x, bodyScale.y, 1f);

        turnSpeed = baseTurnSpeed;
        driftAbility = baseDriftAbility;
        maxSpeed = baseMaxSpeed;

        cachedSpline = Object.FindFirstObjectByType<SplineTrack2D>();
        cachedEllipse = Object.FindFirstObjectByType<RaceTrack2D>();

        if (cachedSpline != null && cachedSpline.isActiveAndEnabled)
        {
            splineProgress = Mathf.Repeat(startLineOffset * 0.012f, 1f);
            cachedSpline.GetPointOnTrack(splineProgress, laneOffset, out Vector2 startPos, out Vector2 tangent);
            transform.position = new Vector3(startPos.x, startPos.y, 0f);
            float heading = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, heading);
            velocity2D = tangent * speed;
        }
        else
        {
            Vector2 trackCenter = Vector2.zero;
            float rx = 23f + laneOffset;
            float ry = 14f + laneOffset;
            if (cachedEllipse != null)
            {
                trackCenter = new Vector2(cachedEllipse.transform.position.x, cachedEllipse.transform.position.y);
                rx = (cachedEllipse.outerRadiusX + cachedEllipse.innerRadiusX) * 0.5f + laneOffset;
                ry = (cachedEllipse.outerRadiusY + cachedEllipse.innerRadiusY) * 0.5f + laneOffset;
            }

            trackAngle = startLineOffset / Mathf.Max(ry, 1f);
            prevAngle = trackAngle;

            float px = trackCenter.x + Mathf.Cos(trackAngle) * rx;
            float py = trackCenter.y + Mathf.Sin(trackAngle) * ry;
            transform.position = new Vector3(px, py, 0f);

            Vector2 tangent = new Vector2(-Mathf.Sin(trackAngle) * rx, Mathf.Cos(trackAngle) * ry).normalized;
            float heading = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, heading);
            velocity2D = tangent * speed;
        }

        if (isPlayerControlled)
        {
            throttleAction = new InputAction("Throttle", InputActionType.Value);
            throttleAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/s")
                .With("Positive", "<Keyboard>/w");
            throttleAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/downArrow")
                .With("Positive", "<Keyboard>/upArrow");
            throttleAction.AddBinding("<Gamepad>/rightTrigger");
            throttleAction.Enable();

            steerAction = new InputAction("Steer", InputActionType.Value);
            steerAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            steerAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/rightArrow");
            steerAction.AddBinding("<Gamepad>/leftStick/x");
            steerAction.Enable();

            driftAction = new InputAction("Drift", InputActionType.Button);
            driftAction.AddBinding("<Keyboard>/space");
            driftAction.AddBinding("<Gamepad>/buttonSouth");
            driftAction.Enable();
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bumpLateralOffset = Mathf.MoveTowards(bumpLateralOffset, 0f, 3.2f * dt);
        bool useSpline = cachedSpline != null && cachedSpline.isActiveAndEnabled && cachedSpline.sampledPoints != null && cachedSpline.sampledPoints.Length >= 4;

        if (useSpline)
        {
            UpdateOnSpline(dt);
        }
        else
        {
            UpdateOnEllipse(dt);
        }

        ResolveCarCollisions();
    }

    private void UpdateOnSpline(float dt)
    {
        if (isPlayerControlled)
        {
            float throttle = throttleAction != null ? throttleAction.ReadValue<float>() : 0f;
            float steer = steerAction != null ? steerAction.ReadValue<float>() : 0f;
            bool isDrifting = driftAction != null && driftAction.IsPressed() && velocity2D.magnitude > 4f;

            Vector3 forward3 = transform.up;
            Vector3 right3 = transform.right;
            Vector3 vel3 = new Vector3(velocity2D.x, velocity2D.y, 0f);

            float forwardSpeed = Vector3.Dot(vel3, forward3);
            float lateralSpeed = Vector3.Dot(vel3, right3);

            if (fuel > 0f)
            {
                float targetMax = isDrifting ? baseMaxSpeed * (0.82f + 0.18f * driftAbility) : baseMaxSpeed;
                if (throttle > 0.01f)
                {
                    forwardSpeed = Mathf.Min(forwardSpeed + acceleration * 1.45f * throttle * dt, targetMax);
                }
                else if (throttle < -0.01f)
                {
                    forwardSpeed = Mathf.Max(forwardSpeed + acceleration * 1.35f * throttle * dt, -baseMaxSpeed * 0.4f);
                }
                else
                {
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, 5.5f * dt);
                }

                float fuelBurn = (baseFuelBurn * 0.7f + (Mathf.Abs(forwardSpeed) / Mathf.Max(baseMaxSpeed, 1f)) * speedFuelBurnFactor) * (isDrifting ? driftFuelBurnMultiplier : 1.0f);
                fuel = Mathf.Max(0f, fuel - fuelBurn * dt);
            }
            else
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, emptyFuelDeceleration * dt);
            }

            turnSpeed = baseTurnSpeed * (isDrifting ? (1.15f + 0.45f * driftAbility) : 1.0f);
            float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 5f);
            float reverseSign = forwardSpeed >= -0.1f ? 1f : -1f;
            float yawDelta = -steer * turnSpeed * reverseSign * speedFactor * dt;
            transform.rotation = Quaternion.Euler(0f, 0f, transform.eulerAngles.z + yawDelta);

            float grip = isDrifting ? Mathf.Lerp(2.2f, 4.8f, 1f - driftAbility) : Mathf.Lerp(8.5f, 12.5f, driftAbility);
            lateralSpeed = Mathf.Lerp(lateralSpeed, 0f, Mathf.Clamp01(grip * dt));

            Vector3 combinedVel3 = transform.up * forwardSpeed + transform.right * lateralSpeed;
            velocity2D = new Vector2(combinedVel3.x, combinedVel3.y);
            speed = velocity2D.magnitude;

            Vector2 pos2 = new Vector2(transform.position.x, transform.position.y) + velocity2D * dt;
            int idx = cachedSpline.FindClosestSample(pos2, out Vector2 centerPt, out Vector2 _, out Vector2 normal);
            float signedOffset = Vector2.Dot(pos2 - centerPt, normal);
            float maxOffset = Mathf.Max(1.0f, cachedSpline.roadWidth * 0.5f - collisionRadius);
            if (Mathf.Abs(signedOffset) > maxOffset)
            {
                float sign = Mathf.Sign(signedOffset);
                pos2 = centerPt + normal * (sign * maxOffset);
                float outDot = Vector2.Dot(velocity2D, normal * sign);
                if (outDot > 0f)
                {
                    velocity2D -= (normal * sign) * outDot * 1.15f;
                }
            }

            transform.position = new Vector3(pos2.x, pos2.y, 0f);
            int total = cachedSpline.sampledPoints.Length;
            if (prevSplineIdx > total * 3 / 4 && idx < total / 4)
            {
                lapCount += 1;
            }
            prevSplineIdx = idx;
        }
        else
        {
            if (fuel > 0f)
            {
                speed = Mathf.MoveTowards(speed, baseMaxSpeed, acceleration * dt);
                float fuelBurn = baseFuelBurn + (speed / Mathf.Max(baseMaxSpeed, 1f)) * speedFuelBurnFactor;
                fuel = Mathf.Max(0f, fuel - fuelBurn * dt);
            }
            else
            {
                speed = Mathf.Max(0f, speed - emptyFuelDeceleration * dt);
            }

            float approxLength = Mathf.Max(40f, cachedSpline.sampledPoints.Length * 0.55f);
            float prevProg = splineProgress;
            splineProgress = Mathf.Repeat(splineProgress + (speed * dt) / approxLength, 1f);
            if (splineProgress < prevProg)
            {
                lapCount += 1;
            }

            cachedSpline.GetPointOnTrack(splineProgress, laneOffset + bumpLateralOffset, out Vector2 pos2, out Vector2 tangent);
            transform.position = new Vector3(pos2.x, pos2.y, 0f);
            float heading = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, heading);
            velocity2D = tangent * speed;
        }
    }

    private void UpdateOnEllipse(float dt)
    {
        Vector2 trackCenter = Vector2.zero;
        float outerRx = 28f;
        float outerRy = 18f;
        float innerRx = 18f;
        float innerRy = 10f;
        if (cachedEllipse != null)
        {
            trackCenter = new Vector2(cachedEllipse.transform.position.x, cachedEllipse.transform.position.y);
            outerRx = cachedEllipse.outerRadiusX;
            outerRy = cachedEllipse.outerRadiusY;
            innerRx = cachedEllipse.innerRadiusX;
            innerRy = cachedEllipse.innerRadiusY;
        }

        float rx = (outerRx + innerRx) * 0.5f + laneOffset + bumpLateralOffset;
        float ry = (outerRy + innerRy) * 0.5f + laneOffset + bumpLateralOffset;

        if (isPlayerControlled)
        {
            float throttle = throttleAction != null ? throttleAction.ReadValue<float>() : 0f;
            float steer = steerAction != null ? steerAction.ReadValue<float>() : 0f;
            bool isDrifting = driftAction != null && driftAction.IsPressed() && velocity2D.magnitude > 4f;

            Vector3 forward3 = transform.up;
            Vector3 right3 = transform.right;
            Vector3 vel3 = new Vector3(velocity2D.x, velocity2D.y, 0f);

            float forwardSpeed = Vector3.Dot(vel3, forward3);
            float lateralSpeed = Vector3.Dot(vel3, right3);
            float crossSlipZ = Vector3.Cross(forward3, vel3).z;

            if (fuel > 0f)
            {
                float targetMax = isDrifting ? baseMaxSpeed * (0.82f + 0.18f * driftAbility) : baseMaxSpeed;
                if (throttle > 0.01f)
                {
                    forwardSpeed = Mathf.Min(forwardSpeed + acceleration * 1.45f * throttle * dt, targetMax);
                }
                else if (throttle < -0.01f)
                {
                    forwardSpeed = Mathf.Max(forwardSpeed + acceleration * 1.35f * throttle * dt, -baseMaxSpeed * 0.4f);
                }
                else
                {
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, 5.5f * dt);
                }

                float fuelBurn = (baseFuelBurn * 0.7f + (Mathf.Abs(forwardSpeed) / Mathf.Max(baseMaxSpeed, 1f)) * speedFuelBurnFactor) * (isDrifting ? driftFuelBurnMultiplier : 1.0f);
                fuel = Mathf.Max(0f, fuel - fuelBurn * dt);
            }
            else
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, emptyFuelDeceleration * dt);
            }

            driftAbility = Mathf.Clamp(baseDriftAbility * (0.75f + 0.25f * (fuel / Mathf.Max(maxFuel, 1f))), 0.2f, 1.0f);
            turnSpeed = baseTurnSpeed * (isDrifting ? (1.15f + 0.45f * driftAbility) : 1.0f);
            maxSpeed = fuel > 0f ? baseMaxSpeed * (0.9f + 0.1f * (fuel / Mathf.Max(maxFuel, 1f))) : 0f;

            Vector2 relFromCenter = new Vector2(transform.position.x, transform.position.y) - trackCenter;
            Vector3 desiredTangent3 = new Vector3(-relFromCenter.y / Mathf.Max(outerRy, 1f), relFromCenter.x / Mathf.Max(outerRx, 1f), 0f).normalized;
            float tangentCrossZ = Vector3.Cross(forward3, desiredTangent3).z;
            float tangentDot = Vector3.Dot(forward3, desiredTangent3);
            float assistDeg = (tangentDot > -0.2f ? tangentCrossZ : Mathf.Sign(tangentCrossZ)) * 18f * dt;

            float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 5f);
            float reverseSign = forwardSpeed >= -0.1f ? 1f : -1f;
            float counterSteerBonus = Mathf.Clamp(-steer * Mathf.Sign(crossSlipZ), 0f, 1f) * 0.22f * Mathf.Clamp01(Mathf.Abs(crossSlipZ) / 6f);
            float yawDelta = (-steer * turnSpeed * (1f + counterSteerBonus) * reverseSign * speedFactor * dt) + assistDeg;
            transform.rotation = Quaternion.Euler(0f, 0f, transform.eulerAngles.z + yawDelta);

            float grip = isDrifting ? Mathf.Lerp(2.2f, 4.8f, 1f - driftAbility) : Mathf.Lerp(8.5f, 12.5f, driftAbility);
            lateralSpeed = Mathf.Lerp(lateralSpeed, 0f, Mathf.Clamp01(grip * dt));

            Vector3 combinedVel3 = transform.up * forwardSpeed + transform.right * lateralSpeed;
            velocity2D = new Vector2(combinedVel3.x, combinedVel3.y);
            speed = velocity2D.magnitude;

            Vector2 pos2 = new Vector2(transform.position.x, transform.position.y) + velocity2D * dt;
            Vector2 rel = pos2 - trackCenter;
            float normOuter = Mathf.Sqrt((rel.x / (outerRx - collisionRadius)) * (rel.x / (outerRx - collisionRadius)) + (rel.y / (outerRy - collisionRadius)) * (rel.y / (outerRy - collisionRadius)));
            if (normOuter > 1f)
            {
                rel /= normOuter;
                pos2 = trackCenter + rel;
                Vector2 wallNormal = new Vector2(rel.x / (outerRx * outerRx), rel.y / (outerRy * outerRy)).normalized;
                float outwardDot = Vector2.Dot(velocity2D, wallNormal);
                if (outwardDot > 0f)
                {
                    velocity2D -= wallNormal * outwardDot * 1.15f;
                }
            }

            float normInner = Mathf.Sqrt((rel.x / (innerRx + collisionRadius)) * (rel.x / (innerRx + collisionRadius)) + (rel.y / (innerRy + collisionRadius)) * (rel.y / (innerRy + collisionRadius)));
            if (normInner < 1f && normInner > 0.0001f)
            {
                rel /= normInner;
                pos2 = trackCenter + rel;
                Vector2 innerNormal = new Vector2(rel.x / (innerRx * innerRx), rel.y / (innerRy * innerRy)).normalized;
                float inwardDot = Vector2.Dot(velocity2D, innerNormal);
                if (inwardDot < 0f)
                {
                    velocity2D -= innerNormal * inwardDot * 1.15f;
                }
            }

            transform.position = new Vector3(pos2.x, pos2.y, 0f);
            float curAngle = Mathf.Atan2(rel.y / Mathf.Max(ry, 1f), rel.x / Mathf.Max(rx, 1f));
            if (curAngle < 0f) curAngle += Mathf.PI * 2f;
            if (prevAngle > Mathf.PI * 1.5f && curAngle < Mathf.PI * 0.5f) lapCount += 1;
            prevAngle = curAngle;
        }
        else
        {
            float curvature = Mathf.Abs(Mathf.Cos(trackAngle));
            bool isDrifting = curvature > driftCurvatureThreshold && speed > maxSpeed * driftSpeedRatio;

            if (fuel > 0f)
            {
                float targetMax = isDrifting ? baseMaxSpeed * (0.78f + 0.2f * driftAbility) : baseMaxSpeed;
                speed = speed < targetMax
                    ? Mathf.Min(speed + acceleration * dt, targetMax)
                    : Mathf.Max(speed - 6f * dt, targetMax);

                float fuelBurn = (baseFuelBurn + (speed / Mathf.Max(baseMaxSpeed, 1f)) * speedFuelBurnFactor) * (isDrifting ? driftFuelBurnMultiplier : 1.0f);
                fuel = Mathf.Max(0f, fuel - fuelBurn * dt);
            }
            else
            {
                speed = Mathf.Max(0f, speed - emptyFuelDeceleration * dt);
            }

            driftAbility = Mathf.Clamp(baseDriftAbility * (0.75f + 0.25f * (fuel / Mathf.Max(maxFuel, 1f))), 0.2f, 1.0f);
            turnSpeed = baseTurnSpeed * (isDrifting ? (1.0f + 0.45f * driftAbility) : 1.0f);
            maxSpeed = fuel > 0f ? baseMaxSpeed * (0.9f + 0.1f * (fuel / Mathf.Max(maxFuel, 1f))) : 0f;

            float dx = -Mathf.Sin(trackAngle) * rx;
            float dy = Mathf.Cos(trackAngle) * ry;
            float arcPerRad = Mathf.Max(Mathf.Sqrt(dx * dx + dy * dy), 1f);
            float turnFactor = 0.85f + 0.15f * (turnSpeed / Mathf.Max(baseTurnSpeed, 1f));
            trackAngle += (speed * turnFactor * dt) / arcPerRad;

            if (trackAngle - prevAngle >= Mathf.PI * 2f)
            {
                prevAngle += Mathf.PI * 2f;
                lapCount += 1;
            }

            float driftOutward = isDrifting ? (1.0f - driftAbility) * 1.2f : 0f;
            float px = trackCenter.x + Mathf.Cos(trackAngle) * (rx + driftOutward);
            float py = trackCenter.y + Mathf.Sin(trackAngle) * (ry + driftOutward);
            transform.position = new Vector3(px, py, 0f);

            float slipAngle = isDrifting ? (1.0f - driftAbility) * 28f : 0f;
            float heading = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg - 90f - slipAngle;
            transform.rotation = Quaternion.Euler(0f, 0f, heading);
            velocity2D = new Vector2(dx, dy).normalized * speed;
        }
    }

    private void ResolveCarCollisions()
    {
        Vector2 myPos = new Vector2(transform.position.x, transform.position.y);
        for (int i = 0; i < ActiveCars.Count; i++)
        {
            RacerCar other = ActiveCars[i];
            if (other == null || other == this || other.GetInstanceID() < GetInstanceID())
            {
                continue;
            }

            Vector2 otherPos = new Vector2(other.transform.position.x, other.transform.position.y);
            Vector2 delta = otherPos - myPos;
            float dist = delta.magnitude;
            float minDist = collisionRadius + other.collisionRadius;

            if (dist < minDist)
            {
                Vector2 normal = dist > 0.0001f ? (delta / dist) : new Vector2(transform.right.x, transform.right.y);
                float overlap = (minDist - dist) + 0.02f;
                Vector2 push = normal * (overlap * 0.5f);

                myPos -= push;
                otherPos += push;
                transform.position = new Vector3(myPos.x, myPos.y, 0f);
                other.transform.position = new Vector3(otherPos.x, otherPos.y, 0f);

                if (!isPlayerControlled)
                {
                    bumpLateralOffset = Mathf.Clamp(bumpLateralOffset - 0.55f, -2.5f, 2.5f);
                }
                if (!other.isPlayerControlled)
                {
                    other.bumpLateralOffset = Mathf.Clamp(other.bumpLateralOffset + 0.55f, -2.5f, 2.5f);
                }

                Vector2 relVel = other.velocity2D - velocity2D;
                float approachDot = Vector2.Dot(relVel, normal);
                if (approachDot < 0f)
                {
                    float restitution = 0.65f;
                    float impulse = -(1f + restitution) * approachDot * 0.5f;
                    velocity2D -= normal * impulse;
                    other.velocity2D += normal * impulse;

                    float myForwardKeep = Mathf.Max(speed * 0.72f, 3.5f);
                    float otherForwardKeep = Mathf.Max(other.speed * 0.72f, 3.5f);

                    Vector2 myDir = velocity2D.sqrMagnitude > 0.01f ? velocity2D.normalized : (Vector2)transform.up;
                    Vector2 otherDir = other.velocity2D.sqrMagnitude > 0.01f ? other.velocity2D.normalized : (Vector2)other.transform.up;

                    speed = Mathf.Max(velocity2D.magnitude, myForwardKeep);
                    other.speed = Mathf.Max(other.velocity2D.magnitude, otherForwardKeep);
                    velocity2D = myDir * speed;
                    other.velocity2D = otherDir * other.speed;
                }
            }
        }
    }
}
