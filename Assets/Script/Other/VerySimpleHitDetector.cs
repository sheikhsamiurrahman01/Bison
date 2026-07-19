using UnityEngine;

public class VerySimpleHitDetector : MonoBehaviour
{
    public void DetectHitDirection(Vector3 hitPoint, Vector3 hitNormal)
    {
        // Convert to local space
        Vector3 localPoint = transform.InverseTransformPoint(hitPoint);

        // Get the box collider size
        BoxCollider box = GetComponent<BoxCollider>();
        Vector3 size = box != null ? box.size : Vector3.one;

        // Normalize
        float x = localPoint.x / size.x;
        float y = localPoint.y / size.y;
        float z = localPoint.z / size.z;

        // Find which face (the one with the largest absolute value)
        string face = "";
        if (Mathf.Abs(x) >= Mathf.Abs(y) && Mathf.Abs(x) >= Mathf.Abs(z))
            face = x > 0 ? "Right" : "Left";
        else if (Mathf.Abs(y) >= Mathf.Abs(x) && Mathf.Abs(y) >= Mathf.Abs(z))
            face = y > 0 ? "Top" : "Bottom";
        else
            face = z > 0 ? "Front" : "Back";

        // Find position on that face
        string position = "";
        if (face == "Front" || face == "Back")
        {
            if (x < -0.33f) position = "Left";
            else if (x > 0.33f) position = "Right";
            else position = "Center";
        }
        else if (face == "Left" || face == "Right")
        {
            if (z < -0.33f) position = "Back";
            else if (z > 0.33f) position = "Front";
            else position = "Center";
        }
        else // Top or Bottom
        {
            if (x < -0.33f && z < -0.33f) position = "Back-Left";
            else if (x < -0.33f && z > 0.33f) position = "Front-Left";
            else if (x > 0.33f && z < -0.33f) position = "Back-Right";
            else if (x > 0.33f && z > 0.33f) position = "Front-Right";
            else if (x < -0.33f) position = "Left";
            else if (x > 0.33f) position = "Right";
            else if (z < -0.33f) position = "Back";
            else if (z > 0.33f) position = "Front";
            else position = "Center";
        }

        // FINAL RESULT - THIS IS WHAT YOU WANT
        string result = face + " " + position;
        Debug.Log($"🎯 HIT: {result} on {gameObject.name}");

        // Specific examples for back hits
        if (face == "Back")
        {
            if (position == "Left") Debug.Log("💥 Hit Back-LEFT!");
            else if (position == "Center") Debug.Log("💥 Hit Back-CENTER!");
            else if (position == "Right") Debug.Log("💥 Hit Back-RIGHT!");
        }
    }
}