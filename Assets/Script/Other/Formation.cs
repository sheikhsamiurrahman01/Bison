using UnityEngine;

[ExecuteInEditMode]
public class Formation : MonoBehaviour
{
    public Transform[] boxes;                     // Array of transforms (each is a box center)
    public Vector2 boxSize = new Vector2(5, 5);   // Width (X) and Depth (Z)
    public int pointsX = 5;                       // Number of points along X
    public int pointsZ = 5;                       // Number of points along Z
    [Range(0f, 1f)]
    public float noiseAmount = 0.2f;              // Noise factor
    public GameObject pointPrefab;                // Prefab for point markers

    private GameObject[][] pointObjects;          // Store spawned point GameObjects

    public void GeneratePoints()
    {
        if (boxes == null || pointPrefab == null) return;

        // Clear old points
        if (pointObjects != null)
        {
            foreach (var arr in pointObjects)
            {
                if (arr == null) continue;
                foreach (var obj in arr)
                {
                    if (obj != null) DestroyImmediate(obj);
                }
            }
        }

        pointObjects = new GameObject[boxes.Length][];
        for (int b = 0; b < boxes.Length; b++)
        {
            if (boxes[b] == null) continue;

            pointObjects[b] = new GameObject[pointsX * pointsZ];
            int index = 0;

            for (int i = 0; i < pointsX; i++)
            {
                for (int j = 0; j < pointsZ; j++)
                {
                    float x = (i + 0.5f) * (boxSize.x / pointsX) - boxSize.x / 2f;
                    float z = (j + 0.5f) * (boxSize.y / pointsZ) - boxSize.y / 2f;

                    x += Random.Range(-noiseAmount, noiseAmount) * (boxSize.x / pointsX);
                    z += Random.Range(-noiseAmount, noiseAmount) * (boxSize.y / pointsZ);

                    Vector3 localPos = new Vector3(x, 0, z);
                    Vector3 worldPos = boxes[b].TransformPoint(localPos);

                    // Spawn point GameObject
                    GameObject point = Instantiate(pointPrefab, worldPos, boxes[b].rotation, boxes[b]);
                    point.name = $"Point_{b}_{index}";
                    pointObjects[b][index++] = point;
                }
            }
        }
    }

    public GameObject[] GetPointsForBox(int index)
    {
        if (pointObjects == null || index < 0 || index >= pointObjects.Length) return null;
        return pointObjects[index];
    }
}
