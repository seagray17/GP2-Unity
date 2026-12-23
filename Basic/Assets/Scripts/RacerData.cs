using UnityEngine;

public enum RacerShapeType
{
    Rectangle,
    Circle,
    Triangle
}

[CreateAssetMenu(fileName = "NewRacerData", menuName = "Racing/Racer Data")]
public class RacerData : ScriptableObject
{
    public string carName = "Racer";
    public bool isPlayerControlled = false;
    public RacerShapeType shapeType = RacerShapeType.Rectangle;
    public Color bodyColor = Color.white;
    public Vector2 bodyScale = new Vector2(1.0f, 1.4f);
    public float startLineOffset = 0f;
    public float laneOffset = 0f;
    public float collisionRadius = 0.72f;

    public float baseTurnSpeed = 100f;
    public Vector2 turnSpeedRandomOffset = new Vector2(-6f, 6f);

    public float baseDriftAbility = 0.8f;
    public Vector2 driftAbilityRandomOffset = new Vector2(-0.08f, 0.08f);
    public Vector2 driftAbilityClamp = new Vector2(0.2f, 1.0f);

    public float baseMaxSpeed = 30f;
    public Vector2 maxSpeedRandomOffset = new Vector2(-2.5f, 3.0f);

    public Vector2 maxFuelRandomRange = new Vector2(90f, 130f);
    public Vector2 startSpeedRandomRange = new Vector2(2f, 8f);

    public float acceleration = 11f;
    public float driftCurvatureThreshold = 0.65f;
    public float driftSpeedRatio = 0.55f;
    public float baseFuelBurn = 1.4f;
    public float speedFuelBurnFactor = 2.0f;
    public float driftFuelBurnMultiplier = 1.2f;
    public float emptyFuelDeceleration = 7.5f;
}
