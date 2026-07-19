using UnityEngine;

public class BulletMovement : MonoBehaviour
{
    public ParticleSystem impactParticle;
    public float particleDuration = 1f;

    private Vector3 startPos;
    private Vector3 endPos;
    private float travelTime;
    private float elapsedTime;
    private bool isMoving;
    private bool hasHit;

    public void SetTrail(Vector3 start, Vector3 end, float bulletSpeed)
    {
        startPos = start;
        endPos = end;
        travelTime = Vector3.Distance(start, end) / bulletSpeed;
        elapsedTime = 0f;
        isMoving = true;
        hasHit = false;
    }

    void Update()
    {
        if (isMoving)
        {
            elapsedTime += Time.deltaTime;

            if (elapsedTime < travelTime)
            {
                transform.position = Vector3.Lerp(startPos, endPos, elapsedTime / travelTime);
            }
            else
            {
                transform.position = endPos;
                isMoving = false;
                hasHit = true;

                // Play particle
                if (impactParticle != null)
                {
                    Instantiate(impactParticle, transform.position, Quaternion.identity).Play();
                }
            }
        }

        if (hasHit)
        {
            particleDuration -= Time.deltaTime;
            if (particleDuration <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}