using UnityEngine;

public class LaserGun : MonoBehaviour
{
    public float rayDistance = 100f;

    void Update()
    {
        if (Input.GetMouseButtonDown(0)) // Left click
        {
            // Create a ray from the camera through the mouse position
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

            // Shoot the ray
            if (Physics.Raycast(ray, out RaycastHit hit, rayDistance))
            {
                Debug.Log($"Hit object: {hit.collider.name} at {hit.point}");

                // Convert hit point into local space of the hit object
                Vector3 localHit = hit.transform.InverseTransformPoint(hit.point);

                // Classify the hit direction
                string direction = GetHitDirection(localHit);
                Debug.Log($"Direction: {direction}");
            }
        }
    }

    private string GetHitDirection(Vector3 localHit)
    {
        // Vertical: Up or Low
        string vertical = localHit.y >= 0 ? "Up" : "Low";

        // Depth: Front or Back
        string depth = localHit.z >= 0 ? "Front" : "Back";

        // Lateral: Left or Right
        string lateral = localHit.x >= 0 ? "Right" : "Left";

        // Combine into one label
        return $"{vertical} {depth} {lateral}";
    }
}