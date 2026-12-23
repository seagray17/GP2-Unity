using UnityEngine;

[CreateAssetMenu(fileName = "NewRaceTrackData", menuName = "Racing/Race Track Data")]
public class RaceTrackData : ScriptableObject
{
    public float outerRadiusX = 28f;
    public float outerRadiusY = 18f;
    public float innerRadiusX = 18f;
    public float innerRadiusY = 10f;
    public Color asphaltColor = new Color(0.22f, 0.24f, 0.27f, 1f);
    public Color grassColor = new Color(0.18f, 0.45f, 0.22f, 1f);
    public Color startLineColor = Color.white;
    public Vector2 trackCenter = Vector2.zero;
    public int textureSize = 256;
    public float startLinePulseSpeed = 2.5f;
}
