using UnityEngine;

public class BulletMovement : MonoBehaviour
{
    private Vector3 startPosition;
    private Vector3 endPosition;
    private float travelTime;
    private float elapsedTime;
    private bool isMoving = false;

    public void SetTrail(Vector3 start, Vector3 end, float bulletSpeed)
    {
        startPosition = start;
        endPosition = end;
        travelTime = Vector3.Distance(start, end) / bulletSpeed;
        elapsedTime = 0f;
        isMoving = true;
        transform.position = start;
    }

    void Update()
    {
        if (!isMoving) return;

        elapsedTime += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsedTime / travelTime);
        transform.position = Vector3.Lerp(startPosition, endPosition, progress);

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }
}