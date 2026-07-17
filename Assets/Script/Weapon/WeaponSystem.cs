using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using static RootMotion.FinalIK.IKSolverVR;

public class WeaponSystem : MonoBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private FoxholeAimSystem foxholeAimSystem;
    public Vector3 target; // Public target transform
    public Transform muzzle; // Muzzle position for bullet spawn
    public GameObject bulletPrefab; // Bullet prefab with trail renderer
    public float bulletSpeed = 50f;
    public float bulletLifeTime = 2f;

    [Header("Weapon 1 - Rifle")]
    public int rifleMaxAmmo = 30;
    public int rifleCurrentAmmo;
    public float rifleFireRate = 0.1f; // Time between shots
    public float rifleReloadTime = 2f;
    public float rifleDamage = 20f;
    public float rifleRange = 100f;

    [Header("Weapon 2 - Shotgun")]
    public int shotgunMaxAmmo = 8;
    public int shotgunCurrentAmmo;
    public float shotgunFireRate = 0.8f;
    public float shotgunReloadTime = 2.5f;
    public float shotgunDamage = 10f;
    public float shotgunRange = 30f;
    public int pelletCount = 8;
    public float spreadAngle = 15f;

    [Header("Visual Effects")]
    public ParticleSystem muzzleFlash;
    public Light muzzleLight;
    public float lightDuration = 0.05f;

    // Private variables
    private enum FireMode { Auto, Single, Burst }
    private FireMode currentFireMode = FireMode.Auto;
    private bool isReloading = false;
    private float nextFireTime = 0f;
    private int currentWeapon = 1; // 1 = Rifle, 2 = Shotgun
    private int burstCount = 0;
    private const int BURST_SIZE = 3;
    private bool isFiring = false;

    // Animation/Visual
    private Animator weaponAnimator;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioResource rifleShotSound;
    public AudioResource shotgunShotSound;
    public AudioResource rifleReloadSound;
    public AudioResource shotgunReloadSound;
    public AudioResource shotgunPumpSound;
    public AudioResource emptySound;

    void Start()
    {
        // Initialize ammo
        rifleCurrentAmmo = rifleMaxAmmo;
        shotgunCurrentAmmo = shotgunMaxAmmo;

        // Get components
        weaponAnimator = GetComponent<Animator>();

        // Start with rifle
        SelectWeapon(1);
    }

    void Update()
    {
        target = foxholeAimSystem.GetAimPoint();
        // Weapon switching with 1 and 2 keys
        if (Input.GetKeyDown(KeyCode.Alpha1) && !isReloading)
        {
            SelectWeapon(1);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) && !isReloading)
        {
            SelectWeapon(2);
        }

        // Fire mode switching with Q
        if (Input.GetKeyDown(KeyCode.Q) && currentWeapon == 1 && !isReloading)
        {
            SwitchFireMode();
        }

        // Reload with R
        if (Input.GetKeyDown(KeyCode.R) && !isReloading)
        {
            StartReload();
        }

        // Handle firing
        HandleFiring();

        // Auto reload when ammo is 0
        if (GetCurrentAmmo() == 0 && !isReloading)
        {
            StartReload();
        }

        // Update muzzle light
        if (muzzleLight != null && muzzleLight.enabled)
        {
            muzzleLight.enabled = false;
        }
    }

    void HandleFiring()
    {
        if (isReloading) return;

        bool canFire = false;

        if (currentWeapon == 1) // Rifle
        {
            switch (currentFireMode)
            {
                case FireMode.Auto:
                    if (Input.GetButton("Fire1") && Time.time >= nextFireTime)
                        canFire = true;
                    break;
                case FireMode.Single:
                    if (Input.GetButtonDown("Fire1") && Time.time >= nextFireTime)
                        canFire = true;
                    break;
                case FireMode.Burst:
                    if (Input.GetButtonDown("Fire1") && Time.time >= nextFireTime && burstCount == 0)
                    {
                        canFire = true;
                        burstCount = BURST_SIZE;
                    }
                    break;
            }
        }
        else // Shotgun
        {
            if (Input.GetButtonDown("Fire1") && Time.time >= nextFireTime)
                canFire = true;
        }

        if (canFire && GetCurrentAmmo() > 0)
        {
            Fire();
        }
        else if (canFire && GetCurrentAmmo() == 0)
        {
            PlayEmptySound();
        }
    }

    void Fire()
    {
        if (currentWeapon == 1) // Rifle
        {
            FireRifle();

            // Handle burst fire
            if (currentFireMode == FireMode.Burst)
            {
                burstCount--;
                if (burstCount > 0)
                {
                    Invoke("Fire", rifleFireRate);
                }
            }
        }
        else // Shotgun
        {
            FireShotgun();
            // Pump animation/sound after firing
            if (shotgunCurrentAmmo > 0)
            {
                PlayShotgunPump();
            }
        }

        // Reduce ammo
        int currentAmmo = GetCurrentAmmo();
        SetCurrentAmmo(currentAmmo - 1);

        // Update next fire time
        float fireRate = currentWeapon == 1 ? rifleFireRate : shotgunFireRate;
        nextFireTime = Time.time + fireRate;

        // Muzzle flash effects
        PlayMuzzleEffects();
    }

    void FireRifle()
    {
        // Play sound
        PlaySound(rifleShotSound);

        // Raycast to target
        if (target != null && muzzle != null)
        {
            Vector3 direction = (target - muzzle.position).normalized;

            // Perform raycast
            RaycastHit hit;
            if (Physics.Raycast(muzzle.position, direction, out hit, rifleRange))
            {
                // Hit something - you can add damage logic here
                Debug.Log($"Rifle hit: {hit.collider.name}");

                // Spawn bullet trail
                SpawnBullet(muzzle.position, hit.point);
            }
            else
            {
                // No hit - spawn bullet in direction
                Vector3 endPoint = muzzle.position + direction * rifleRange;
                SpawnBullet(muzzle.position, endPoint);
            }
        }
    }

    void FireShotgun()
    {
        // Play sound
        PlaySound(shotgunShotSound);

        if (target != null && muzzle != null)
        {
            Vector3 direction = (target - muzzle.position).normalized;

            for (int i = 0; i < pelletCount; i++)
            {
                // Random spread
                Vector3 spreadDirection = direction + Random.insideUnitSphere * spreadAngle * 0.01f;
                spreadDirection.Normalize();

                // Raycast for each pellet
                RaycastHit hit;
                if (Physics.Raycast(muzzle.position, spreadDirection, out hit, shotgunRange))
                {
                    Debug.Log($"Shotgun pellet hit: {hit.collider.name}");
                    SpawnBullet(muzzle.position, hit.point);
                }
                else
                {
                    Vector3 endPoint = muzzle.position + spreadDirection * shotgunRange;
                    SpawnBullet(muzzle.position, endPoint);
                }
            }
        }
    }

    void SpawnBullet(Vector3 start, Vector3 end)
    {
        if (bulletPrefab != null)
        {
            GameObject bullet = Instantiate(bulletPrefab, start, Quaternion.identity);
            BulletMovement trail = bullet.GetComponent<BulletMovement>();
            if (trail != null)
            {
                trail.SetTrail(start, end, bulletSpeed);
            }
            else
            {
                // Simple bullet movement
                Rigidbody rb = bullet.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Vector3 direction = (end - start).normalized;
                    rb.linearVelocity = direction * bulletSpeed;
                }
            }
            Destroy(bullet, bulletLifeTime);
        }
    }

    void SelectWeapon(int weaponNumber)
    {
        currentWeapon = weaponNumber;
        Debug.Log($"Switched to weapon: {weaponNumber}");

        // Update UI or weapon visibility here
        // You can disable/enable weapon models
        if (weaponAnimator != null)
        {
            weaponAnimator.SetTrigger($"Weapon{weaponNumber}");
        }
    }

    void SwitchFireMode()
    {
        if (currentWeapon == 1)
        {
            switch (currentFireMode)
            {
                case FireMode.Auto:
                    currentFireMode = FireMode.Single;
                    break;
                case FireMode.Single:
                    currentFireMode = FireMode.Burst;
                    break;
                case FireMode.Burst:
                    currentFireMode = FireMode.Auto;
                    break;
            }
            Debug.Log($"Fire mode: {currentFireMode}");
        }
    }

    void StartReload()
    {
        if (isReloading) return;

        int currentAmmo = GetCurrentAmmo();
        int maxAmmo = GetMaxAmmo();

        if (currentAmmo < maxAmmo)
        {
            isReloading = true;
            float reloadTime = currentWeapon == 1 ? rifleReloadTime : shotgunReloadTime;
            AudioResource reloadSound = currentWeapon == 1 ? rifleReloadSound : shotgunReloadSound;

            PlaySound(reloadSound);
            Debug.Log($"Reloading weapon {currentWeapon}...");

            Invoke("CompleteReload", reloadTime);
        }
    }

    void CompleteReload()
    {
        int maxAmmo = GetMaxAmmo();
        SetCurrentAmmo(maxAmmo);
        isReloading = false;
        Debug.Log($"Reload complete! Ammo: {GetCurrentAmmo()}/{maxAmmo}");
    }

    void PlayShotgunPump()
    {
        if (shotgunPumpSound != null)
        {
            PlaySound(shotgunPumpSound);
        }
        // Trigger pump animation
        if (weaponAnimator != null)
        {
            weaponAnimator.SetTrigger("Pump");
        }
    }

    void PlayMuzzleEffects()
    {
        if (muzzleFlash != null)
        {
            muzzleFlash.Play();
        }

        if (muzzleLight != null)
        {
            muzzleLight.enabled = true;
            Invoke("DisableMuzzleLight", lightDuration);
        }
    }

    void DisableMuzzleLight()
    {
        if (muzzleLight != null)
        {
            muzzleLight.enabled = false;
        }
    }
    //*********************AUDIO**************************

    void PlaySound(AudioResource clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.resource = clip;
            audioSource.Play();
        }
    }

    void PlayEmptySound()
    {
        if (emptySound != null)
        {
            PlaySound(emptySound);
        }
        Debug.Log("Empty magazine!");
    }

    // Helper methods for current weapon
    int GetCurrentAmmo()
    {
        return currentWeapon == 1 ? rifleCurrentAmmo : shotgunCurrentAmmo;
    }

    void SetCurrentAmmo(int amount)
    {
        if (currentWeapon == 1)
            rifleCurrentAmmo = Mathf.Clamp(amount, 0, rifleMaxAmmo);
        else
            shotgunCurrentAmmo = Mathf.Clamp(amount, 0, shotgunMaxAmmo);
    }

    int GetMaxAmmo()
    {
        return currentWeapon == 1 ? rifleMaxAmmo : shotgunMaxAmmo;
    }

    public int GetCurrentWeapon()
    {
        return currentWeapon;
    }

    public string GetFireMode()
    {
        return currentFireMode.ToString();
    }
}

